using BindSharp;
using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Modules.Billing.Application.Errors;

namespace Vibra.Modules.Billing.Application.Payments;

/// <summary>Pasarela de pagos. Decide si una transacción de la tienda es de fiar.</summary>
internal interface IPaymentGateway
{
    /// <summary>Devuelve la transacción si se puede registrar.</summary>
    Task<Result<StoreKitTransactionRequest, PaymentGatewayError>> VerifyAsync(
        StoreKitTransactionRequest transaction, CancellationToken cancellationToken);
}
