using Microsoft.AspNetCore.Mvc;
using Vibra.Modules.Identity.Application.Errors;
using Vibra.Shared.Api;

namespace Vibra.Modules.Identity.Api.ErrorMappers;

internal sealed class MeErrorMapper : IMeErrorMapper
{
    public ProblemDetails Map(IdentityModuleError error) =>
        error switch
        {
            // El token es válido pero su cuenta ya no existe: la sesión no sirve.
            IdentityModuleError.UserNotFound => Problems.Unauthorized(),
            IdentityModuleError.DataAccess => Problems.Unexpected(),
            // Este controlador no los produce.
            IdentityModuleError.Validation or IdentityModuleError.DuplicateEmail
                or IdentityModuleError.InvalidCredentials or IdentityModuleError.InvalidRefreshToken =>
                Problems.Unexpected(),
        };
}
