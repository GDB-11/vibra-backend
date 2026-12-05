namespace Vibra.Modules.Billing.Domain;

/// <summary>Transacción de la tienda lista para registrar, con el importe según el backend.</summary>
internal sealed record StoreTransaction(
    long UserId,
    Guid IdempotencyKey,
    string TransactionId,
    int AmountCents,
    string Currency,
    DateTimeOffset RegisteredAt);
