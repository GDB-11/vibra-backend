namespace Vibra.Modules.Billing.Domain;

/// <summary>Elemento comprado: una pista o un álbum, nunca ambos.</summary>
internal sealed record PurchasedItem(long? TrackId, long? AlbumId);
