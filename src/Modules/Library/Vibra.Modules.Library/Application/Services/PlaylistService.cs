using BindSharp;
using BindSharp.Extensions;
using Vibra.Modules.Identity.Application.Services;
using Vibra.Modules.Library.Application.Contracts;
using Vibra.Modules.Library.Application.Errors;
using Vibra.Modules.Library.Application.Repositories;
using Vibra.Modules.Library.Domain;
using Vibra.Shared.Domain;
using static Vibra.Modules.Library.Application.Errors.ErrorTranslation;

namespace Vibra.Modules.Library.Application.Services;

internal sealed class PlaylistService : IPlaylistService
{
    private readonly IPlaylistRepository _playlists;
    private readonly IUserLookup _users;

    public PlaylistService(IPlaylistRepository playlists, IUserLookup users)
    {
        _playlists = playlists;
        _users = users;
    }

    public Task<Result<Page<PlaylistResponse>, LibraryModuleError>> ListAsync(
        Guid userCode, PageRequest page, CancellationToken cancellationToken) =>
        FindUserIdAsync(userCode, cancellationToken)
            .BindAsync(userId => _playlists.ListAsync(userId, page, cancellationToken)
                .MapErrorAsync(ToModuleError))
            .MapAsync(playlists => Page.From(
                [.. playlists.Select(ToResponse)], page.Limit, CursorKind.Playlist, response => response.Id));

    public Task<Result<PlaylistResponse, LibraryModuleError>> GetAsync(
        Guid userCode, Guid playlistCode, CancellationToken cancellationToken) =>
        FindUserIdAsync(userCode, cancellationToken)
            .BindAsync(userId => _playlists.FindAsync(userId, playlistCode, cancellationToken)
                .MapErrorAsync(ToModuleError))
            .EnsureNotNullAsync(new LibraryModuleError.PlaylistNotFound())
            .MapAsync(ToResponse);

    public Task<Result<PlaylistResponse, LibraryModuleError>> CreateAsync(
        Guid userCode, CreatePlaylistRequest request, CancellationToken cancellationToken) =>
        FindUserIdAsync(userCode, cancellationToken)
            .BindAsync(userId => _playlists.CreateAsync(userId, request.Name.Trim(), cancellationToken)
                .MapErrorAsync(ToModuleError))
            .MapAsync(ToResponse);

    public Task<Result<PlaylistResponse, LibraryModuleError>> RenameAsync(
        Guid userCode, Guid playlistCode, RenamePlaylistRequest request, CancellationToken cancellationToken) =>
        FindUserIdAsync(userCode, cancellationToken)
            .BindAsync(userId => _playlists
                .RenameAsync(userId, playlistCode, request.Name.Trim(), cancellationToken)
                .MapErrorAsync(ToModuleError))
            .EnsureNotNullAsync(new LibraryModuleError.PlaylistNotFound())
            .MapAsync(ToResponse);

    public Task<Result<Unit, LibraryModuleError>> DeleteAsync(
        Guid userCode, Guid playlistCode, CancellationToken cancellationToken) =>
        FindUserIdAsync(userCode, cancellationToken)
            .BindAsync(userId => _playlists.DeleteAsync(userId, playlistCode, cancellationToken)
                .MapErrorAsync(ToModuleError))
            .BindAsync(deleted => deleted
                ? Result<Unit, LibraryModuleError>.Success(Unit.Value)
                : new LibraryModuleError.PlaylistNotFound());

    private Task<Result<long, LibraryModuleError>> FindUserIdAsync(
        Guid userCode, CancellationToken cancellationToken) =>
        _users.FindUserIdAsync(userCode, cancellationToken)
            .MapErrorAsync(ToModuleError);

    private static PlaylistResponse ToResponse(Playlist playlist) =>
        new(playlist.PlaylistCode, playlist.Name, playlist.TrackCount);
}
