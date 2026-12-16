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

/// <summary>Derecho a descargar una pista completa y hasta cuándo dura.</summary>
public closed record DownloadRight
{
    private DownloadRight()
    {
    }

    /// <summary>Sin suscripción activa ni compra de la pista o de su álbum.</summary>
    public sealed record Denied : DownloadRight;

    /// <summary>Compró la pista o su álbum: el derecho no caduca.</summary>
    public sealed record Permanent : DownloadRight;

    /// <summary>El derecho viene solo de la suscripción y termina con su periodo.</summary>
    /// <param name="End">Fin UTC del periodo pagado. En ese instante ya no hay acceso.</param>
    public sealed record Until(DateTimeOffset End) : DownloadRight;
}
