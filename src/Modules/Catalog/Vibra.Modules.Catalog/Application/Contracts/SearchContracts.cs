using Vibra.Shared.Domain;

namespace Vibra.Modules.Catalog.Application.Contracts;

/// <summary>Grupo de resultados de la búsqueda.</summary>
public enum SearchType
{
    /// <summary>Artistas.</summary>
    Artist,

    /// <summary>Álbumes.</summary>
    Album,

    /// <summary>Pistas.</summary>
    Track,
}

/// <summary>Búsqueda pedida por el cliente, ya validada.</summary>
/// <param name="Query">Texto buscado, sin espacios en los extremos y en forma NFC.</param>
/// <param name="Type">Único grupo pedido; <c>null</c> para los tres.</param>
/// <param name="Page">Máximo por grupo y, con <paramref name="Type"/>, el cursor.</param>
public sealed record SearchRequest(string Query, SearchType? Type, PageRequest Page)
{
    public const int DefaultLimit = 5;
    public const int MaxLimit = 20;
    public const int MinQueryLength = 2;
    public const int MaxQueryLength = 100;

    /// <summary>Crea la petición a partir de los parámetros que ya comprobó el filtro de la consulta.</summary>
    public static SearchRequest Create(string? query, string? type, int? limit, string? cursor)
    {
        SearchType? parsed = TryParseType(type, out var value) ? value : null;
        Guid? after = parsed is { } only && PageCursor.TryDecode(cursor, CursorKindOf(only), out var code)
            ? code
            : null;

        return new SearchRequest(Clean(query), parsed, new PageRequest(limit ?? DefaultLimit, after));
    }

    /// <summary>Forma del texto que se valida y se busca.</summary>
    public static string Clean(string? query) => (query ?? string.Empty).Trim().Normalize();

    /// <summary>Lee el valor del parámetro <c>type</c>; distingue mayúsculas.</summary>
    public static bool TryParseType(string? value, out SearchType type)
    {
        (var known, type) = value switch
        {
            "artist" => (true, SearchType.Artist),
            "album" => (true, SearchType.Album),
            "track" => (true, SearchType.Track),
            _ => (false, default(SearchType)),
        };

        return known;
    }

    public static CursorKind CursorKindOf(SearchType type) =>
        type switch
        {
            SearchType.Artist => CursorKind.Artist,
            SearchType.Album => CursorKind.Album,
            SearchType.Track => CursorKind.Track,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
        };

    /// <summary>Indica si hay que buscar en el grupo.</summary>
    public bool Includes(SearchType type) => Type is null || Type == type;
}

/// <summary>Resultados de la búsqueda, con un cursor propio por grupo.</summary>
public sealed record SearchResponse(
    Page<ArtistResponse> Artists,
    Page<AlbumResponse> Albums,
    Page<TrackResponse> Tracks);
