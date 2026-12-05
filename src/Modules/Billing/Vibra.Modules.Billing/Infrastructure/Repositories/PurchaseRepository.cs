using BindSharp;
using Npgsql;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Modules.Billing.Application.Repositories;
using Vibra.Modules.Billing.Domain;
using Vibra.Modules.Billing.Infrastructure.Sql;
using Vibra.Shared.Infrastructure;

namespace Vibra.Modules.Billing.Infrastructure.Repositories;

internal sealed class PurchaseRepository : BaseDatabaseService, IPurchaseRepository
{
    public PurchaseRepository(NpgsqlDataSource dataSource)
        : base(dataSource)
    {
    }

    public Task<Result<IReadOnlyList<PurchasedItem>, RepositoryError>> ListItemsAsync(
        long userId, CancellationToken cancellationToken) =>
        TryDbAsync(
            async () =>
            {
                var rows = await QueryAsync<PurchasedItemRow>(
                    PurchaseRepositorySql.ListItems, new { UserId = userId }, cancellationToken);

                return (IReadOnlyList<PurchasedItem>)[.. rows.Select(row => row.ToItem())];
            },
            exception => (RepositoryError)new ListPurchasedItemsFailed(exception),
            cancellationToken);

    public Task<Result<bool, RepositoryError>> CoversTrackAsync(
        long userId, long trackId, long albumId, CancellationToken cancellationToken) =>
        TryDbAsync(
            () => ExecuteScalarAsync<bool>(
                PurchaseRepositorySql.CoversTrack,
                new { UserId = userId, TrackId = trackId, AlbumId = albumId },
                cancellationToken),
            exception => (RepositoryError)new CheckPurchaseFailed(exception),
            cancellationToken);
}
