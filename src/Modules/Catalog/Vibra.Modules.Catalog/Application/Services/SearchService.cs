using BindSharp;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Modules.Catalog.Application.Repositories;
using Vibra.Shared.Domain;
using static Vibra.Modules.Catalog.Application.Errors.RepositoryErrorTranslation;

namespace Vibra.Modules.Catalog.Application.Services;

internal sealed class SearchService : ISearchService
{
    private readonly IArtistRepository _artists;
    private readonly IAlbumRepository _albums;
    private readonly ITrackRepository _tracks;
    private readonly CatalogResponses _responses;
    private readonly ICatalogAccess _access;

    public SearchService(
        IArtistRepository artists,
        IAlbumRepository albums,
        ITrackRepository tracks,
        CatalogResponses responses,
        ICatalogAccess access)
    {
        _artists = artists;
        _albums = albums;
        _tracks = tracks;
        _responses = responses;
        _access = access;
    }

    // Los derechos se leen una vez para todos los grupos.
    public Task<Result<SearchResponse, CatalogModuleError>> SearchAsync(
        Guid userCode, SearchRequest request, CancellationToken cancellationToken) =>
        _access.GetAsync(userCode, cancellationToken)
            .BindAsync(access => ArtistsAsync(request, cancellationToken)
                .BindAsync(artists => AlbumsAsync(request, access, cancellationToken)
                    .BindAsync(albums => TracksAsync(request, access, cancellationToken)
                        .MapAsync(tracks => new SearchResponse(artists, albums, tracks)))));

    private Task<Result<Page<ArtistResponse>, CatalogModuleError>> ArtistsAsync(
        SearchRequest request, CancellationToken cancellationToken) =>
        GroupAsync(
            request,
            SearchType.Artist,
            () => _artists.SearchAsync(request.Query, request.Page, cancellationToken),
            _responses.Artist,
            artist => artist.Id);

    private Task<Result<Page<AlbumResponse>, CatalogModuleError>> AlbumsAsync(
        SearchRequest request, AccessSnapshot access, CancellationToken cancellationToken) =>
        GroupAsync(
            request,
            SearchType.Album,
            () => _albums.SearchAsync(request.Query, request.Page, cancellationToken),
            album => _responses.Album(album, access),
            album => album.Id);

    private Task<Result<Page<TrackResponse>, CatalogModuleError>> TracksAsync(
        SearchRequest request, AccessSnapshot access, CancellationToken cancellationToken) =>
        GroupAsync(
            request,
            SearchType.Track,
            () => _tracks.SearchAsync(request.Query, request.Page, cancellationToken),
            track => _responses.Track(track, access),
            track => track.Id);

    // Un grupo que no se pidió queda vacío sin consultar la base de datos.
    private static Task<Result<Page<TResponse>, CatalogModuleError>> GroupAsync<TItem, TResponse>(
        SearchRequest request,
        SearchType type,
        Func<Task<Result<IReadOnlyList<TItem>, RepositoryError>>> search,
        Func<TItem, TResponse> map,
        Func<TResponse, Guid> code) =>
        request.Includes(type)
            ? search()
                .MapErrorAsync(ToModuleError)
                .MapAsync(items => Page.From(
                    [.. items.Select(map)], request.Page.Limit, SearchRequest.CursorKindOf(type), code))
            : Task.FromResult(Result<Page<TResponse>, CatalogModuleError>.Success(new Page<TResponse>([], null)));
}
