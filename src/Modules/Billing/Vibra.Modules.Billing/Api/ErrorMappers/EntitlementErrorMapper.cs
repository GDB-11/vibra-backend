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
            // Este controlador no los produce.
            BillingModuleError.TrackNotFound or BillingModuleError.Validation or BillingModuleError.DemoModeDisabled
                or BillingModuleError.ProductNotFound or BillingModuleError.DuplicatePurchase
                or BillingModuleError.IdempotencyKeyReused or BillingModuleError.NoActiveSubscription =>
                Problems.Unexpected(),
        };
}
