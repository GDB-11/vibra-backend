using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Catalog.Application.Storage;
using Vibra.Modules.Catalog.Domain;

namespace Vibra.Modules.Catalog.Application.Services;

/// <summary>Convierte las entidades del catálogo en las respuestas de la API.</summary>
internal sealed class CatalogResponses
{
    private readonly IImageUrlBuilder _images;

    public CatalogResponses(IImageUrlBuilder images)
    {
        _images = images;
    }

    public ArtistResponse Artist(Artist artist) =>
        new(artist.ArtistCode, artist.Name, _images.Artist(artist.ImageKey));

    public AlbumResponse Album(Album album, AccessSnapshot access) =>
        new(
            album.AlbumCode,
            album.Title,
            Artist(album.Artist),
            album.ReleaseDate,
            album.TrackCount,
            album.PriceCents,
            album.Currency,
            album.StoreProductId,
            _images.Cover(album.CoverKey),
            access.IsAlbumLocked(album.AlbumCode));

    public TrackResponse Track(Track track, AccessSnapshot access) =>
        new(
            track.TrackCode,
            track.Title,
            new TrackAlbum(track.AlbumCode, track.AlbumTitle, _images.Cover(track.CoverKey)),
            [.. track.Artists.Select(Artist)],
            track.DiscNumber,
            track.TrackNumber,
            track.DurationMs,
            track.PriceCents,
            track.Currency,
            track.StoreProductId,
            access.IsTrackLocked(track.TrackCode, track.AlbumCode));
}
