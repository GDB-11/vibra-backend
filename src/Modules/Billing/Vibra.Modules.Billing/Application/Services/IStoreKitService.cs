using BindSharp;
using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Modules.Billing.Application.Errors;

namespace Vibra.Modules.Billing.Application.Services;

/// <summary>Registro de las transacciones de StoreKit.</summary>
public interface IStoreKitService
{
    /// <summary>
    /// Registra la suscripción o la compra con su pago y devuelve los derechos resultantes.
    /// Repetirla no duplica nada.
    /// </summary>
    Task<Result<EntitlementsResponse, BillingModuleError>> RegisterAsync(
        Guid userCode, Guid idempotencyKey, StoreKitTransactionRequest request, CancellationToken cancellationToken);
}
