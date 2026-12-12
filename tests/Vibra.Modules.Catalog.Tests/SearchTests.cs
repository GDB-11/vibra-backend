using System.Net;
using System.Text.Json;
using Dapper;
using Npgsql;
using Vibra.Modules.Catalog.Api;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Catalog.Tests;

public sealed class SearchTests : IClassFixture<SearchCatalogFixture>
{
    private readonly CatalogApi _api;

    public SearchTests(SearchCatalogFixture fixture)
    {
        _api = fixture.Api;
    }

    private Task<JsonElement> SearchAsync(string query, string extra = "") =>
        _api.GetJsonAsync($"/v1/search?q={Uri.EscapeDataString(query)}{extra}");

    private static List<JsonElement> Items(JsonElement response, string group) =>
        [.. response.GetProperty(group).GetProperty("items").EnumerateArray()];

    private static List<string> Names(JsonElement response) =>
        [.. Items(response, "artists").Select(artist => artist.GetProperty("name").GetString()!)];

    private static List<string> Titles(JsonElement response, string group) =>
        [.. Items(response, group).Select(item => item.GetProperty("title").GetString()!)];

    [Theory]
    [InlineData("señal")]
    [InlineData("Señal")]
    [InlineData("SEÑAL")]
    [InlineData("senal")]
    [InlineData("SENAL")]
    [InlineData("séñál")]
    // Forma descompuesta: "n" seguida de la tilde.
    [InlineData("Señal")]
    [InlineData("  señal  ")]
    public async Task Case_and_accents_are_ignored_and_exact_matches_go_first(string query)
    {
        var response = await SearchAsync(query);

        Assert.Equal(["Señal", "Señales de Humo", "La Señal"], Names(response));
        Assert.Equal(["Señal", "Señales", "La Señal"], Titles(response, "albums"));
        Assert.Equal(["Señal", "Señales", "Señales", "La Señal"], Titles(response, "tracks"));
    }

    [Theory]
    [InlineData("verano noche", "Noche de Verano")]
    [InlineData("eran", "Noche de Verano")]
    [InlineData("0%", "100% Puro")]
    [InlineData("a_", "a_b")]
    public async Task Words_in_any_order_partial_text_and_literal_wildcards(string query, string title) =>
        Assert.Equal([title], Titles(await SearchAsync(query), "tracks"));

    [Theory]
    [InlineData("zzzz")]
    [InlineData("%%")]
    [InlineData("\\\\")]
    [InlineData("!!")]
    [InlineData("'; DROP TABLE x; --")]
    public async Task Text_without_matches_returns_empty_groups(string query)
    {
        var response = await SearchAsync(query);

        foreach (var group in new[] { "artists", "albums", "tracks" })
        {
            Assert.Empty(Items(response, group));
            Assert.Equal(JsonValueKind.Null, response.GetProperty(group).GetProperty("nextCursor").ValueKind);
        }
    }

    [Fact]
    public async Task Results_have_the_same_shape_as_the_catalog()
    {
        var response = await SearchAsync("señal");
        var track = Items(response, "tracks")[0];
        var album = Items(response, "albums")[0];

        Assert.Equal(
            (await _api.GetJsonAsync($"/v1/tracks/{SearchCatalog.SignalTrack}")).GetRawText(), track.GetRawText());
        Assert.Equal(
            (await _api.GetJsonAsync($"/v1/albums/{SearchCatalog.SignalAlbum}")).GetRawText(), album.GetRawText());
    }

    [Fact]
    public async Task Limit_applies_to_each_group_and_marks_the_ones_with_more()
    {
        var response = await SearchAsync("señal", "&limit=3");

        Assert.Equal(3, Items(response, "tracks").Count);
        Assert.NotNull(response.GetProperty("tracks").GetProperty("nextCursor").GetString());
        // Justo tres artistas: no hay página siguiente.
        Assert.Equal(JsonValueKind.Null, response.GetProperty("artists").GetProperty("nextCursor").ValueKind);
    }

    [Theory]
    [InlineData("artist", "artists", 3)]
    [InlineData("album", "albums", 3)]
    [InlineData("track", "tracks", 4)]
    public async Task A_type_is_paged_with_its_cursor_and_leaves_the_others_empty(string type, string group, int count)
    {
        var all = Items(await SearchAsync("señal", "&limit=20"), group).Select(item => item.GetProperty("id").GetGuid());
        var walked = new List<Guid>();
        string? cursor = null;

        do
        {
            var response = await SearchAsync(
                "señal", $"&type={type}&limit=1" + (cursor is null ? string.Empty : $"&cursor={cursor}"));

            foreach (var other in new[] { "artists", "albums", "tracks" }.Where(name => name != group))
                Assert.Empty(Items(response, other));

            walked.Add(Assert.Single(Items(response, group)).GetProperty("id").GetGuid());
            cursor = response.GetProperty(group).GetProperty("nextCursor").GetString();
        }
        while (cursor is not null && walked.Count < 10);

        Assert.Equal(count, walked.Count);
        Assert.Equal(all, walked);
    }

    private async Task<List<string>> InvalidFieldsAsync(string query)
    {
        using var response = await _api.Client.GetAsync($"/v1/search{query}");
        var problem = await Problem.AssertAsync(response, HttpStatusCode.BadRequest, "validation");

        return [.. problem.GetProperty("errors").EnumerateObject().Select(error => error.Name).Order()];
    }

    [Theory]
    [InlineData("")]
    [InlineData("?q=")]
    [InlineData("?q=%20%20%20")]
    [InlineData("?q=a")]
    [InlineData("?q=%20a%20")]
    // Una sola letra escrita en forma descompuesta.
    [InlineData("?q=n%CC%83")]
    [InlineData("?q=ab%00")]
    [InlineData("?q=ab%0Acd")]
    [InlineData("?q=ab%E2%80%8B")]
    [InlineData("?q=ab%E2%80%AE")]
    [InlineData("?q=ab%EF%BF%BF")]
    [InlineData("?q=%E2%A0%80%E2%A0%80")]
    public async Task Invalid_text_is_rejected(string query) =>
        Assert.Equal(["q"], await InvalidFieldsAsync(query));

    [Fact]
    public async Task Text_length_is_limited()
    {
        await SearchAsync("ab");
        await SearchAsync(new string('a', 100));

        Assert.Equal(["q"], await InvalidFieldsAsync($"?q={new string('a', 101)}"));
    }

    [Theory]
    [InlineData("limit=0", "limit")]
    [InlineData("limit=21", "limit")]
    [InlineData("limit=abc", "limit")]
    [InlineData("type=", "type")]
    [InlineData("type=Artist", "type")]
    [InlineData("type=playlist", "type")]
    [InlineData("type=track&cursor=x", "cursor")]
    [InlineData("type=track&cursor=", "cursor")]
    [InlineData("type=track&type=album", "type")]
    [InlineData("q=cd", "q")]
    [InlineData("page=2", "page")]
    public async Task Invalid_parameters_are_rejected(string parameters, string field) =>
        Assert.Equal([field], await InvalidFieldsAsync($"?q=ab&{parameters}"));

    [Fact]
    public async Task Every_error_is_reported_at_once() =>
        Assert.Equal(["limit", "page", "q"], await InvalidFieldsAsync("?limit=0&page=1"));

    [Fact]
    public async Task A_cursor_needs_its_type_and_must_be_of_that_kind()
    {
        var cursor = PageCursor.Encode(CursorKind.Track, SearchCatalog.SignalTrack);

        Assert.Equal(["cursor"], await InvalidFieldsAsync($"?q=ab&cursor={cursor}"));
        Assert.Equal(["cursor"], await InvalidFieldsAsync($"?q=ab&type=album&cursor={cursor}"));
    }

    [Fact]
    public async Task A_cursor_outside_the_results_is_rejected()
    {
        var cursor = PageCursor.Encode(CursorKind.Track, SearchCatalog.SummerTrack);

        Assert.Equal(["cursor"], await InvalidFieldsAsync($"?q=se%C3%B1al&type=track&cursor={cursor}"));
    }

    // Comprueba la expresión que usa el repositorio, no una copia.
    [Theory]
    [InlineData("Artist", "Name", "artist_name")]
    [InlineData("Album", "Title", "album_title")]
    [InlineData("Track", "Title", "track_title")]
    public async Task The_match_expression_uses_both_indexes(string table, string column, string index)
    {
        var matches = (string)typeof(CatalogModule).Assembly
            .GetType("Vibra.Modules.Catalog.Infrastructure.Sql.SearchSql", throwOnError: true)!
            .GetMethod("Matches")!
            .Invoke(null, [$"c.\"{column}\""])!;

        await using var connection = new NpgsqlConnection(_api.ConnectionString);
        await connection.OpenAsync();
        await connection.ExecuteAsync("SET enable_seqscan = off");
        var plan = string.Join('\n', await connection.QueryAsync<string>(
            $"""EXPLAIN SELECT 1 FROM catalog."{table}" c WHERE {matches}""", new { Query = "senal" }));

        Assert.Contains($"ix_{index}_trgm", plan);
        Assert.Contains($"ix_{index}_fts", plan);
    }
}

/// <summary>Candados e imágenes en los resultados; cada prueba tiene su propia base de datos.</summary>
public sealed class SearchAccessTests : IClassFixture<Vibra.Migrations.Tests.PostgresFixture>
{
    private readonly Vibra.Migrations.Tests.PostgresFixture _postgres;

    public SearchAccessTests(Vibra.Migrations.Tests.PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    private async Task<CatalogApi> StartAsync(IReadOnlyDictionary<string, string>? settings = null)
    {
        var api = await CatalogApi.StartAsync(_postgres, settings);
        await api.ExecuteAsync(SearchCatalog.Sql);

        return api;
    }

    private static Task PurchaseAsync(CatalogApi api, string itemType, Guid? track, Guid? album) =>
        api.ExecuteAsync(
            """
            WITH payment AS (
                INSERT INTO billing."Payment"
                    ("UserId", "AmountCents", "Currency", "Status", "Kind", "IdempotencyKey")
                SELECT "UserId", 340, 'PEN', 'Succeeded', 'Purchase', gen_random_uuid()::text FROM identity."User"
                RETURNING "PaymentId", "UserId")
            INSERT INTO billing."Purchase"
                ("UserId", "ItemType", "TrackId", "AlbumId", "PriceCents", "Currency", "PaymentId", "PurchasedAt")
            SELECT "UserId", @ItemType,
                   (SELECT "TrackId" FROM catalog."Track" WHERE "TrackCode" = @Track),
                   (SELECT "AlbumId" FROM catalog."Album" WHERE "AlbumCode" = @Album),
                   340, 'PEN', "PaymentId", now()
            FROM payment
            """,
            new { ItemType = itemType, Track = track, Album = album });

    private static Dictionary<Guid, bool> Locks(JsonElement response, string group) =>
        response.GetProperty(group).GetProperty("items").EnumerateArray().ToDictionary(
            item => item.GetProperty("id").GetGuid(), item => item.GetProperty("isLocked").GetBoolean());

    [Fact]
    public async Task Purchases_unlock_the_results()
    {
        await using var api = await StartAsync();

        var before = await api.GetJsonAsync("/v1/search?q=senal&limit=20");

        Assert.All(Locks(before, "tracks").Values, Assert.True);
        Assert.All(Locks(before, "albums").Values, Assert.True);

        await PurchaseAsync(api, "Track", SearchCatalog.SignalTrack, null);
        await PurchaseAsync(api, "Album", null, SearchCatalog.SignalsAlbum);

        var after = await api.GetJsonAsync("/v1/search?q=senal&limit=20");
        var summer = await api.GetJsonAsync("/v1/search?q=verano");

        Assert.Equal(
            [SearchCatalog.SignalTrack], Locks(after, "tracks").Where(item => !item.Value).Select(item => item.Key));
        Assert.Equal(
            [SearchCatalog.SignalsAlbum], Locks(after, "albums").Where(item => !item.Value).Select(item => item.Key));
        Assert.False(Locks(summer, "tracks")[SearchCatalog.SummerTrack]);
    }

    [Fact]
    public async Task Results_include_images_from_the_configured_cdn()
    {
        await using var api = await StartAsync(
            new Dictionary<string, string> { ["Images:BaseUrl"] = "https://cdn.example.com" });

        var response = await api.GetJsonAsync("/v1/search?q=senal");
        var artist = response.GetProperty("artists").GetProperty("items")[0];
        var album = response.GetProperty("albums").GetProperty("items")[0];
        var track = response.GetProperty("tracks").GetProperty("items")[0];

        Assert.StartsWith("https://cdn.example.com/artists/", artist.GetProperty("image")[0].GetProperty("url").GetString());
        Assert.StartsWith("https://cdn.example.com/covers/", album.GetProperty("cover")[0].GetProperty("url").GetString());
        Assert.StartsWith(
            "https://cdn.example.com/covers/",
            track.GetProperty("album").GetProperty("cover")[0].GetProperty("url").GetString());
    }
}
