using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Vibra.Modules.Billing.Api.ErrorMappers;
using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Modules.Billing.Application.Services;
using Vibra.Shared.Api;

namespace Vibra.Modules.Billing.Api.Controllers;

/// <summary>Suscripción del usuario autenticado.</summary>
[Route("v1/subscriptions")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SubscriptionsController : FunctionalController
{
    private readonly ISubscriptionService _subscriptions;
    private readonly ISubscriptionErrorMapper _errorMapper;

    public SubscriptionsController(
        ISubscriptionService subscriptions,
        ISubscriptionErrorMapper errorMapper,
        ILogger<FunctionalController> logger)
        : base(logger)
    {
        _subscriptions = subscriptions;
        _errorMapper = errorMapper;
    }

    /// <summary>Cancela la suscripción vigente al final de su periodo. No hay reembolso.</summary>
    [HttpDelete("current", Name = "cancelSubscription")]
    [NoQuery]
    [ProducesResponseType<EntitlementsResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> CancelCurrent(CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _subscriptions.CancelAsync(userCode, cancellationToken), _errorMapper, nameof(CancelCurrent));
}
