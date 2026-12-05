using BindSharp;
using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Modules.Billing.Application.Errors;

namespace Vibra.Modules.Billing.Application.Services;

/// <summary>Derechos de acceso (decisión 009). El backend es el único que decide qué se puede reproducir.</summary>
public interface IEntitlementService
{
    /// <summary>
    /// Indica si el usuario puede reproducir la pista completa: con una suscripción activa, o si
    /// compró la pista o su álbum. Recibe identificadores internos de una pista ya resuelta: con
    /// suscripción activa no vuelve a comprobar que exista.
    /// </summary>
    Task<Result<bool, BillingModuleError>> CanPlayAsync(
        long userId, long trackId, CancellationToken cancellationToken);

    /// <summary>Devuelve la suscripción y lo comprado por la cuenta con ese código público.</summary>
    Task<Result<EntitlementsResponse, BillingModuleError>> GetAsync(
        Guid userCode, CancellationToken cancellationToken);
}
