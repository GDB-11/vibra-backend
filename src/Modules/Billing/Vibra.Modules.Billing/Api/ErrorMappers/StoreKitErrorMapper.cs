using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Shared.Api;

namespace Vibra.Modules.Billing.Api.ErrorMappers;

internal sealed class StoreKitErrorMapper : IStoreKitErrorMapper
{
    public ProblemDetails Map(BillingModuleError error) =>
        error switch
        {
            BillingModuleError.Validation validation => Problems.Validation(validation.Errors),
            // El token es válido pero su cuenta ya no existe: la sesión no sirve.
            BillingModuleError.UserNotFound => Problems.Unauthorized(),
            BillingModuleError.DemoModeDisabled => Problems.Create(
                StatusCodes.Status403Forbidden, "demo-mode-disabled", "Modo demo desactivado", error.Message),
            BillingModuleError.ProductNotFound => Problems.Create(
                StatusCodes.Status404NotFound, "product-not-found", "Producto no encontrado", error.Message),
            BillingModuleError.DuplicatePurchase => Problems.Create(
                StatusCodes.Status409Conflict, "duplicate-purchase", "Compra duplicada", error.Message),
            BillingModuleError.IdempotencyKeyReused => Problems.Create(
                StatusCodes.Status422UnprocessableEntity, "idempotency-key-reused", "Clave ya usada", error.Message),
            BillingModuleError.DataAccess => Problems.Unexpected(),
            // Este controlador no los produce.
            BillingModuleError.TrackNotFound or BillingModuleError.NoActiveSubscription => Problems.Unexpected(),
        };
}
