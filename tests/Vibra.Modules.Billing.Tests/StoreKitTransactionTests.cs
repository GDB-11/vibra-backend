using System.Net;
using System.Text.Json;
using Vibra.Migrations.Tests;
using static Vibra.Modules.Billing.Tests.EntitlementData;
using static Vibra.Modules.Billing.Tests.StoreData;

namespace Vibra.Modules.Billing.Tests;

public sealed class StoreKitTransactionTests : IClassFixture<PostgresFixture>
{
    private static readonly TimeSpan Month = TimeSpan.FromDays(30);

    private readonly PostgresFixture _postgres;

    public StoreKitTransactionTests(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    public async Task Without_demo_mode_it_is_rejected_and_nothing_is_stored(bool? demoMode)
    {
        await using var api = await BillingApi.StartAsync(_postgres, demoMode);
        await StoreData.SeedAsync(api);

        await FailsAsync(SendAsync(api, Track, "1"), HttpStatusCode.Forbidden, "demo-mode-disabled");

        Assert.Equal(0, await PaymentsAsync(api));
    }

    [Fact]
    public async Task Without_a_session_it_is_401()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        using var client = api.CreateAnonymousClient();

        using var response = await PostAsync(client, new { productId = Track, transactionId = "1" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Track_purchase_stores_payment_and_purchase_with_the_catalog_price()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        await StoreData.SeedAsync(api);
        var key = Guid.NewGuid();

        var body = await OkAsync(SendAsync(api, Track, "1000", key: key));

        Assert.Equal([FirstTrack], Ids(body, "purchasedTrackIds"));
        Assert.False(body.GetProperty("hasActiveSubscription").GetBoolean());
        Assert.Equal(
            $"340 PEN Succeeded Purchase 1000 {key}",
            await api.ScalarAsync<string>(
                """
                SELECT concat_ws(' ', "AmountCents", "Currency", "Status", "Kind", "StoreTransactionId", "IdempotencyKey")
                FROM billing."Payment"
                """));
        Assert.Equal(
            api.Clock.GetUtcNow(),
            await api.ScalarAsync<DateTime>("""SELECT "PurchasedAt" FROM billing."Purchase" """));
    }

    [Fact]
    public async Task Album_purchase_is_accepted_when_a_track_of_it_is_already_owned()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        await StoreData.SeedAsync(api);
        await OkAsync(SendAsync(api, Track, "1"));

        var body = await OkAsync(SendAsync(api, Album, "2"));

        Assert.Equal([FirstAlbum], Ids(body, "purchasedAlbumIds"));
        Assert.Equal([FirstTrack], Ids(body, "purchasedTrackIds"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Repeating_a_purchase_does_not_duplicate_it(bool sameKey)
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        await StoreData.SeedAsync(api);
        var key = Guid.NewGuid();
        await OkAsync(SendAsync(api, Track, "1", key: key));

        var body = await OkAsync(SendAsync(api, Track, "1", key: sameKey ? key : Guid.NewGuid()));

        Assert.Equal([FirstTrack], Ids(body, "purchasedTrackIds"));
        Assert.Equal(1, await PaymentsAsync(api));
        Assert.Equal(1, await PurchasesAsync(api));
    }

    [Fact]
    public async Task Buying_an_owned_item_again_is_a_duplicate_and_leaves_no_payment()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        await StoreData.SeedAsync(api);
        await OkAsync(SendAsync(api, Track, "1"));

        await FailsAsync(SendAsync(api, Track, "2"), HttpStatusCode.Conflict, "duplicate-purchase");

        Assert.Equal(1, await PaymentsAsync(api));
    }

    [Fact]
    public async Task A_repeated_transaction_id_for_another_product_is_a_new_purchase()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        await StoreData.SeedAsync(api);
        await OkAsync(SendAsync(api, Track, "0"));

        await OkAsync(SendAsync(api, OtherTrack, "0"));

        Assert.Equal(2, await PurchasesAsync(api));
    }

    [Theory]
    [InlineData(OtherTrack, "1")]
    [InlineData(Track, "2")]
    [InlineData(MonthlyPlan, "1")]
    public async Task A_key_reused_for_other_data_is_422(string productId, string transactionId)
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        await StoreData.SeedAsync(api);
        var key = Guid.NewGuid();
        await OkAsync(SendAsync(api, Track, "1", key: key));
        DateTimeOffset? expires = productId == MonthlyPlan ? api.Clock.GetUtcNow() + Month : null;

        await FailsAsync(
            SendAsync(api, productId, transactionId, expires, key),
            HttpStatusCode.UnprocessableEntity, "idempotency-key-reused");

        Assert.Equal(1, await PaymentsAsync(api));
    }

    [Fact]
    public async Task Another_users_key_is_422()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await StoreData.SeedAsync(api);
        var key = Guid.NewGuid();
        await api.ExecuteAsync(
            """
            INSERT INTO billing."Payment"
                ("UserId", "AmountCents", "Currency", "Status", "Kind", "IdempotencyKey", "StoreTransactionId")
            VALUES (@OtherUserId, 340, 'PEN', 'Succeeded', 'Purchase', @Key, '1')
            """,
            new { data.OtherUserId, Key = key.ToString() });

        await FailsAsync(
            SendAsync(api, Track, "1", key: key), HttpStatusCode.UnprocessableEntity, "idempotency-key-reused");
    }

    [Fact]
    public async Task Simultaneous_repeats_store_one_purchase()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        await StoreData.SeedAsync(api);

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => OkAsync(SendAsync(api, Track, "1"))));

        Assert.Equal(1, await PaymentsAsync(api));
        Assert.Equal(1, await PurchasesAsync(api));
    }

    [Fact]
    public async Task Subscription_is_created_and_renewed_in_the_same_row()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        await StoreData.SeedAsync(api);
        var firstEnd = api.Clock.GetUtcNow() + Month;
        var created = await OkAsync(SendAsync(api, MonthlyPlan, "1", firstEnd));
        Assert.True(created.GetProperty("hasActiveSubscription").GetBoolean());

        var renewed = await OkAsync(SendAsync(api, AnnualPlan, "2", firstEnd + Month * 12));

        var subscription = renewed.GetProperty("subscription");
        Assert.Equal("Annual", subscription.GetProperty("interval").GetString());
        Assert.Equal(firstEnd + Month * 12, subscription.GetProperty("currentPeriodEnd").GetDateTimeOffset());
        Assert.Equal(1, await SubscriptionsAsync(api));
        Assert.Equal(2, await PaymentsAsync(api));
        Assert.Equal(
            firstEnd,
            await api.ScalarAsync<DateTime>("""SELECT "CurrentPeriodStart" FROM billing."Subscription" """));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Repeating_a_subscription_transaction_does_not_duplicate_it(bool sameKey)
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        await StoreData.SeedAsync(api);
        // Con fracciones menores que un microsegundo, que PostgreSQL no guarda.
        var end = api.Clock.GetUtcNow() + Month + TimeSpan.FromTicks(7);
        var key = Guid.NewGuid();
        await OkAsync(SendAsync(api, MonthlyPlan, "1", end, key));

        await OkAsync(SendAsync(api, MonthlyPlan, "1", end, sameKey ? key : Guid.NewGuid()));

        Assert.Equal(1, await PaymentsAsync(api));
    }

    [Fact]
    public async Task A_repeated_transaction_id_with_a_later_end_is_a_renewal()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        await StoreData.SeedAsync(api);
        var end = api.Clock.GetUtcNow() + Month;
        var key = Guid.NewGuid();
        await OkAsync(SendAsync(api, MonthlyPlan, "0", end, key));

        await FailsAsync(
            SendAsync(api, MonthlyPlan, "0", end + Month, key),
            HttpStatusCode.UnprocessableEntity, "idempotency-key-reused");
        await OkAsync(SendAsync(api, MonthlyPlan, "0", end + Month));

        Assert.Equal(2, await PaymentsAsync(api));
    }

    [Fact]
    public async Task An_older_period_is_paid_but_does_not_shorten_the_subscription()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        await StoreData.SeedAsync(api);
        var end = api.Clock.GetUtcNow() + Month * 2;
        await OkAsync(SendAsync(api, MonthlyPlan, "2", end));

        var body = await OkAsync(SendAsync(api, MonthlyPlan, "1", end - Month));

        Assert.Equal(end, body.GetProperty("subscription").GetProperty("currentPeriodEnd").GetDateTimeOffset());
        Assert.Equal(2, await PaymentsAsync(api));
        Assert.Equal(1, await SubscriptionsAsync(api));
    }

    [Fact]
    public async Task A_period_already_over_is_accepted_as_expired()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        await StoreData.SeedAsync(api);

        var body = await OkAsync(SendAsync(api, MonthlyPlan, "1", api.Clock.GetUtcNow() - Month));

        Assert.False(body.GetProperty("hasActiveSubscription").GetBoolean());
        Assert.Equal("Expired", body.GetProperty("subscription").GetProperty("status").GetString());
    }

    [Theory]
    [InlineData("prueba.nada")]
    [InlineData(Track)]
    public async Task Unknown_or_hidden_product_is_404(string productId)
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        await StoreData.SeedAsync(api);
        await api.ExecuteAsync("""UPDATE catalog."Track" SET "Status" = 'Pending'""");

        await FailsAsync(SendAsync(api, productId, "1"), HttpStatusCode.NotFound, "product-not-found");
    }

    [Theory]
    [InlineData(MonthlyPlan, null)]
    [InlineData(MonthlyPlan, "2004-01-01T00:00:00Z")]
    [InlineData(MonthlyPlan, "2001-05-01T00:00:00-05:00")]
    [InlineData(MonthlyPlan, "1999-01-01T00:00:00Z")]
    [InlineData(Track, "2001-05-01T00:00:00Z")]
    public async Task Invalid_expiry_for_the_product_is_400(string productId, string? expiresDate)
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        await StoreData.SeedAsync(api);

        await AssertInvalidAsync(
            api, new { productId, transactionId = "1", expiresDate }, "expiresDate");
    }

    [Theory]
    [InlineData(null, "1", "productId")]
    [InlineData("", "1", "productId")]
    [InlineData("con espacio", "1", "productId")]
    [InlineData("ñandú", "1", "productId")]
    [InlineData(Track, null, "transactionId")]
    [InlineData(Track, "1\u0000", "transactionId")]
    public async Task Invalid_identifiers_are_400(string? productId, string? transactionId, string field)
    {
        await using var api = await BillingApi.StartAsync(_postgres);

        await AssertInvalidAsync(api, new { productId, transactionId }, field);
    }

    [Fact]
    public async Task Identifier_lengths_are_limited()
    {
        await using var api = await BillingApi.StartAsync(_postgres);

        await AssertInvalidAsync(api, new { productId = new string('a', 256), transactionId = "1" }, "productId");
        await AssertInvalidAsync(api, new { productId = Track, transactionId = new string('1', 65) }, "transactionId");
        await FailsAsync(
            SendAsync(api, new string('a', 255), new string('1', 64)), HttpStatusCode.NotFound, "product-not-found");
    }

    [Theory]
    [InlineData]
    [InlineData("")]
    [InlineData("no-es-un-uuid")]
    [InlineData("3f2b8c1e-9a4d-4e57-b6c0-1d2e3f4a5b6c", "7a1c9e2b-5d3f-4b81-a0c4-6e8f1a2b3c4d")]
    public async Task A_single_uuid_idempotency_key_is_required(params string[] keys)
    {
        await using var api = await BillingApi.StartAsync(_postgres);

        await AssertInvalidAsync(api, new { productId = Track, transactionId = "1" }, "Idempotency-Key", keys);
    }

    private static IEnumerable<Guid> Ids(JsonElement body, string name) =>
        body.GetProperty(name).EnumerateArray().Select(id => id.GetGuid());

    private static async Task AssertInvalidAsync(BillingApi api, object body, string field, string[]? keys = null)
    {
        var problem = await FailsAsync(
            PostAsync(api.Client, body, keys ?? [Guid.NewGuid().ToString()]), HttpStatusCode.BadRequest, "validation");

        Assert.Equal([field], problem.GetProperty("errors").EnumerateObject().Select(error => error.Name));
    }
}
