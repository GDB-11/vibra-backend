using Microsoft.AspNetCore.Mvc;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Shared.Api;

namespace Vibra.Modules.Billing.Api.ErrorMappers;

internal sealed class PlanErrorMapper : IPlanErrorMapper
{
    public ProblemDetails Map(BillingModuleError error) =>
        error switch
        {
            BillingModuleError.DataAccess => Problems.Unexpected(),
            // Este controlador no los produce.
            BillingModuleError.UserNotFound or BillingModuleError.TrackNotFound => Problems.Unexpected(),
        };
}
