using BindSharp;
using Vibra.Modules.Identity.Application.Contracts;
using Vibra.Modules.Identity.Application.Errors;

namespace Vibra.Modules.Identity.Application.Services;

/// <summary>Datos de la cuenta.</summary>
public interface IUserProfileService
{
    /// <summary>Devuelve la cuenta con ese código público.</summary>
    Task<Result<UserProfileResponse, IdentityModuleError>> GetCurrentAsync(
        Guid userCode, CancellationToken cancellationToken);
}
