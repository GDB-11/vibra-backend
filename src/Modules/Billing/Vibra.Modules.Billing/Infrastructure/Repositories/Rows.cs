using Vibra.Modules.Billing.Domain;

namespace Vibra.Modules.Billing.Infrastructure.Repositories;

internal sealed record PlanRow(Guid PlanCode, string Interval, int PriceCents, string Currency, string StoreProductId)
{
    public Plan ToPlan() =>
        new()
        {
            PlanCode = PlanCode,
            Interval = Enum.Parse<PlanInterval>(Interval),
            PriceCents = PriceCents,
            Currency = Currency,
            StoreProductId = StoreProductId,
        };
}

// Npgsql entrega timestamptz como DateTime en UTC.
internal sealed record SubscriptionRow(
    Guid PlanCode, string Interval, string Status, DateTime CurrentPeriodEnd, bool CancelAtPeriodEnd)
{
    public Subscription ToSubscription() =>
        new()
        {
            PlanCode = PlanCode,
            Interval = Enum.Parse<PlanInterval>(Interval),
            Status = Enum.Parse<SubscriptionStatus>(Status),
            CurrentPeriodEnd = new DateTimeOffset(CurrentPeriodEnd),
            CancelAtPeriodEnd = CancelAtPeriodEnd,
        };
}

internal sealed record PurchasedItemRow(long? TrackId, long? AlbumId)
{
    public PurchasedItem ToItem() => new(TrackId, AlbumId);
}
