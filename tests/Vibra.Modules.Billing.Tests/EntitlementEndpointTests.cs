using System.Net;
using System.Text.Json;
using Vibra.Migrations.Tests;
using static Vibra.Modules.Billing.Tests.EntitlementData;

namespace Vibra.Modules.Billing.Tests;

public sealed class EntitlementEndpointTests : IClassFixture<PostgresFixture>
{
    private const string Route = "/v1/me/entitlements";

    private static readonly TimeSpan Month = TimeSpan.FromDays(30);

    private readonly PostgresFixture _postgres;

    public EntitlementEndpointTests(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    [Fact]
    public async Task Without_a_session_it_is_401()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        using var client = api.CreateAnonymousClient();

        using var response = await client.GetAsync(Route);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Deleted_account_is_401()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        await api.ExecuteAsync("""DELETE FROM identity."RefreshToken"; DELETE FROM identity."User";""");

        using var response = await api.Client.GetAsync(Route);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Query_parameters_are_rejected()
    {
        await using var api = await BillingApi.StartAsync(_postgres);

        using var response = await api.Client.GetAsync(Route + "?userId=1");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task New_account_has_no_rights()
    {
        await using var api = await BillingApi.StartAsync(_postgres);

        using var response = await api.Client.GetAsync(Route);

        Assert.True(response.Headers.CacheControl?.NoStore);
        var body = await ReadAsync(response);
        Assert.Equal(
            ["hasActiveSubscription", "purchasedAlbumIds", "purchasedTrackIds", "subscription"],
            body.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
        Assert.False(body.GetProperty("hasActiveSubscription").GetBoolean());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("subscription").ValueKind);
        Assert.Empty(body.GetProperty("purchasedTrackIds").EnumerateArray());
        Assert.Empty(body.GetProperty("purchasedAlbumIds").EnumerateArray());
    }

    [Fact]
    public async Task Canceled_subscription_reads_canceled_when_its_period_ends()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        var end = api.Clock.GetUtcNow() + Month;
        await data.AddSubscriptionAsync(Month, cancelAtPeriodEnd: true);

        var active = await GetAsync(api);

        Assert.True(active.GetProperty("hasActiveSubscription").GetBoolean());
        var subscription = active.GetProperty("subscription");
        Assert.Equal(
            ["cancelAtPeriodEnd", "currentPeriodEnd", "interval", "planId", "status"],
            subscription.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
        Assert.Equal(PlanCode, subscription.GetProperty("planId").GetGuid());
        Assert.Equal("Monthly", subscription.GetProperty("interval").GetString());
        Assert.Equal("Active", subscription.GetProperty("status").GetString());
        Assert.True(subscription.GetProperty("cancelAtPeriodEnd").GetBoolean());
        var currentPeriodEnd = subscription.GetProperty("currentPeriodEnd").GetDateTimeOffset();
        Assert.Equal(TimeSpan.Zero, currentPeriodEnd.Offset);
        Assert.Equal(end, currentPeriodEnd);

        api.Clock.Advance(Month);
        await api.SignInAgainAsync();
        var expired = await GetAsync(api);

        Assert.False(expired.GetProperty("hasActiveSubscription").GetBoolean());
        Assert.Equal("Canceled", expired.GetProperty("subscription").GetProperty("status").GetString());
    }

    [Fact]
    public async Task Subscription_turns_expired_when_its_period_ends()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.AddSubscriptionAsync(-Month);

        var body = await GetAsync(api);

        Assert.Equal("Expired", body.GetProperty("subscription").GetProperty("status").GetString());
    }

    [Theory]
    [InlineData("PastDue")]
    [InlineData("Canceled")]
    public async Task Stored_status_without_access_is_reported_as_is(string status)
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.AddSubscriptionAsync(Month, status);

        var body = await GetAsync(api);

        Assert.False(body.GetProperty("hasActiveSubscription").GetBoolean());
        Assert.Equal(status, body.GetProperty("subscription").GetProperty("status").GetString());
    }

    [Fact]
    public async Task Current_subscription_wins_over_a_later_ending_canceled_one()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.AddSubscriptionAsync(Month * 12, "Canceled");
        await data.AddSubscriptionAsync(Month);

        var body = await GetAsync(api);

        Assert.True(body.GetProperty("hasActiveSubscription").GetBoolean());
        Assert.Equal("Active", body.GetProperty("subscription").GetProperty("status").GetString());
    }

    [Fact]
    public async Task Without_a_current_subscription_the_most_recent_one_is_returned()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.AddSubscriptionAsync(-Month * 3, "Canceled");
        await data.AddSubscriptionAsync(-Month, "Expired");

        var body = await GetAsync(api);

        Assert.Equal("Expired", body.GetProperty("subscription").GetProperty("status").GetString());
        Assert.Equal(
            api.Clock.GetUtcNow() - Month,
            body.GetProperty("subscription").GetProperty("currentPeriodEnd").GetDateTimeOffset());
    }

    [Fact]
    public async Task Purchases_are_listed_by_public_code_and_only_for_the_owner()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.PurchaseTrackAsync(OtherAlbumTrack);
        await data.PurchaseAlbumAsync(FirstAlbum);
        await data.PurchaseTrackAsync(SecondTrack, data.OtherUserId);
        await data.PurchaseAlbumAsync(SecondAlbum, data.OtherUserId);
        // Lo comprado se conserva aunque la pista deje de estar visible.
        await api.ExecuteAsync("""UPDATE catalog."Track" SET "Status" = 'Pending'""");

        var body = await GetAsync(api);

        Assert.Equal([OtherAlbumTrack], Ids(body, "purchasedTrackIds"));
        Assert.Equal([FirstAlbum], Ids(body, "purchasedAlbumIds"));
    }

    private static IEnumerable<Guid> Ids(JsonElement body, string name) =>
        body.GetProperty(name).EnumerateArray().Select(id => id.GetGuid());

    private static async Task<JsonElement> GetAsync(BillingApi api)
    {
        using var response = await api.Client.GetAsync(Route);

        return await ReadAsync(response);
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{response.StatusCode}: {body}");

        return JsonDocument.Parse(body).RootElement;
    }
}
