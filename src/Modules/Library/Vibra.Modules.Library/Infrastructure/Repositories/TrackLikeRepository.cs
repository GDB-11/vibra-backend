using BindSharp;
using BindSharp.Extensions;
using Npgsql;
using Vibra.Modules.Library.Application.Errors;
using Vibra.Modules.Library.Application.Repositories;
using Vibra.Modules.Library.Infrastructure.Sql;
using Vibra.Shared.Infrastructure;

namespace Vibra.Modules.Library.Infrastructure.Repositories;

internal sealed class TrackLikeRepository : BaseDatabaseService, ITrackLikeRepository
{
    public TrackLikeRepository(NpgsqlDataSource dataSource)
        : base(dataSource)
    {
    }

    public Task<Result<IReadOnlyList<long>, RepositoryError>> ListAsync(
        long userId, long? afterTrackId, int take, CancellationToken cancellationToken) =>
        TryDbAsync(
                async () =>
                {
                    var parameters = new { UserId = userId, AfterTrackId = afterTrackId, Take = take };

                    if (afterTrackId is not null
                        && !await ExecuteScalarAsync<bool>(
                            TrackLikeRepositorySql.CursorExists, parameters, cancellationToken))
                        return null;

                    return (IReadOnlyList<long>?)await QueryAsync<long>(
                        TrackLikeRepositorySql.List, parameters, cancellationToken);
                },
                exception => (RepositoryError)new ListLikesFailed(exception),
                cancellationToken)
            .EnsureNotNullAsync((RepositoryError)new UnknownCursor());

    public Task<Result<Unit, RepositoryError>> AddAsync(
        long userId, long trackId, CancellationToken cancellationToken) =>
        WriteAsync(
            TrackLikeRepositorySql.Add,
            userId,
            trackId,
            exception => new AddLikeFailed(exception),
            cancellationToken);

    public Task<Result<Unit, RepositoryError>> RemoveAsync(
        long userId, long trackId, CancellationToken cancellationToken) =>
        WriteAsync(
            TrackLikeRepositorySql.Remove,
            userId,
            trackId,
            exception => new RemoveLikeFailed(exception),
            cancellationToken);

    private Task<Result<Unit, RepositoryError>> WriteAsync(
        string sql,
        long userId,
        long trackId,
        Func<Exception, RepositoryError> errorFactory,
        CancellationToken cancellationToken) =>
        TryDbAsync(
            async () =>
            {
                await ExecuteAsync(sql, new { UserId = userId, TrackId = trackId }, cancellationToken);

                return Unit.Value;
            },
            errorFactory,
            cancellationToken);
}
