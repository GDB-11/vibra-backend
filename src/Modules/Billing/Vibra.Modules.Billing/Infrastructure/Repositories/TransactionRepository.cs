using BindSharp;
using Dapper;
using Npgsql;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Modules.Billing.Application.Repositories;
using Vibra.Modules.Billing.Domain;
using Vibra.Modules.Billing.Infrastructure.Sql;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Shared.Infrastructure;

namespace Vibra.Modules.Billing.Infrastructure.Repositories;

internal sealed class TransactionRepository : BaseDatabaseService, ITransactionRepository
{
    private const string PurchaseKind = "Purchase";
    private const string SubscriptionKind = "Subscription";
    private const string IdempotencyKeyConstraint = "ux_payment_idempotency_key";
    private const string PurchasedTrackConstraint = "ux_purchase_user_id_track_id";
    private const string PurchasedAlbumConstraint = "ux_purchase_user_id_album_id";

    public TransactionRepository(NpgsqlDataSource dataSource)
        : base(dataSource)
    {
    }

    public Task<Result<Unit, RepositoryError>> RegisterPurchaseAsync(
        StoreTransaction transaction, CatalogProductType itemType, long itemId, CancellationToken cancellationToken)
    {
        var item = new
        {
            transaction.UserId,
            transaction.TransactionId,
            transaction.AmountCents,
            transaction.Currency,
            transaction.RegisteredAt,
            ItemType = itemType.ToString(),
            TrackId = itemType == CatalogProductType.Track ? itemId : (long?)null,
            AlbumId = itemType == CatalogProductType.Album ? itemId : (long?)null,
        };

        return TryTransactionAsync(
            async (connection, dbTransaction) =>
            {
                CommandDefinition In(string sql, object parameters) =>
                    Command(sql, parameters, cancellationToken, dbTransaction);

                await connection.ExecuteAsync(In(TransactionRepositorySql.LockUser, item));

                var previous = await FindPaymentAsync(connection, dbTransaction, transaction, cancellationToken);

                if (previous is not null)
                {
                    return Replayed(
                        previous.Matches(transaction, PurchaseKind)
                        && await connection.ExecuteScalarAsync<bool>(In(
                            TransactionRepositorySql.PaymentBoughtItem,
                            new { previous.PaymentId, item.TrackId, item.AlbumId })));
                }

                // La app reenvía lo ya registrado al restaurar compras, con otra clave.
                if (await connection.ExecuteScalarAsync<bool>(
                        In(TransactionRepositorySql.TransactionBoughtItem, item)))
                    return Unit.Value;

                var paymentId = await InsertPaymentAsync(
                    connection, dbTransaction, transaction, PurchaseKind, cancellationToken);

                var purchase = new DynamicParameters(item);
                purchase.Add("PaymentId", paymentId);
                await connection.ExecuteAsync(In(TransactionRepositorySql.InsertPurchase, purchase));

                return Result<Unit, RepositoryError>.Success(Unit.Value);
            },
            exception => ToError(exception, new RegisterPurchaseFailed(exception)),
            cancellationToken);
    }

    public Task<Result<Unit, RepositoryError>> RegisterSubscriptionAsync(
        StoreTransaction transaction, Guid planCode, DateTimeOffset expiresAt, CancellationToken cancellationToken)
    {
        var period = new
        {
            transaction.UserId,
            transaction.TransactionId,
            transaction.RegisteredAt,
            PlanCode = planCode,
            ExpiresAt = expiresAt,
        };

        return TryTransactionAsync(
            async (connection, dbTransaction) =>
            {
                CommandDefinition In(string sql) => Command(sql, period, cancellationToken, dbTransaction);

                await connection.ExecuteAsync(In(TransactionRepositorySql.LockUser));

                var previous = await FindPaymentAsync(connection, dbTransaction, transaction, cancellationToken);
                var covered = await connection.ExecuteScalarAsync<bool>(In(TransactionRepositorySql.PeriodCovered));

                // Una fecha posterior a todo lo guardado no es una repetición, sino otra solicitud.
                if (previous is not null)
                    return Replayed(previous.Matches(transaction, SubscriptionKind) && covered);

                if (covered && await connection.ExecuteScalarAsync<bool>(
                        In(TransactionRepositorySql.TransactionSubscribed)))
                    return Unit.Value;

                await InsertPaymentAsync(
                    connection, dbTransaction, transaction, SubscriptionKind, cancellationToken);

                if (await connection.ExecuteAsync(In(TransactionRepositorySql.ExtendSubscription)) == 0)
                    await connection.ExecuteAsync(In(TransactionRepositorySql.InsertSubscription));

                return Result<Unit, RepositoryError>.Success(Unit.Value);
            },
            exception => ToError(exception, new RegisterSubscriptionFailed(exception)),
            cancellationToken);
    }

    private static Task<PaymentRow?> FindPaymentAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction dbTransaction,
        StoreTransaction transaction,
        CancellationToken cancellationToken) =>
        connection.QuerySingleOrDefaultAsync<PaymentRow?>(Command(
            TransactionRepositorySql.FindPaymentByKey,
            new { IdempotencyKey = transaction.IdempotencyKey.ToString("D") },
            cancellationToken,
            dbTransaction));

    private static Task<long> InsertPaymentAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction dbTransaction,
        StoreTransaction transaction,
        string kind,
        CancellationToken cancellationToken) =>
        connection.ExecuteScalarAsync<long>(Command(
            TransactionRepositorySql.InsertPayment,
            new
            {
                transaction.UserId,
                transaction.AmountCents,
                transaction.Currency,
                transaction.TransactionId,
                IdempotencyKey = transaction.IdempotencyKey.ToString("D"),
                Kind = kind,
            },
            cancellationToken,
            dbTransaction));

    private static Result<Unit, RepositoryError> Replayed(bool sameRequest) =>
        sameRequest ? Unit.Value : new IdempotencyKeyReused();

    // El bloqueo es por usuario: dos usuarios con la misma clave solo los separa la restricción única.
    private static RepositoryError ToError(Exception exception, RepositoryError failure)
    {
        if (!IsUniqueViolation(exception, out var constraint))
            return failure;

        return constraint switch
        {
            IdempotencyKeyConstraint => new IdempotencyKeyReused(),
            PurchasedTrackConstraint or PurchasedAlbumConstraint => new PurchaseAlreadyExists(),
            _ => failure,
        };
    }
}
