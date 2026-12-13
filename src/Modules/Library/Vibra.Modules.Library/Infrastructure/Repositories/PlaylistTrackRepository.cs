using BindSharp;
using BindSharp.Extensions;
using Dapper;
using Npgsql;
using Vibra.Modules.Library.Application.Errors;
using Vibra.Modules.Library.Application.Repositories;
using Vibra.Modules.Library.Domain;
using Vibra.Modules.Library.Infrastructure.Sql;
using Vibra.Shared.Domain;
using Vibra.Shared.Infrastructure;

namespace Vibra.Modules.Library.Infrastructure.Repositories;

internal sealed class PlaylistTrackRepository : BaseDatabaseService, IPlaylistTrackRepository
{
    public PlaylistTrackRepository(NpgsqlDataSource dataSource)
        : base(dataSource)
    {
    }

    public Task<Result<IReadOnlyList<PlaylistEntry>, RepositoryError>> ListAsync(
        long userId, Guid playlistCode, PageRequest page, CancellationToken cancellationToken) =>
        TryDbAsync(
                () => ReadPageAsync(userId, playlistCode, page, cancellationToken),
                exception => (RepositoryError)new ListPlaylistTracksFailed(exception),
                cancellationToken)
            .BindAsync(result => result);

    public Task<Result<PlaylistEntry, RepositoryError>> AddAsync(
        long userId, Guid playlistCode, long trackId, int maxEntries, CancellationToken cancellationToken) =>
        InPlaylistAsync<PlaylistEntry>(
            userId,
            playlistCode,
            async (connection, transaction, playlistId) =>
            {
                var parameters = new { PlaylistId = playlistId, TrackId = trackId };

                if (await connection.ExecuteScalarAsync<int>(Command(
                        PlaylistTrackRepositorySql.Count, parameters, cancellationToken, transaction)) >= maxEntries)
                    return new PlaylistIsFull();

                var row = await connection.QuerySingleAsync<PlaylistEntryRow>(Command(
                    PlaylistTrackRepositorySql.Append, parameters, cancellationToken, transaction));

                return row.ToEntry();
            },
            exception => new AddPlaylistTrackFailed(exception),
            cancellationToken);

    public Task<Result<Unit, RepositoryError>> MoveAsync(
        long userId, Guid playlistCode, Guid entryCode, int position, CancellationToken cancellationToken) =>
        InPlaylistAsync<Unit>(
            userId,
            playlistCode,
            async (connection, transaction, playlistId) =>
            {
                var codes = (await connection.QueryAsync<Guid>(Command(
                    PlaylistTrackRepositorySql.OrderedCodes,
                    new { PlaylistId = playlistId },
                    cancellationToken,
                    transaction))).AsList();

                if (!codes.Remove(entryCode))
                    return new EntryMissing();

                codes.Insert(Math.Min(position, codes.Count), entryCode);

                await connection.ExecuteAsync(Command(
                    PlaylistTrackRepositorySql.Reorder,
                    new { PlaylistId = playlistId, Codes = codes.ToArray() },
                    cancellationToken,
                    transaction));

                return Unit.Value;
            },
            exception => new MovePlaylistTrackFailed(exception),
            cancellationToken);

    public Task<Result<Unit, RepositoryError>> RemoveAsync(
        long userId, Guid playlistCode, Guid entryCode, CancellationToken cancellationToken) =>
        InPlaylistAsync<Unit>(
            userId,
            playlistCode,
            async (connection, transaction, playlistId) =>
            {
                var removed = await connection.ExecuteAsync(Command(
                    PlaylistTrackRepositorySql.Remove,
                    new { PlaylistId = playlistId, EntryCode = entryCode },
                    cancellationToken,
                    transaction));

                return removed > 0 ? Unit.Value : new EntryMissing();
            },
            exception => new RemovePlaylistTrackFailed(exception),
            cancellationToken);

    private async Task<Result<IReadOnlyList<PlaylistEntry>, RepositoryError>> ReadPageAsync(
        long userId, Guid playlistCode, PageRequest page, CancellationToken cancellationToken)
    {
        var playlistId = await QuerySingleOrDefaultAsync<long?>(
            PlaylistTrackRepositorySql.FindPlaylist,
            new { UserId = userId, PlaylistCode = playlistCode },
            cancellationToken);

        if (playlistId is null)
            return new PlaylistMissing();

        var parameters = new { PlaylistId = playlistId.Value, page.After, Take = page.Limit + 1 };

        if (page.After is not null
            && !await ExecuteScalarAsync<bool>(
                PlaylistTrackRepositorySql.CursorExists, parameters, cancellationToken))
            return new UnknownCursor();

        var rows = await QueryAsync<PlaylistEntryRow>(
            PlaylistTrackRepositorySql.List, parameters, cancellationToken);

        return Result<IReadOnlyList<PlaylistEntry>, RepositoryError>.Success(
            [.. rows.Select(row => row.ToEntry())]);
    }

    // Bloquea la lista del usuario durante la escritura.
    private Task<Result<T, RepositoryError>> InPlaylistAsync<T>(
        long userId,
        Guid playlistCode,
        Func<NpgsqlConnection, NpgsqlTransaction, long, Task<Result<T, RepositoryError>>> operation,
        Func<Exception, RepositoryError> errorFactory,
        CancellationToken cancellationToken) =>
        TryTransactionAsync(
            async (connection, transaction) =>
            {
                var playlistId = await connection.QuerySingleOrDefaultAsync<long?>(Command(
                    PlaylistTrackRepositorySql.LockPlaylist,
                    new { UserId = userId, PlaylistCode = playlistCode },
                    cancellationToken,
                    transaction));

                return playlistId is { } id
                    ? await operation(connection, transaction, id)
                    : new PlaylistMissing();
            },
            errorFactory,
            cancellationToken);
}
