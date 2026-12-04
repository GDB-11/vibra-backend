using BindSharp;
using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Modules.Billing.Application.Repositories;
using Vibra.Modules.Billing.Domain;
using static Vibra.Modules.Billing.Application.Errors.RepositoryErrorTranslation;

namespace Vibra.Modules.Billing.Application.Services;

internal sealed class PlanService : IPlanService
{
    private readonly IPlanRepository _plans;

    public PlanService(IPlanRepository plans)
    {
        _plans = plans;
    }

    public Task<Result<PlanListResponse, BillingModuleError>> ListAsync(CancellationToken cancellationToken) =>
        _plans.ListAsync(cancellationToken)
            .MapErrorAsync(ToModuleError)
            .MapAsync(plans => new PlanListResponse([.. plans.Select(ToResponse)]));

    private static PlanResponse ToResponse(Plan plan) =>
        new(plan.PlanCode, plan.Interval, plan.PriceCents, plan.Currency, plan.StoreProductId);
}
