using BindSharp;
using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Billing.Application.Services;

/// <summary>Compras del usuario.</summary>
public interface IPurchaseService
{
    /// <summary>
    /// Una página de las compras del usuario, de la más reciente a la más antigua. Un cursor que no es
    /// de una compra suya devuelve <see cref="BillingModuleError.Validation"/>.
    /// </summary>
    Task<Result<Page<PurchaseResponse>, BillingModuleError>> ListAsync(
        Guid userCode, PageRequest page, CancellationToken cancellationToken);
}
