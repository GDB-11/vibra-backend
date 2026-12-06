namespace Vibra.Modules.Billing.Domain;

/// <summary>Compra de una pista o de un álbum, nunca de ambos.</summary>
internal sealed record Purchase(
    Guid PurchaseCode,
    PurchaseItemType ItemType,
    long? TrackId,
    long? AlbumId,
    int PriceCents,
    string Currency,
    DateTimeOffset PurchasedAt);
