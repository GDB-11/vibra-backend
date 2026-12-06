using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Vibra.Modules.Billing.Api.ErrorMappers;
using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Modules.Billing.Application.Services;
using Vibra.Shared.Api;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Billing.Api.Controllers;

/// <summary>Compras del usuario autenticado.</summary>
[Route("v1/me/purchases")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PurchasesController : FunctionalController
{
    private readonly IPurchaseService _purchases;
    private readonly IPurchaseErrorMapper _errorMapper;

    public PurchasesController(
        IPurchaseService purchases,
        IPurchaseErrorMapper errorMapper,
        ILogger<FunctionalController> logger)
        : base(logger)
    {
        _purchases = purchases;
        _errorMapper = errorMapper;
    }

    /// <summary>Lista las compras del usuario, de la más reciente a la más antigua.</summary>
    [HttpGet(Name = "listPurchases")]
    [PagedQuery(CursorKind.Purchase)]
    [ProducesResponseType<Page<PurchaseResponse>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> List(
        [FromQuery] int? limit, [FromQuery] string? cursor, CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _purchases.ListAsync(
                userCode, PageRequest.Create(limit, cursor, CursorKind.Purchase), cancellationToken),
            _errorMapper,
            nameof(List));
}
