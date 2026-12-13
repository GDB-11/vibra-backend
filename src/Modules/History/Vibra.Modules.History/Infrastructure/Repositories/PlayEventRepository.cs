using BindSharp;
using BindSharp.Extensions;
using Npgsql;
using Vibra.Modules.History.Application.Errors;
using Vibra.Modules.History.Application.Repositories;
using Vibra.Modules.History.Domain;
using Vibra.Modules.History.Infrastructure.Sql;
using Vibra.Shared.Domain;
using Vibra.Shared.Infrastructure;

namespace Vibra.Modules.History.Infrastructure.Repositories;

internal sealed class PlayEventRepository : BaseDatabaseService, IPlayEventRepository
{
    public PlayEventRepository(NpgsqlDataSource dataSource)
        : base(dataSource)
    {
    }

    public Task<Result<Unit, RepositoryError>> RecordAsync(
        long userId, long trackId, DateTimeOffset playedAt, int playedMs, CancellationToken cancellationToken) =>
        TryDbAsync(
            async () =>
            {
                await ExecuteAsync(
                    PlayEventRepositorySql.Record,
                    new { UserId = userId, TrackId = trackId, PlayedAt = playedAt, PlayedMs = playedMs },
                    cancellationToken);

                return Unit.Value;
            },
            exception => (RepositoryError)new RecordPlayFailed(exception),
            cancellationToken);

    public Task<Result<IReadOnlyList<PlayEvent>, RepositoryError>> ListAsync(
        long userId, PageRequest page, CancellationToken cancellationToken) =>
        TryDbAsync(
                async () =>
                {
                    var parameters = new { UserId = userId, page.After, Take = page.Limit + 1 };

                    if (page.After is not null
                        && !await ExecuteScalarAsync<bool>(
                            PlayEventRepositorySql.CursorExists, parameters, cancellationToken))
                        return null;

                    var rows = await QueryAsync<PlayEventRow>(
                        PlayEventRepositorySql.List, parameters, cancellationToken);

                    return (IReadOnlyList<PlayEvent>?)[.. rows.Select(row => row.ToPlayEvent())];
                },
                exception => (RepositoryError)new ListPlaysFailed(exception),
                cancellationToken)
            .EnsureNotNullAsync((RepositoryError)new UnknownCursor());
}
