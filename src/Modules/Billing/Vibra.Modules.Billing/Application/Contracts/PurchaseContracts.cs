using Vibra.Modules.Billing.Domain;

namespace Vibra.Modules.Billing.Application.Contracts;

/// <summary>Compra del usuario.</summary>
/// <param name="PurchaseId">Código público de la compra.</param>
/// <param name="ItemType">Si lo comprado es una pista o un álbum.</param>
/// <param name="ItemId">Código público de la pista o del álbum comprado.</param>
/// <param name="PriceCents">Precio pagado, en centavos.</param>
/// <param name="Currency">Moneda del precio (ISO 4217).</param>
/// <param name="PurchasedAt">Momento de la compra, en UTC.</param>
public sealed record PurchaseResponse(
    Guid PurchaseId,
    PurchaseItemType ItemType,
    Guid ItemId,
    int PriceCents,
    string Currency,
    DateTimeOffset PurchasedAt);
