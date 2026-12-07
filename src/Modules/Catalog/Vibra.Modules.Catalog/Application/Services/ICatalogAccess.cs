using BindSharp;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Catalog.Application.Errors;

namespace Vibra.Modules.Catalog.Application.Services;

/// <summary>
/// Derechos del usuario sobre el catálogo. Lo declara Catalog y lo implementa Billing, que ya depende
/// de Catalog: así Catalog no referencia a Billing (sería una referencia circular).
/// </summary>
public interface ICatalogAccess
{
    /// <summary>
    /// Lee los derechos del usuario con ese código público: una consulta por solicitud, no una por elemento.
    /// Devuelve <see cref="CatalogModuleError.UserNotFound"/> si la cuenta ya no existe.
    /// </summary>
    Task<Result<AccessSnapshot, CatalogModuleError>> GetAsync(Guid userCode, CancellationToken cancellationToken);
}
