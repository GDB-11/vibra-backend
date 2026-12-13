using BindSharp;
using BindSharp.Extensions;
using Npgsql;
using Vibra.Modules.Library.Application.Errors;
using Vibra.Modules.Library.Application.Repositories;
using Vibra.Modules.Library.Domain;
using Vibra.Modules.Library.Infrastructure.Sql;
using Vibra.Shared.Domain;
using Vibra.Shared.Infrastructure;

namespace Vibra.Modules.Library.Infrastructure.Repositories;

internal sealed class PlaylistRepository : BaseDatabaseService, IPlaylistRepository
{
    public PlaylistRepository(NpgsqlDataSource dataSource)
        : base(dataSource)
    {
    }

    public Task<Result<IReadOnlyList<Playlist>, RepositoryError>> ListAsync(
        long userId, PageRequest page, CancellationToken cancellationToken) =>
        TryDbAsync(
                async () =>
                {
                    var parameters = new { UserId = userId, page.After, Take = page.Limit + 1 };

                    if (page.After is not null
                        && !await ExecuteScalarAsync<bool>(
                            PlaylistRepositorySql.CursorExists, parameters, cancellationToken))
                        return null;

                    var rows = await QueryAsync<PlaylistRow>(
                        PlaylistRepositorySql.List, parameters, cancellationToken);

                    return (IReadOnlyList<Playlist>?)[.. rows.Select(row => row.ToPlaylist())];
                },
                exception => (RepositoryError)new ListPlaylistsFailed(exception),
                cancellationToken)
            .EnsureNotNullAsync((RepositoryError)new UnknownCursor());

    public Task<Result<Playlist?, RepositoryError>> FindAsync(
        long userId, Guid playlistCode, CancellationToken cancellationToken) =>
        TryDbAsync(
            async () => (await QuerySingleOrDefaultAsync<PlaylistRow>(
                PlaylistRepositorySql.Find,
                new { UserId = userId, PlaylistCode = playlistCode },
                cancellationToken))?.ToPlaylist(),
            exception => (RepositoryError)new FindPlaylistFailed(exception),
            cancellationToken);

    public Task<Result<Playlist, RepositoryError>> CreateAsync(
        long userId, string name, CancellationToken cancellationToken) =>
        TryDbAsync(
            async () => (await QuerySingleOrDefaultAsync<PlaylistRow>(
                PlaylistRepositorySql.Create,
                new { UserId = userId, Name = name },
                cancellationToken))!.ToPlaylist(),
            exception => (RepositoryError)new CreatePlaylistFailed(exception),
            cancellationToken);

    public Task<Result<Playlist?, RepositoryError>> RenameAsync(
        long userId, Guid playlistCode, string name, CancellationToken cancellationToken) =>
        TryDbAsync(
            async () => (await QuerySingleOrDefaultAsync<PlaylistRow>(
                PlaylistRepositorySql.Rename,
                new { UserId = userId, PlaylistCode = playlistCode, Name = name },
                cancellationToken))?.ToPlaylist(),
            exception => (RepositoryError)new RenamePlaylistFailed(exception),
            cancellationToken);

    public Task<Result<bool, RepositoryError>> DeleteAsync(
        long userId, Guid playlistCode, CancellationToken cancellationToken) =>
        TryDbAsync(
            async () => await ExecuteAsync(
                PlaylistRepositorySql.Delete,
                new { UserId = userId, PlaylistCode = playlistCode },
                cancellationToken) > 0,
            exception => (RepositoryError)new DeletePlaylistFailed(exception),
            cancellationToken);
}
