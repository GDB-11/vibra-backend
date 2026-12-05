namespace Vibra.Modules.Billing.Infrastructure.Sql;

internal static class TransactionRepositorySql
{
    // Serializa las transacciones de un usuario hasta que termina la actual.
    public const string LockUser =
        """SELECT pg_advisory_xact_lock(hashtextextended('billing.user:' || @UserId::text, 0))""";

    public const string FindPaymentByKey =
        """
        SELECT "PaymentId", "UserId", "Kind", "StoreTransactionId", "AmountCents", "Currency"
        FROM billing."Payment"
        WHERE "IdempotencyKey" = @IdempotencyKey
        """;

    public const string InsertPayment =
        """
        INSERT INTO billing."Payment"
            ("UserId", "AmountCents", "Currency", "Status", "Kind", "IdempotencyKey", "StoreTransactionId")
        VALUES (@UserId, @AmountCents, @Currency, 'Succeeded', @Kind, @IdempotencyKey, @TransactionId)
        RETURNING "PaymentId"
        """;

    public const string PaymentBoughtItem =
        """
        SELECT EXISTS (SELECT 1 FROM billing."Purchase"
                       WHERE "PaymentId" = @PaymentId
                         AND ("TrackId" = @TrackId OR "AlbumId" = @AlbumId))
        """;

    // El identificador de la tienda solo no basta: está por verificar si Xcode los repite (decisión 018).
    public const string TransactionBoughtItem =
        """
        SELECT EXISTS (SELECT 1 FROM billing."Purchase" pu
                       JOIN billing."Payment" pa ON pa."PaymentId" = pu."PaymentId"
                       WHERE pu."UserId" = @UserId AND pa."StoreTransactionId" = @TransactionId
                         AND (pu."TrackId" = @TrackId OR pu."AlbumId" = @AlbumId))
        """;

    public const string InsertPurchase =
        """
        INSERT INTO billing."Purchase"
            ("UserId", "ItemType", "TrackId", "AlbumId", "PriceCents", "Currency", "PaymentId", "PurchasedAt")
        VALUES (@UserId, @ItemType, @TrackId, @AlbumId, @AmountCents, @Currency, @PaymentId, @RegisteredAt)
        """;

    // Indica si alguna suscripción del usuario ya llega hasta ese instante.
    public const string PeriodCovered =
        """
        SELECT EXISTS (SELECT 1 FROM billing."Subscription"
                       WHERE "UserId" = @UserId AND "CurrentPeriodEnd" >= @ExpiresAt)
        """;

    public const string TransactionSubscribed =
        """
        SELECT EXISTS (SELECT 1 FROM billing."Payment"
                       WHERE "UserId" = @UserId AND "Kind" = 'Subscription'
                         AND "StoreTransactionId" = @TransactionId)
        """;

    // Renovación o cambio de plan. Si el periodo anterior sigue vigente, el nuevo empieza donde acaba.
    public const string ExtendSubscription =
        """
        UPDATE billing."Subscription"
        SET "PlanId" = (SELECT "PlanId" FROM billing."Plan" WHERE "PlanCode" = @PlanCode),
            "Status" = 'Active',
            "CurrentPeriodStart" = CASE WHEN "CurrentPeriodEnd" > @RegisteredAt THEN "CurrentPeriodEnd"
                                        ELSE LEAST(@RegisteredAt, @ExpiresAt) END,
            "CurrentPeriodEnd" = @ExpiresAt,
            "CancelAtPeriodEnd" = false
        WHERE "UserId" = @UserId AND "Status" IN ('Active', 'PastDue') AND "CurrentPeriodEnd" < @ExpiresAt
        """;

    // Solo si no hay una fila en curso; si la hay y no se alargó, la transacción era antigua.
    public const string InsertSubscription =
        """
        INSERT INTO billing."Subscription"
            ("UserId", "PlanId", "Status", "CurrentPeriodStart", "CurrentPeriodEnd", "CancelAtPeriodEnd")
        SELECT @UserId, "PlanId", 'Active', LEAST(@RegisteredAt, @ExpiresAt), @ExpiresAt, false
        FROM billing."Plan"
        WHERE "PlanCode" = @PlanCode
          AND NOT EXISTS (SELECT 1 FROM billing."Subscription"
                          WHERE "UserId" = @UserId AND "Status" IN ('Active', 'PastDue'))
        """;
}
