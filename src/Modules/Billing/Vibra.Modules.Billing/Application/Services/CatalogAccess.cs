using BindSharp;
using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Modules.Catalog.Application.Services;
using static Vibra.Modules.Billing.Application.Errors.ErrorTranslation;

namespace Vibra.Modules.Billing.Application.Services;

/// <summary>
/// Entrega a Catalog los derechos del usuario. Reutiliza <see cref="IEntitlementService.GetAsync"/>,
/// la misma lectura de <c>getEntitlements</c>, para que el candado y el 403 de la reproducción
/// nunca discrepen.
/// </summary>
internal sealed class CatalogAccess : ICatalogAccess
{
    private readonly IEntitlementService _entitlements;

    public CatalogAccess(IEntitlementService entitlements)
    {
        _entitlements = entitlements;
    }

    public Task<Result<AccessSnapshot, CatalogModuleError>> GetAsync(
        Guid userCode, CancellationToken cancellationToken) =>
        _entitlements.GetAsync(userCode, cancellationToken)
            .MapErrorAsync(ToCatalogError)
            .MapAsync(ToSnapshot);

    private static AccessSnapshot ToSnapshot(EntitlementsResponse entitlements) =>
        new(
            entitlements.HasActiveSubscription,
            new HashSet<Guid>(entitlements.PurchasedTrackIds),
            new HashSet<Guid>(entitlements.PurchasedAlbumIds));
}
