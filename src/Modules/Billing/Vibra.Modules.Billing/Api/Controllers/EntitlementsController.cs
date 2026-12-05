using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Vibra.Modules.Billing.Api.ErrorMappers;
using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Modules.Billing.Application.Services;
using Vibra.Shared.Api;

namespace Vibra.Modules.Billing.Api.Controllers;

/// <summary>Derechos del usuario autenticado.</summary>
[Route("v1/me/entitlements")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class EntitlementsController : FunctionalController
{
    private readonly IEntitlementService _entitlements;
    private readonly IEntitlementErrorMapper _errorMapper;

    public EntitlementsController(
        IEntitlementService entitlements,
        IEntitlementErrorMapper errorMapper,
        ILogger<FunctionalController> logger)
        : base(logger)
    {
        _entitlements = entitlements;
        _errorMapper = errorMapper;
    }

    /// <summary>Devuelve la suscripción y las pistas y álbumes comprados.</summary>
    [HttpGet(Name = "getEntitlements")]
    [NoQuery]
    [ProducesResponseType<EntitlementsResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> Get(CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _entitlements.GetAsync(userCode, cancellationToken), _errorMapper, nameof(Get));
}
