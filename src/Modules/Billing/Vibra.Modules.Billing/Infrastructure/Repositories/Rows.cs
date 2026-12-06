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

// Npgsql entrega timestamptz como DateTime en UTC.
internal sealed record PurchaseRow(
    Guid PurchaseCode, string ItemType, long? TrackId, long? AlbumId, int PriceCents, string Currency, DateTime PurchasedAt)
{
    public Purchase ToPurchase() =>
        new(
            PurchaseCode,
            Enum.Parse<PurchaseItemType>(ItemType),
            TrackId,
            AlbumId,
            PriceCents,
            Currency,
            new DateTimeOffset(PurchasedAt));
}

internal sealed record PaymentRow(
    long PaymentId, long UserId, string Kind, string? StoreTransactionId, int AmountCents, string Currency)
{
    /// <summary>Indica si es el pago que dejó esa misma solicitud.</summary>
    public bool Matches(StoreTransaction transaction, string kind) =>
        UserId == transaction.UserId
        && Kind == kind
        && StoreTransactionId == transaction.TransactionId
        && AmountCents == transaction.AmountCents
        && Currency == transaction.Currency;
}
