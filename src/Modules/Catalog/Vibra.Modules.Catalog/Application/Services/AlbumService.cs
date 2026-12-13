using BindSharp;
using BindSharp.Extensions;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Modules.Catalog.Application.Repositories;
using Vibra.Modules.Catalog.Domain;
using Vibra.Shared.Domain;
using static Vibra.Modules.Catalog.Application.Errors.RepositoryErrorTranslation;

namespace Vibra.Modules.Catalog.Application.Services;

internal sealed class AlbumService : IAlbumService
{
    private readonly IAlbumRepository _albums;
    private readonly IArtistRepository _artists;
    private readonly CatalogResponses _responses;
    private readonly ICatalogAccess _access;

    public AlbumService(
        IAlbumRepository albums, IArtistRepository artists, CatalogResponses responses, ICatalogAccess access)
    {
        _albums = albums;
        _artists = artists;
        _responses = responses;
        _access = access;
    }

    public Task<Result<Page<AlbumResponse>, CatalogModuleError>> ListAsync(
        Guid userCode, PageRequest page, CancellationToken cancellationToken) =>
        _albums.ListAsync(page, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(albums => ToPageAsync(albums, userCode, page, cancellationToken));

    public Task<Result<Page<AlbumResponse>, CatalogModuleError>> ListNewReleasesAsync(
        Guid userCode, PageRequest page, CancellationToken cancellationToken) =>
        _albums.ListNewReleasesAsync(page, cancellationToken)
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
                .MapAsync(access => _responses.Album(album, access)));

    // Los derechos se leen una vez para toda la página: sin una consulta por álbum.
    private Task<Result<Page<AlbumResponse>, CatalogModuleError>> ToPageAsync(
        IReadOnlyList<Album> albums, Guid userCode, PageRequest page, CancellationToken cancellationToken) =>
        _access.GetAsync(userCode, cancellationToken)
            .MapAsync(access => Page.From(
                [.. albums.Select(album => _responses.Album(album, access))],
                page.Limit, CursorKind.Album, album => album.Id));
}
