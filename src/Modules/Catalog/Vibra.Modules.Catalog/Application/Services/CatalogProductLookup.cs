using BindSharp;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Modules.Catalog.Application.Repositories;
using static Vibra.Modules.Catalog.Application.Errors.RepositoryErrorTranslation;

namespace Vibra.Modules.Catalog.Application.Services;

internal sealed class CatalogProductLookup : ICatalogProductLookup
{
    private readonly ICatalogProductRepository _products;

    public CatalogProductLookup(ICatalogProductRepository products)
    {
        _products = products;
    }

    public Task<Result<CatalogProduct?, CatalogModuleError>> FindByStoreProductIdAsync(
        string storeProductId, CancellationToken cancellationToken) =>
        _products.FindByStoreProductIdAsync(storeProductId, cancellationToken)
            .MapErrorAsync(ToModuleError);
}
