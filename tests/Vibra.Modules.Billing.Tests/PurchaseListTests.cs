using System.Net;
using System.Text.Json;
using Vibra.Migrations.Tests;
using static Vibra.Modules.Billing.Tests.EntitlementData;

namespace Vibra.Modules.Billing.Tests;

public sealed class PurchaseListTests : IClassFixture<PostgresFixture>
{
    private const string Route = "/v1/me/purchases";

    private readonly PostgresFixture _postgres;

    public PurchaseListTests(PostgresFixture postgres)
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

    [Theory]
    [InlineData("?userId=1")]
    [InlineData("?limit=0")]
    [InlineData("?limit=51")]
    [InlineData("?limit=abc")]
    [InlineData("?limit=1&limit=2")]
    [InlineData("?cursor=no-es-un-cursor")]
    [InlineData("?cursor=")]
    public async Task Invalid_query_is_400(string query)
    {
        await using var api = await BillingApi.StartAsync(_postgres);

        using var response = await api.Client.GetAsync(Route + query);

        await Problem.AssertAsync(response, HttpStatusCode.BadRequest, "validation");
    }

    [Fact]
    public async Task New_account_has_an_empty_page()
    {
        await using var api = await BillingApi.StartAsync(_postgres);

        using var response = await api.Client.GetAsync(Route);

        Assert.True(response.Headers.CacheControl?.NoStore);
        var body = await ReadAsync(response);
        Assert.Equal(
            ["items", "nextCursor"],
            body.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
        Assert.Empty(body.GetProperty("items").EnumerateArray());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("nextCursor").ValueKind);
    }

    [Fact]
    public async Task Purchases_are_returned_with_public_codes_and_only_for_the_owner()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.PurchaseTrackAsync(OtherAlbumTrack);
        await data.PurchaseAlbumAsync(FirstAlbum);
        await data.PurchaseTrackAsync(SecondTrack, data.OtherUserId);
        await data.PurchaseAlbumAsync(SecondAlbum, data.OtherUserId);
        // Lo comprado se conserva aunque la pista deje de estar visible.
        await api.ExecuteAsync("""UPDATE catalog."Track" SET "Status" = 'Pending'""");

        var items = (await GetAsync(api)).GetProperty("items").EnumerateArray().ToList();

        Assert.Equal(2, items.Count);
        foreach (var item in items)
        {
            Assert.Equal(
                ["currency", "itemId", "itemType", "priceCents", "purchaseId", "purchasedAt"],
                item.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
            Assert.Equal("PEN", item.GetProperty("currency").GetString());
            Assert.Equal(340, item.GetProperty("priceCents").GetInt32());
            Assert.Equal(api.Clock.GetUtcNow(), item.GetProperty("purchasedAt").GetDateTimeOffset());
            Assert.Equal(TimeSpan.Zero, item.GetProperty("purchasedAt").GetDateTimeOffset().Offset);
        }

        Assert.Equal(
            [("Track", OtherAlbumTrack), ("Album", FirstAlbum)],
            items.Select(item => (item.GetProperty("itemType").GetString()!, item.GetProperty("itemId").GetGuid()))
                .OrderByDescending(pair => pair.Item1));
        Assert.Equal(
            await PurchaseCodesAsync(api, data.UserId),
            items.Select(item => item.GetProperty("purchaseId").GetGuid()).Order());
    }

    [Fact]
    public async Task Newest_purchase_comes_first()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.PurchaseTrackAsync(FirstTrack);
        api.Clock.Advance(TimeSpan.FromMinutes(1));
        await data.PurchaseTrackAsync(SecondTrack);
        api.Clock.Advance(TimeSpan.FromMinutes(1));
        await data.PurchaseAlbumAsync(SecondAlbum);

        var items = (await GetAsync(api)).GetProperty("items").EnumerateArray().ToList();

        Assert.Equal(
            [SecondAlbum, SecondTrack, FirstTrack],
            items.Select(item => item.GetProperty("itemId").GetGuid()));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Pages_follow_the_cursor_without_repeating_or_skipping(bool distinctTimes)
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        Guid[] tracks = [FirstTrack, SecondTrack, OtherAlbumTrack];

        foreach (var track in tracks)
        {
            await data.PurchaseTrackAsync(track);

            // Con la misma hora, solo el desempate mantiene el orden estable.
            if (distinctTimes)
                api.Clock.Advance(TimeSpan.FromMinutes(1));
        }

        await data.PurchaseAlbumAsync(FirstAlbum);
        await data.PurchaseAlbumAsync(SecondAlbum);

        var seen = new List<Guid>();
        var pages = 0;
        string? cursor = null;

        do
        {
            var body = await GetAsync(api, "?limit=2" + (cursor is null ? "" : $"&cursor={cursor}"));
            var items = body.GetProperty("items").EnumerateArray().ToList();
            cursor = body.GetProperty("nextCursor").GetString();
            pages++;

            Assert.InRange(items.Count, 1, 2);
            Assert.Equal(cursor is null, pages == 3);
            seen.AddRange(items.Select(item => item.GetProperty("purchaseId").GetGuid()));
        }
        while (cursor is not null);

        Assert.Equal(3, pages);
        Assert.Equal(5, seen.Count);
        Assert.Equal(seen.Count, seen.Distinct().Count());
        Assert.Equal(await PurchaseCodesAsync(api, data.UserId), seen.Order());
    }

    [Fact]
    public async Task Exact_last_page_has_no_next_cursor()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.PurchaseTrackAsync(FirstTrack);
        await data.PurchaseTrackAsync(SecondTrack);

        var body = await GetAsync(api, "?limit=2");

        Assert.Equal(2, body.GetProperty("items").GetArrayLength());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("nextCursor").ValueKind);
    }

    [Fact]
    public async Task Cursor_of_another_users_purchase_is_400_and_leaks_nothing()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.PurchaseTrackAsync(FirstTrack);
        await data.PurchaseTrackAsync(SecondTrack, data.OtherUserId);
        await data.PurchaseTrackAsync(OtherAlbumTrack, data.OtherUserId);
        var others = await PurchaseCodesAsync(api, data.OtherUserId);
        var cursor = Vibra.Shared.Domain.PageCursor.Encode(Vibra.Shared.Domain.CursorKind.Purchase, others[0]);

        using var response = await api.Client.GetAsync($"{Route}?cursor={cursor}");

        var problem = await Problem.AssertAsync(response, HttpStatusCode.BadRequest, "validation");
        Assert.Contains("cursor", problem.GetProperty("errors").EnumerateObject().Select(error => error.Name));
    }

    [Fact]
    public async Task Cursor_of_a_refunded_purchase_is_400()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.PurchaseTrackAsync(FirstTrack);
        await data.PurchaseTrackAsync(SecondTrack);
        var first = (await GetAsync(api, "?limit=1")).GetProperty("nextCursor").GetString();
        await data.RefundAllAsync();

        using var response = await api.Client.GetAsync($"{Route}?cursor={first}");

        await Problem.AssertAsync(response, HttpStatusCode.BadRequest, "validation");
    }

    [Fact]
    public async Task Cursor_of_another_resource_kind_is_400()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var cursor = Vibra.Shared.Domain.PageCursor.Encode(Vibra.Shared.Domain.CursorKind.Album, Guid.NewGuid());

        using var response = await api.Client.GetAsync($"{Route}?cursor={cursor}");

        await Problem.AssertAsync(response, HttpStatusCode.BadRequest, "validation");
    }

    [Fact]
    public async Task Refunded_purchases_are_not_listed()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.PurchaseTrackAsync(FirstTrack);
        await data.RefundAllAsync();

        var body = await GetAsync(api);

        Assert.Empty(body.GetProperty("items").EnumerateArray());
    }

    private static async Task<List<Guid>> PurchaseCodesAsync(BillingApi api, long userId)
    {
        var codes = new List<Guid>();
        var count = await api.ScalarAsync<long>(
            """SELECT count(*) FROM billing."Purchase" WHERE "UserId" = @UserId""", new { UserId = userId });

        for (var offset = 0; offset < count; offset++)
        {
            codes.Add(await api.ScalarAsync<Guid>(
                """
                SELECT "PurchaseCode" FROM billing."Purchase" WHERE "UserId" = @UserId
                ORDER BY "PurchaseId" OFFSET @Offset LIMIT 1
                """,
                new { UserId = userId, Offset = offset }));
        }

        codes.Sort();

        return codes;
    }

    private static async Task<JsonElement> GetAsync(BillingApi api, string query = "")
    {
        using var response = await api.Client.GetAsync(Route + query);

        return await ReadAsync(response);
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{response.StatusCode}: {body}");

        return JsonDocument.Parse(body).RootElement.Clone();
    }
}
