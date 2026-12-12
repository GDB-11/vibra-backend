using Vibra.Migrations.Tests;

namespace Vibra.Modules.Catalog.Tests;

/// <summary>
/// Datos de la búsqueda. Artistas, álbumes y pistas repiten "Señal" como texto exacto, como prefijo y en medio.
/// "Señal Oculta", "Señal Borrador" y "Señal Pendiente" no son visibles.
/// </summary>
internal static class SearchCatalog
{
    public static readonly Guid SignalAlbum = new("b1000000-0000-4000-8000-000000000001");
    public static readonly Guid SignalsAlbum = new("b1000000-0000-4000-8000-000000000002");
    public static readonly Guid SignalTrack = new("d1000000-0000-4000-8000-000000000001");
    public static readonly Guid SummerTrack = new("d1000000-0000-4000-8000-000000000005");

    public const string Sql =
        """
        INSERT INTO catalog."Artist" ("ArtistCode", "Name", "ImageKey") VALUES
            ('a1000000-0000-4000-8000-000000000001', 'Señal', 'e1000000-0000-4000-8000-000000000001'),
            ('a1000000-0000-4000-8000-000000000002', 'Señales de Humo', NULL),
            ('a1000000-0000-4000-8000-000000000003', 'La Señal', NULL),
            ('a1000000-0000-4000-8000-000000000004', 'Señal Oculta', NULL);

        INSERT INTO catalog."Album"
            ("AlbumCode", "ArtistId", "Title", "ReleaseDate", "CoverKey", "PriceCents", "Currency")
        SELECT v.code::uuid, a."ArtistId", v.title, '2022-03-01', v.cover::uuid, 2490, 'PEN'
        FROM (VALUES
            ('b1000000-0000-4000-8000-000000000001', 'a1000000-0000-4000-8000-000000000001', 'Señal',
             'c1000000-0000-4000-8000-000000000001'),
            ('b1000000-0000-4000-8000-000000000002', 'a1000000-0000-4000-8000-000000000002', 'Señales', NULL),
            ('b1000000-0000-4000-8000-000000000003', 'a1000000-0000-4000-8000-000000000003', 'La Señal', NULL),
            ('b1000000-0000-4000-8000-000000000004', 'a1000000-0000-4000-8000-000000000004', 'Señal Borrador', NULL)
        ) AS v(code, artist, title, cover)
        JOIN catalog."Artist" a ON a."ArtistCode" = v.artist::uuid;

        INSERT INTO catalog."Track"
            ("TrackCode", "AlbumId", "Title", "DiscNumber", "TrackNumber", "DurationMs", "Status",
             "PriceCents", "Currency")
        SELECT v.code::uuid, al."AlbumId", v.title, 1, v.number, 200000, v.status, 340, 'PEN'
        FROM (VALUES
            ('d1000000-0000-4000-8000-000000000001', 'b1000000-0000-4000-8000-000000000001', 'Señal', 1, 'Ready'),
            ('d1000000-0000-4000-8000-000000000002', 'b1000000-0000-4000-8000-000000000001', 'Señales', 2, 'Ready'),
            ('d1000000-0000-4000-8000-000000000003', 'b1000000-0000-4000-8000-000000000001', 'La Señal', 3, 'Ready'),
            ('d1000000-0000-4000-8000-000000000004', 'b1000000-0000-4000-8000-000000000001', 'Señal Pendiente', 4,
             'Pending'),
            ('d1000000-0000-4000-8000-000000000005', 'b1000000-0000-4000-8000-000000000002', 'Noche de Verano', 1,
             'Ready'),
            ('d1000000-0000-4000-8000-000000000006', 'b1000000-0000-4000-8000-000000000002', '100% Puro', 2,
             'Ready'),
            ('d1000000-0000-4000-8000-000000000007', 'b1000000-0000-4000-8000-000000000002', '1000 Puro', 3,
             'Ready'),
            ('d1000000-0000-4000-8000-000000000008', 'b1000000-0000-4000-8000-000000000003', 'a_b', 1, 'Ready'),
            ('d1000000-0000-4000-8000-000000000009', 'b1000000-0000-4000-8000-000000000003', 'axb', 2, 'Ready'),
            -- Mismo título que la segunda: el cursor desempata por el código.
            ('d1000000-0000-4000-8000-000000000010', 'b1000000-0000-4000-8000-000000000003', 'Señales', 3, 'Ready'),
            ('d1000000-0000-4000-8000-000000000011', 'b1000000-0000-4000-8000-000000000004', 'Relleno', 1, 'Pending')
        ) AS v(code, album, title, number, status)
        JOIN catalog."Album" al ON al."AlbumCode" = v.album::uuid;
        """;
}

/// <summary>Una API con los datos de búsqueda, compartida por las pruebas de solo lectura.</summary>
public sealed class SearchCatalogFixture : IAsyncLifetime
{
    private readonly PostgresFixture _postgres = new();

    public CatalogApi Api { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _postgres.InitializeAsync();
        Api = await CatalogApi.StartAsync(_postgres);
        await Api.ExecuteAsync(SearchCatalog.Sql);
    }

    public async Task DisposeAsync()
    {
        await Api.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}
