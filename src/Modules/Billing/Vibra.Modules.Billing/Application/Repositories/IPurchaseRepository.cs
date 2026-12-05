using BindSharp;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Modules.Billing.Domain;

namespace Vibra.Modules.Billing.Application.Repositories;

internal interface IPurchaseRepository
{
    /// <summary>Todo lo que ha comprado el usuario.</summary>
    Task<Result<IReadOnlyList<PurchasedItem>, RepositoryError>> ListItemsAsync(
        long userId, CancellationToken cancellationToken);

    /// <summary>Indica si el usuario compró la pista o su álbum.</summary>
    Task<Result<bool, RepositoryError>> CoversTrackAsync(
        long userId, long trackId, long albumId, CancellationToken cancellationToken);
}
