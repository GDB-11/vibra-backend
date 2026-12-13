using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Vibra.Modules.History.Api.ErrorMappers;
using Vibra.Modules.History.Application.Contracts;
using Vibra.Modules.History.Application.Services;
using Vibra.Shared.Api;
using Vibra.Shared.Domain;

namespace Vibra.Modules.History.Api.Controllers;

/// <summary>Historial de reproducciones del usuario autenticado.</summary>
[Route("v1/me/history")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class HistoryController : FunctionalController
{
    private readonly IHistoryService _history;
    private readonly IHistoryErrorMapper _errorMapper;

    public HistoryController(
        IHistoryService history,
        IHistoryErrorMapper errorMapper,
        ILogger<FunctionalController> logger)
        : base(logger)
    {
        _history = history;
        _errorMapper = errorMapper;
    }

    /// <summary>Lista las reproducciones, de la más reciente a la más antigua.</summary>
    [HttpGet(Name = "listPlayHistory")]
    [PagedQuery(CursorKind.PlayEvent)]
    [ProducesResponseType<Page<PlayEventResponse>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> List(
        [FromQuery] int? limit, [FromQuery] string? cursor, CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _history.ListAsync(
                userCode, PageRequest.Create(limit, cursor, CursorKind.PlayEvent), cancellationToken),
            _errorMapper,
            nameof(List));

    /// <summary>Registra una reproducción.</summary>
    [HttpPost(Name = "recordPlay")]
    [NoQuery]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> Record([FromBody] RecordPlayRequest request, CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _history.RecordAsync(userCode, request, cancellationToken),
            _errorMapper,
            nameof(Record),
            _ => NoContent());
}
