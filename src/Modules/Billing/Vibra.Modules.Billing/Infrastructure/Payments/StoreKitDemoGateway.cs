using BindSharp;
using Microsoft.Extensions.Options;
using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Modules.Billing.Application.Payments;

namespace Vibra.Modules.Billing.Infrastructure.Payments;

/// <summary>
/// Pasarela de demostración: acepta lo que envía la app, solo con <c>Billing:DemoMode=true</c>.
/// Limitación conocida: en producción habría que verificar el JWS de la transacción con la
/// App Store Server API.
/// </summary>
internal sealed class StoreKitDemoGateway : IPaymentGateway
{
    private readonly BillingSettings _settings;

    public StoreKitDemoGateway(IOptions<BillingSettings> settings)
    {
        _settings = settings.Value;
    }

    public Task<Result<StoreKitTransactionRequest, PaymentGatewayError>> VerifyAsync(
        StoreKitTransactionRequest transaction, CancellationToken cancellationToken) =>
        Task.FromResult(_settings.DemoMode
            ? Result<StoreKitTransactionRequest, PaymentGatewayError>.Success(transaction)
            : new PaymentGatewayError.DemoModeDisabled());
}
