using BindSharp;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Modules.Billing.Domain;
using Vibra.Modules.Catalog.Application.Contracts;

namespace Vibra.Modules.Billing.Application.Repositories;

/// <summary>
/// Registro de transacciones. Cada método es una transacción de base de datos y repetirlo no
/// duplica nada.
/// </summary>
internal interface ITransactionRepository
{
    /// <summary>Guarda el pago y la compra.</summary>
    Task<Result<Unit, RepositoryError>> RegisterPurchaseAsync(
        StoreTransaction transaction, CatalogProductType itemType, long itemId, CancellationToken cancellationToken);

    /// <summary>
    /// Guarda el pago y crea la suscripción o alarga la vigente. Un periodo que no termina más
    /// tarde que el guardado nunca lo acorta.
    /// </summary>
    Task<Result<Unit, RepositoryError>> RegisterSubscriptionAsync(
        StoreTransaction transaction, Guid planCode, DateTimeOffset expiresAt, CancellationToken cancellationToken);
}
