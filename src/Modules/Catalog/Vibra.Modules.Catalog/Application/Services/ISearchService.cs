using BindSharp;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Catalog.Application.Errors;

namespace Vibra.Modules.Catalog.Application.Services;

/// <summary>Búsqueda en el catálogo.</summary>
public interface ISearchService
{
    /// <summary>Busca artistas, álbumes y pistas, con <c>IsLocked</c> calculado para el usuario.</summary>
    Task<Result<SearchResponse, CatalogModuleError>> SearchAsync(
        Guid userCode, SearchRequest request, CancellationToken cancellationToken);
}
