using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Shared.Api;

namespace Vibra.Modules.Billing.Api.ErrorMappers;

internal sealed class SubscriptionErrorMapper : ISubscriptionErrorMapper
{
    public ProblemDetails Map(BillingModuleError error) =>
        error switch
        {
            // El token es válido pero su cuenta ya no existe: la sesión no sirve.
            BillingModuleError.UserNotFound => Problems.Unauthorized(),
            BillingModuleError.NoActiveSubscription => Problems.Create(
                StatusCodes.Status404NotFound, "no-active-subscription", "Sin suscripción vigente", error.Message),
            BillingModuleError.DataAccess => Problems.Unexpected(),
            // Este controlador no los produce.
            BillingModuleError.TrackNotFound or BillingModuleError.Validation or BillingModuleError.DemoModeDisabled
                or BillingModuleError.ProductNotFound or BillingModuleError.DuplicatePurchase
                or BillingModuleError.IdempotencyKeyReused => Problems.Unexpected(),
        };
}
