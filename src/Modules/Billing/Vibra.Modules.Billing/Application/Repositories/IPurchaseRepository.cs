using BindSharp;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Modules.Billing.Domain;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Billing.Application.Repositories;

internal interface IPurchaseRepository
{
    /// <summary>Todo lo que ha comprado el usuario.</summary>
    Task<Result<IReadOnlyList<PurchasedItem>, RepositoryError>> ListItemsAsync(
        long userId, CancellationToken cancellationToken);

    /// <summary>
    /// Una página de las compras del usuario, de la más reciente a la más antigua. Pide <c>Limit + 1</c> filas;
    /// falla con <see cref="UnknownPurchaseCursor"/> si el cursor no es una compra suya.
    /// </summary>
    Task<Result<IReadOnlyList<Purchase>, RepositoryError>> ListAsync(
        long userId, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Indica si el usuario compró la pista o su álbum.</summary>
    Task<Result<bool, RepositoryError>> CoversTrackAsync(
        long userId, long trackId, long albumId, CancellationToken cancellationToken);
}
