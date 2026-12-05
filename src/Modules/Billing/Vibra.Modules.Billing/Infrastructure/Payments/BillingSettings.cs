namespace Vibra.Modules.Billing.Infrastructure.Payments;

internal sealed class BillingSettings
{
    public const string Section = "Billing";

    /// <summary>El backend confía en la app (decisión 010). Si falta, está desactivado.</summary>
    public bool DemoMode { get; set; }
}
