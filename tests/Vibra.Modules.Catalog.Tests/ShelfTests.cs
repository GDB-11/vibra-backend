using System.Net;
using System.Text.Json;

namespace Vibra.Modules.Catalog.Tests;

/// <summary>
/// Añade a los datos de prueba "Nueva", con dos álbumes del mismo día, y "Otra", que empata con "Banda" y
/// tiene un álbum posterior sin ninguna pista lista.
/// </summary>
public sealed class ShelfCatalogFixture : IAsyncLifetime
{
    private const string Sql =
        """
        INSERT INTO catalog."Artist" ("ArtistCode", "Name") VALUES
            ('a0000000-0000-4000-8000-000000000004', 'Nueva'),
            ('a0000000-0000-4000-8000-000000000005', 'Otra');

        INSERT INTO catalog."Album" ("AlbumCode", "ArtistId", "Title", "ReleaseDate", "PriceCents", "Currency")
        SELECT v.code::uuid, a."ArtistId", v.title, v.released::date, 1000, 'PEN'
        FROM (VALUES
            ('b0000000-0000-4000-8000-000000000005', 'a0000000-0000-4000-8000-000000000004', 'Alba', '2024-05-05'),
            ('b0000000-0000-4000-8000-000000000006', 'a0000000-0000-4000-8000-000000000004', 'Bruma', '2024-05-05'),
            ('b0000000-0000-4000-8000-000000000007', 'a0000000-0000-4000-8000-000000000005', 'Par', '2022-03-01'),
            ('b0000000-0000-4000-8000-000000000008', 'a0000000-0000-4000-8000-000000000005', 'Futuro', '2030-01-01')
        ) AS v(code, artist, title, released)
        JOIN catalog."Artist" a ON a."ArtistCode" = v.artist::uuid;

        INSERT INTO catalog."Track"
            ("TrackCode", "AlbumId", "Title", "DiscNumber", "TrackNumber", "DurationMs", "Status",
             "PriceCents", "Currency")
        SELECT v.code::uuid, al."AlbumId", 'Pista', 1, 1, 200000, v.status, 340, 'PEN'
        FROM (VALUES
            ('d0000000-0000-4000-8000-000000000008', 'b0000000-0000-4000-8000-000000000005', 'Ready'),
            ('d0000000-0000-4000-8000-000000000009', 'b0000000-0000-4000-8000-000000000006', 'Ready'),
            ('d0000000-0000-4000-8000-000000000010', 'b0000000-0000-4000-8000-000000000007', 'Ready'),
            ('d0000000-0000-4000-8000-000000000011', 'b0000000-0000-4000-8000-000000000008', 'Pending')
        ) AS v(code, album, status)
        JOIN catalog."Album" al ON al."AlbumCode" = v.album::uuid;
        """;

    private readonly Vibra.Migrations.Tests.PostgresFixture _postgres = new();

    public CatalogApi Api { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _postgres.InitializeAsync();
        Api = await CatalogApi.StartAsync(_postgres);
        await Api.ExecuteAsync(SampleCatalog.Sql);
        await Api.ExecuteAsync(Sql);
    }

    public async Task DisposeAsync()
    {
        await Api.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}

public sealed class ShelfTests : IClassFixture<ShelfCatalogFixture>
{
    private readonly CatalogApi _api;

    public ShelfTests(ShelfCatalogFixture fixture)
    {
        _api = fixture.Api;
    }

    private static List<string> Texts(IEnumerable<JsonElement> items, string property) =>
        [.. items.Select(item => item.GetProperty(property).GetString()!)];

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(50)]
    public async Task New_releases_go_from_newest_to_oldest_without_hidden_albums(int limit)
    {
        var albums = await _api.WalkAsync("/v1/albums/new-releases", limit);

        // Con la misma fecha desempata el código, también de mayor a menor.
        Assert.Equal(["Bruma", "Alba", "Par", "Doble", "Eco", "Eco"], Texts(albums, "title"));
        Assert.Equal(6, Texts(albums, "id").Distinct().Count());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(50)]
    public async Task Featured_artists_are_ordered_by_their_latest_visible_release(int limit)
    {
        var artists = await _api.WalkAsync("/v1/artists/featured", limit);

        // "Futuro" no está listo y no adelanta a "Otra"; "Invitada" no tiene álbumes.
        Assert.Equal(["Nueva", "Otra", "Banda", "Invitada"], Texts(artists, "name"));
    }

    [Theory]
    [InlineData("/v1/albums/new-releases")]
    [InlineData("/v1/artists/featured")]
    public async Task Shelves_require_a_session(string path)
    {
        using var anonymous = new HttpRequestMessage(HttpMethod.Get, path);
        anonymous.Headers.Authorization = new("Bearer", "no-valido");

        using var response = await _api.Client.SendAsync(anonymous);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
