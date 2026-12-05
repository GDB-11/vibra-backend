using Vibra.Modules.Billing.Domain;

namespace Vibra.Modules.Billing.Application.Contracts;

/// <summary>Suscripción vigente o, si no la hay, la más reciente.</summary>
public sealed record SubscriptionResponse(
    Guid PlanId,
    PlanInterval Interval,
    SubscriptionStatus Status,
    DateTimeOffset CurrentPeriodEnd,
    bool CancelAtPeriodEnd);

/// <summary>
/// Derechos del usuario. Una pista está desbloqueada si la suscripción está activa, o si su código
/// o el de su álbum aparece entre lo comprado. Las listas no se paginan.
/// <c>Subscription</c> es <c>null</c> solo si el usuario nunca se ha suscrito.
/// </summary>
public sealed record EntitlementsResponse(
    bool HasActiveSubscription,
    SubscriptionResponse? Subscription,
    IReadOnlyList<Guid> PurchasedTrackIds,
    IReadOnlyList<Guid> PurchasedAlbumIds);
