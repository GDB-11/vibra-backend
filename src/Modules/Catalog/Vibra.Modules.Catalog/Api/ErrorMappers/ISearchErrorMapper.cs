using Vibra.Modules.Catalog.Api.Controllers;
using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Shared.Api;

namespace Vibra.Modules.Catalog.Api.ErrorMappers;

/// <summary>Mapeador de errores de <see cref="SearchController"/>.</summary>
public interface ISearchErrorMapper : IErrorHttpMapper<CatalogModuleError>;
