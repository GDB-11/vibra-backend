namespace Vibra.Modules.Billing.Domain;

/// <summary>Plan de suscripción.</summary>
internal sealed class Plan
{
    public Guid PlanCode { get; set; }

    public PlanInterval Interval { get; set; }

    public int PriceCents { get; set; }

    public string Currency { get; set; } = string.Empty;

    public string StoreProductId { get; set; } = string.Empty;
}
