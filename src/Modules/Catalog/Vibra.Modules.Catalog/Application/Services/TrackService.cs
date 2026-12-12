using BindSharp;
using BindSharp.Extensions;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Modules.Catalog.Application.Repositories;
using Vibra.Modules.Catalog.Application.Storage;
using Vibra.Modules.Catalog.Domain;
using Vibra.Shared.Domain;
using static Vibra.Modules.Catalog.Application.Errors.RepositoryErrorTranslation;

namespace Vibra.Modules.Catalog.Application.Services;

internal sealed class TrackService : ITrackService
{
    private readonly ITrackRepository _tracks;
    private readonly IAlbumRepository _albums;
    private readonly IImageUrlBuilder _images;
    private readonly ICatalogAccess _access;

    public TrackService(
        ITrackRepository tracks, IAlbumRepository albums, IImageUrlBuilder images, ICatalogAccess access)
    {
        _tracks = tracks;
        _albums = albums;
        _images = images;
        _access = access;
    }

    public Task<Result<Page<TrackResponse>, CatalogModuleError>> ListAsync(
        Guid userCode, PageRequest page, CancellationToken cancellationToken) =>
        _tracks.ListAsync(page, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(tracks => ToPageAsync(tracks, userCode, page, cancellationToken));

    public Task<Result<Page<TrackResponse>, CatalogModuleError>> ListByAlbumAsync(
        Guid userCode, Guid albumCode, PageRequest page, CancellationToken cancellationToken) =>
        _albums.FindAsync(albumCode, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .EnsureNotNullAsync(new CatalogModuleError.AlbumNotFound())
            .BindAsync(_ => _tracks.ListByAlbumAsync(albumCode, page, cancellationToken)
                .MapErrorAsync(ToModuleError))
            .BindAsync(tracks => ToPageAsync(tracks, userCode, page, cancellationToken));

    public Task<Result<TrackResponse, CatalogModuleError>> GetAsync(
        Guid userCode, Guid trackCode, CancellationToken cancellationToken) =>
        _tracks.FindAsync(trackCode, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .EnsureNotNullAsync(new CatalogModuleError.TrackNotFound())
            .BindAsync(track => _access.GetAsync(userCode, cancellationToken)
                .MapAsync(access => ToResponse(track, access)));

    // Los derechos se leen una vez para toda la página: sin una consulta por pista.
    private Task<Result<Page<TrackResponse>, CatalogModuleError>> ToPageAsync(
        IReadOnlyList<Track> tracks, Guid userCode, PageRequest page, CancellationToken cancellationToken) =>
        _access.GetAsync(userCode, cancellationToken)
            .MapAsync(access => Page.From(
                [.. tracks.Select(track => ToResponse(track, access))],
                page.Limit, CursorKind.Track, track => track.Id));

    private TrackResponse ToResponse(Track track, AccessSnapshot access) =>
        new(
            track.TrackCode,
            track.Title,
            new TrackAlbum(track.AlbumCode, track.AlbumTitle, _images.Cover(track.CoverKey)),
            [
                .. track.Artists.Select(artist =>
                    new ArtistResponse(artist.ArtistCode, artist.Name, _images.Artist(artist.ImageKey))),
            ],
            track.DiscNumber,
            track.TrackNumber,
            track.DurationMs,
            track.PriceCents,
            track.Currency,
            track.StoreProductId,
            access.IsTrackLocked(track.TrackCode, track.AlbumCode));
}
