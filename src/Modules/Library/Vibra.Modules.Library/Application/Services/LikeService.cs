using BindSharp;
using BindSharp.Extensions;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Modules.Catalog.Application.Services;
using Vibra.Modules.Identity.Application.Services;
using Vibra.Modules.Library.Application.Errors;
using Vibra.Modules.Library.Application.Repositories;
using Vibra.Shared.Domain;
using static Vibra.Modules.Library.Application.Errors.ErrorTranslation;

namespace Vibra.Modules.Library.Application.Services;

internal sealed class LikeService : ILikeService
{
    private readonly ITrackLikeRepository _likes;
    private readonly IUserLookup _users;
    private readonly ITrackLookup _tracks;
    private readonly ICatalogCodeLookup _catalogCodes;
    private readonly ITrackDirectory _directory;

    public LikeService(
        ITrackLikeRepository likes,
        IUserLookup users,
        ITrackLookup tracks,
        ICatalogCodeLookup catalogCodes,
        ITrackDirectory directory)
    {
        _likes = likes;
        _users = users;
        _tracks = tracks;
        _catalogCodes = catalogCodes;
        _directory = directory;
    }

    public Task<Result<Page<TrackResponse>, LibraryModuleError>> ListAsync(
        Guid userCode, PageRequest page, CancellationToken cancellationToken) =>
        FindUserIdAsync(userCode, cancellationToken)
            .BindAsync(userId => FindCursorAsync(page.After, cancellationToken)
                .BindAsync(afterTrackId => _likes
                    .ListAsync(userId, afterTrackId, page.Limit + 1, cancellationToken)
                    .MapErrorAsync(ToModuleError)))
            .BindAsync(trackIds => ToPageAsync(userCode, trackIds, page, cancellationToken));

    public Task<Result<Unit, LibraryModuleError>> LikeAsync(
        Guid userCode, Guid trackCode, CancellationToken cancellationToken) =>
        FindUserIdAsync(userCode, cancellationToken)
            .BindAsync(userId => _tracks.FindReadyTrackIdAsync(trackCode, cancellationToken)
                .MapErrorAsync(ToModuleError)
                .BindAsync(trackId => _likes.AddAsync(userId, trackId, cancellationToken)
                    .MapErrorAsync(ToModuleError)));

    public Task<Result<Unit, LibraryModuleError>> UnlikeAsync(
        Guid userCode, Guid trackCode, CancellationToken cancellationToken) =>
        FindUserIdAsync(userCode, cancellationToken)
            .BindAsync(userId => _tracks.FindTrackIdAsync(trackCode, cancellationToken)
                .MapErrorAsync(ToModuleError)
                .BindAsync(trackId => _likes.RemoveAsync(userId, trackId, cancellationToken)
                    .MapErrorAsync(ToModuleError)));

    private Task<Result<long, LibraryModuleError>> FindUserIdAsync(
        Guid userCode, CancellationToken cancellationToken) =>
        _users.FindUserIdAsync(userCode, cancellationToken)
            .MapErrorAsync(ToModuleError);

    // El cursor es el código de la última pista; una que no existe es un cursor inválido, no un 404.
    private Task<Result<long?, LibraryModuleError>> FindCursorAsync(
        Guid? after, CancellationToken cancellationToken) =>
        after is { } trackCode
            ? _tracks.FindTrackIdAsync(trackCode, cancellationToken)
                .MapAsync(trackId => (long?)trackId)
                .MapErrorAsync(error => error is CatalogModuleError.TrackNotFound
                    ? InvalidCursor()
                    : ToModuleError(error))
            : Task.FromResult(Result<long?, LibraryModuleError>.Success(null));

    // Los códigos incluyen las pistas ocultas, para que el cursor avance aunque la última no se vea.
    private Task<Result<Page<TrackResponse>, LibraryModuleError>> ToPageAsync(
        Guid userCode, IReadOnlyList<long> trackIds, PageRequest page, CancellationToken cancellationToken) =>
        _catalogCodes.MapTrackCodesAsync(trackIds, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .MapAsync(codes => Page.From(trackIds, page.Limit, CursorKind.TrackLike, trackId => codes[trackId]))
            .BindAsync(ids => _directory.MapTracksAsync(userCode, ids.Items, cancellationToken)
                .MapErrorAsync(ToModuleError)
                .MapAsync(tracks => new Page<TrackResponse>(
                    [.. ids.Items.Where(tracks.ContainsKey).Select(trackId => tracks[trackId])],
                    ids.NextCursor)));
}
