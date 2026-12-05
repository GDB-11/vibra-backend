using BindSharp;
using Npgsql;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Modules.Catalog.Application.Repositories;
using Vibra.Modules.Catalog.Infrastructure.Sql;
using Vibra.Shared.Infrastructure;

namespace Vibra.Modules.Catalog.Infrastructure.Repositories;

internal sealed class CatalogProductRepository : BaseDatabaseService, ICatalogProductRepository
{
    public CatalogProductRepository(NpgsqlDataSource dataSource)
        : base(dataSource)
    {
    }

    public Task<Result<CatalogProduct?, RepositoryError>> FindByStoreProductIdAsync(
        string storeProductId, CancellationToken cancellationToken) =>
        TryDbAsync(
                () => QuerySingleOrDefaultAsync<CatalogProductRow>(
                    CatalogProductRepositorySql.FindByStoreProductId,
                    new { StoreProductId = storeProductId },
                    cancellationToken),
                exception => (RepositoryError)new FindProductFailed(exception),
                cancellationToken)
            .MapAsync(row => row?.ToProduct());
}
