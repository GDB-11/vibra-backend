namespace Vibra.Modules.Billing.Domain;

/// <summary>Suscripción de un usuario a un plan.</summary>
internal sealed class Subscription
{
    public Guid PlanCode { get; set; }

    public PlanInterval Interval { get; set; }

    /// <summary>Estado guardado. Para saber el estado en un instante, usa <see cref="StatusAt"/>.</summary>
    public SubscriptionStatus Status { get; set; }

    public DateTimeOffset CurrentPeriodEnd { get; set; }

    public bool CancelAtPeriodEnd { get; set; }

    /// <summary>
    /// Estado en el instante indicado (decisión 009). Una suscripción guardada como activa cuyo
    /// periodo ya terminó está cancelada o caducada, aunque nada haya actualizado la fila.
    /// </summary>
    public SubscriptionStatus StatusAt(DateTimeOffset now)
    {
        if (Status != SubscriptionStatus.Active || now < CurrentPeriodEnd)
            return Status;

        return CancelAtPeriodEnd ? SubscriptionStatus.Canceled : SubscriptionStatus.Expired;
    }

    /// <summary>Indica si da acceso al catálogo en ese instante.</summary>
    public bool IsActiveAt(DateTimeOffset now) => StatusAt(now) == SubscriptionStatus.Active;
}
