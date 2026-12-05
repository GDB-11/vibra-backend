using BindSharp;
using Vibra.Modules.Identity.Application.Errors;

namespace Vibra.Modules.Identity.Application.Services;

/// <summary>
/// Resuelve el código público de una cuenta para otros módulos. El identificador interno solo
/// circula dentro del backend y nunca sale por la API.
/// </summary>
public interface IUserLookup
{
    /// <summary>Devuelve el identificador interno de la cuenta con ese código.</summary>
    Task<Result<long, IdentityModuleError>> FindUserIdAsync(Guid userCode, CancellationToken cancellationToken);
}
