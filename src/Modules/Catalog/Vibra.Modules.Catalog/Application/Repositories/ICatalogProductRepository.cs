using BindSharp;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Catalog.Application.Errors;

namespace Vibra.Modules.Catalog.Application.Repositories;

internal interface ICatalogProductRepository
{
    Task<Result<CatalogProduct?, RepositoryError>> FindByStoreProductIdAsync(
        string storeProductId, CancellationToken cancellationToken);
}
