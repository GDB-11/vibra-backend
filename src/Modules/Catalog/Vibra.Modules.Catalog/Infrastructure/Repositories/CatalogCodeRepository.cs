using BindSharp;
using Npgsql;
using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Modules.Catalog.Application.Repositories;
using Vibra.Modules.Catalog.Infrastructure.Sql;
using Vibra.Shared.Infrastructure;

namespace Vibra.Modules.Catalog.Infrastructure.Repositories;

internal sealed class CatalogCodeRepository : BaseDatabaseService, ICatalogCodeRepository
{
    public CatalogCodeRepository(NpgsqlDataSource dataSource)
        : base(dataSource)
    {
    }

    public Task<Result<IReadOnlyList<Guid>, RepositoryError>> FindTrackCodesAsync(
        IReadOnlyCollection<long> trackIds, CancellationToken cancellationToken) =>
        FindAsync(
            CatalogCodeRepositorySql.Tracks,
            trackIds,
            exception => new FindTrackCodesFailed(exception),
            cancellationToken);

    public Task<Result<IReadOnlyList<Guid>, RepositoryError>> FindAlbumCodesAsync(
        IReadOnlyCollection<long> albumIds, CancellationToken cancellationToken) =>
        FindAsync(
            CatalogCodeRepositorySql.Albums,
            albumIds,
            exception => new FindAlbumCodesFailed(exception),
            cancellationToken);

    public Task<Result<IReadOnlyDictionary<long, Guid>, RepositoryError>> MapTrackCodesAsync(
        IReadOnlyCollection<long> trackIds, CancellationToken cancellationToken) =>
        MapAsync(
            CatalogCodeRepositorySql.TrackPairs,
            trackIds,
            exception => new MapTrackCodesFailed(exception),
            cancellationToken);

    public Task<Result<IReadOnlyDictionary<long, Guid>, RepositoryError>> MapAlbumCodesAsync(
        IReadOnlyCollection<long> albumIds, CancellationToken cancellationToken) =>
        MapAsync(
            CatalogCodeRepositorySql.AlbumPairs,
            albumIds,
            exception => new MapAlbumCodesFailed(exception),
            cancellationToken);

    private Task<Result<IReadOnlyDictionary<long, Guid>, RepositoryError>> MapAsync(
        string sql,
        IReadOnlyCollection<long> ids,
        Func<Exception, RepositoryError> errorFactory,
        CancellationToken cancellationToken) =>
        TryDbAsync(
            async () =>
            {
                if (ids.Count == 0)
                    return (IReadOnlyDictionary<long, Guid>)new Dictionary<long, Guid>();

                var rows = await QueryAsync<CodeRow>(sql, new { Ids = ids.ToArray() }, cancellationToken);

                return (IReadOnlyDictionary<long, Guid>)rows.ToDictionary(row => row.Id, row => row.Code);
            },
            errorFactory,
            cancellationToken);

    private Task<Result<IReadOnlyList<Guid>, RepositoryError>> FindAsync(
        string sql,
        IReadOnlyCollection<long> ids,
        Func<Exception, RepositoryError> errorFactory,
        CancellationToken cancellationToken) =>
        TryDbAsync(
            async () => ids.Count == 0
                ? []
                : await QueryAsync<Guid>(sql, new { Ids = ids.ToArray() }, cancellationToken),
            errorFactory,
            cancellationToken);
}
