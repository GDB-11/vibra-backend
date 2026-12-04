using BindSharp;
using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Modules.Billing.Application.Errors;

namespace Vibra.Modules.Billing.Application.Services;

/// <summary>Lectura de planes.</summary>
public interface IPlanService
{
    /// <summary>Lista los planes de suscripción.</summary>
    Task<Result<PlanListResponse, BillingModuleError>> ListAsync(CancellationToken cancellationToken);
}
