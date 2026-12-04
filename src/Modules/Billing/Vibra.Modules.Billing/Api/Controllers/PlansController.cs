using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Vibra.Modules.Billing.Api.ErrorMappers;
using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Modules.Billing.Application.Services;
using Vibra.Shared.Api;

namespace Vibra.Modules.Billing.Api.Controllers;

/// <summary>Planes de suscripción.</summary>
[Route("v1/plans")]
[Authorize]
public sealed class PlansController : FunctionalController
{
    private readonly IPlanService _plans;
    private readonly IPlanErrorMapper _errorMapper;

    public PlansController(
        IPlanService plans,
        IPlanErrorMapper errorMapper,
        ILogger<FunctionalController> logger)
        : base(logger)
    {
        _plans = plans;
        _errorMapper = errorMapper;
    }

    /// <summary>Lista los planes de suscripción, del más barato al más caro.</summary>
    [HttpGet(Name = "listPlans")]
    [NoQuery]
    [ProducesResponseType<PlanListResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> List(CancellationToken cancellationToken) =>
        ExecuteAsync(() => _plans.ListAsync(cancellationToken), _errorMapper, nameof(List));
}
