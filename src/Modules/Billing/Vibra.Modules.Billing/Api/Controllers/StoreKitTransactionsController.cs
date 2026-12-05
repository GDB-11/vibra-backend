using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Logging;
using Vibra.Modules.Billing.Api.ErrorMappers;
using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Modules.Billing.Application.Services;
using Vibra.Shared.Api;

namespace Vibra.Modules.Billing.Api.Controllers;

/// <summary>Transacciones de StoreKit.</summary>
[Route("v1/storekit/transactions")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StoreKitTransactionsController : FunctionalController
{
    private readonly IStoreKitService _storeKit;
    private readonly IStoreKitErrorMapper _errorMapper;

    public StoreKitTransactionsController(
        IStoreKitService storeKit,
        IStoreKitErrorMapper errorMapper,
        ILogger<FunctionalController> logger)
        : base(logger)
    {
        _storeKit = storeKit;
        _errorMapper = errorMapper;
    }

    /// <summary>
    /// Registra una suscripción o una compra de StoreKit y devuelve los derechos. Solo en modo demo.
    /// La app debe dar por terminada la transacción con 200 y también con <c>duplicate-purchase</c>.
    /// </summary>
    [HttpPost(Name = "registerStoreKitTransaction")]
    [NoQuery]
    [RequiresIdempotencyKey]
    [ProducesResponseType<EntitlementsResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> Register(
        [FromHeader(Name = RequiresIdempotencyKeyAttribute.HeaderName)][BindRequired] Guid idempotencyKey,
        [FromBody] StoreKitTransactionRequest request,
        CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _storeKit.RegisterAsync(userCode, idempotencyKey, request, cancellationToken),
            _errorMapper,
            nameof(Register));
}
