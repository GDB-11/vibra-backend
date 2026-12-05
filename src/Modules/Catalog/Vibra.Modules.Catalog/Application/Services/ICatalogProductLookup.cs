using BindSharp;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Catalog.Application.Errors;

namespace Vibra.Modules.Catalog.Application.Services;

/// <summary>Busca productos del catálogo por su identificador de la tienda, para otros módulos.</summary>
public interface ICatalogProductLookup
{
    /// <summary>
    /// La pista o el álbum visible con ese <c>StoreProductId</c>, o <c>null</c> si no hay ninguno.
    /// </summary>
    Task<Result<CatalogProduct?, CatalogModuleError>> FindByStoreProductIdAsync(
        string storeProductId, CancellationToken cancellationToken);
}
