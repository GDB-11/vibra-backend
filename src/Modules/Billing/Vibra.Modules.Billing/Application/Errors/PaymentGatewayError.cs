namespace Vibra.Modules.Billing.Application.Errors;

/// <summary>Motivos por los que la pasarela rechaza una transacción.</summary>
internal closed record PaymentGatewayError
{
    private PaymentGatewayError()
    {
    }

    /// <summary>Sin el modo demo no hay forma de verificar la transacción.</summary>
    public sealed record DemoModeDisabled() : PaymentGatewayError;
}
