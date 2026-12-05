namespace Vibra.Modules.Billing.Application.Contracts;

/// <summary>Transacción que envía la app tras comprar con StoreKit.</summary>
/// <param name="ProductId"><c>StoreProductId</c> de un plan, un álbum o una pista.</param>
/// <param name="TransactionId">Identificador de la transacción en la tienda.</param>
/// <param name="ExpiresDate">Fin del periodo, en UTC. Obligatorio en suscripciones y nulo en compras.</param>
public sealed record StoreKitTransactionRequest(string ProductId, string TransactionId, DateTimeOffset? ExpiresDate);
