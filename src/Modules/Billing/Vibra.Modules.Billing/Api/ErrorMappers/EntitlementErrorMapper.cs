using Microsoft.AspNetCore.Mvc;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Shared.Api;

namespace Vibra.Modules.Billing.Api.ErrorMappers;

internal sealed class EntitlementErrorMapper : IEntitlementErrorMapper
{
    public ProblemDetails Map(BillingModuleError error) =>
        error switch
        {
            // El token es válido pero su cuenta ya no existe: la sesión no sirve.
            BillingModuleError.UserNotFound => Problems.Unauthorized(),
            BillingModuleError.DataAccess => Problems.Unexpected(),
            // Este controlador no lo produce.
            BillingModuleError.TrackNotFound => Problems.Unexpected(),
        };
}
