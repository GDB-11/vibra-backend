using BindSharp;
using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Modules.Billing.Application.Errors;

namespace Vibra.Modules.Billing.Application.Services;

/// <summary>Gestión de la suscripción del usuario.</summary>
public interface ISubscriptionService
{
    /// <summary>
    /// Cancela la suscripción vigente al final de su periodo y devuelve los derechos resultantes.
    /// Repetirlo no cambia nada.
    /// </summary>
    Task<Result<EntitlementsResponse, BillingModuleError>> CancelAsync(
        Guid userCode, CancellationToken cancellationToken);
}
