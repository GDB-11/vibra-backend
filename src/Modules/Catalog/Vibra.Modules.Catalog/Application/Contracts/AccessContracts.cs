namespace Vibra.Modules.Catalog.Application.Contracts;

/// <summary>
/// Derechos de un usuario sobre el catálogo, leídos una sola vez por solicitud. Aplica la misma regla
/// que la reproducción (decisión 009): una suscripción activa, o la compra de la pista o de su álbum.
/// </summary>
/// <param name="HasActiveSubscription">La suscripción está activa en este momento.</param>
/// <param name="PurchasedTrackCodes">Códigos públicos de las pistas compradas.</param>
/// <param name="PurchasedAlbumCodes">Códigos públicos de los álbumes comprados.</param>
public sealed record AccessSnapshot(
    bool HasActiveSubscription,
    IReadOnlySet<Guid> PurchasedTrackCodes,
    IReadOnlySet<Guid> PurchasedAlbumCodes)
{
    /// <summary>
    /// La pista está bloqueada si no hay suscripción activa y el usuario no compró la pista ni su álbum.
    /// </summary>
    public bool IsTrackLocked(Guid trackCode, Guid albumCode) =>
        !HasActiveSubscription
        && !PurchasedTrackCodes.Contains(trackCode)
        && !PurchasedAlbumCodes.Contains(albumCode);

    /// <summary>
    /// El álbum está bloqueado si no hay suscripción activa y el usuario no compró el álbum. Comprar
    /// pistas sueltas no lo desbloquea.
    /// </summary>
    public bool IsAlbumLocked(Guid albumCode) =>
        !HasActiveSubscription && !PurchasedAlbumCodes.Contains(albumCode);
}
