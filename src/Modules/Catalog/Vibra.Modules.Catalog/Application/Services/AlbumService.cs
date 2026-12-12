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

internal sealed class AlbumService : IAlbumService
{
    private readonly IAlbumRepository _albums;
    private readonly IArtistRepository _artists;
    private readonly IImageUrlBuilder _images;
    private readonly ICatalogAccess _access;

    public AlbumService(
        IAlbumRepository albums, IArtistRepository artists, IImageUrlBuilder images, ICatalogAccess access)
    {
        _albums = albums;
        _artists = artists;
        _images = images;
        _access = access;
    }

    public Task<Result<Page<AlbumResponse>, CatalogModuleError>> ListAsync(
        Guid userCode, PageRequest page, CancellationToken cancellationToken) =>
        _albums.ListAsync(page, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(albums => ToPageAsync(albums, userCode, page, cancellationToken));

    public Task<Result<Page<AlbumResponse>, CatalogModuleError>> ListByArtistAsync(
        Guid userCode, Guid artistCode, PageRequest page, CancellationToken cancellationToken) =>
        _artists.FindAsync(artistCode, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .EnsureNotNullAsync(new CatalogModuleError.ArtistNotFound())
            .BindAsync(_ => _albums.ListByArtistAsync(artistCode, page, cancellationToken)
                .MapErrorAsync(ToModuleError))
            .BindAsync(albums => ToPageAsync(albums, userCode, page, cancellationToken));

    public Task<Result<AlbumResponse, CatalogModuleError>> GetAsync(
        Guid userCode, Guid albumCode, CancellationToken cancellationToken) =>
        _albums.FindAsync(albumCode, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .EnsureNotNullAsync(new CatalogModuleError.AlbumNotFound())
            .BindAsync(album => _access.GetAsync(userCode, cancellationToken)
                .MapAsync(access => ToResponse(album, access)));

    // Los derechos se leen una vez para toda la página: sin una consulta por álbum.
    private Task<Result<Page<AlbumResponse>, CatalogModuleError>> ToPageAsync(
        IReadOnlyList<Album> albums, Guid userCode, PageRequest page, CancellationToken cancellationToken) =>
        _access.GetAsync(userCode, cancellationToken)
            .MapAsync(access => Page.From(
                [.. albums.Select(album => ToResponse(album, access))],
                page.Limit, CursorKind.Album, album => album.Id));

    private AlbumResponse ToResponse(Album album, AccessSnapshot access) =>
        new(
            album.AlbumCode,
            album.Title,
            new ArtistResponse(album.Artist.ArtistCode, album.Artist.Name, _images.Artist(album.Artist.ImageKey)),
            album.ReleaseDate,
            album.TrackCount,
            album.PriceCents,
            album.Currency,
            album.StoreProductId,
            _images.Cover(album.CoverKey),
            access.IsAlbumLocked(album.AlbumCode));
}
