using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Library.Api.ErrorMappers;
using Vibra.Modules.Library.Application.Services;
using Vibra.Shared.Api;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Library.Api.Controllers;

/// <summary>Me gusta del usuario autenticado.</summary>
[Route("v1/me/likes")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class LikesController : FunctionalController
{
    private readonly ILikeService _likes;
    private readonly ILikeErrorMapper _errorMapper;

    public LikesController(
        ILikeService likes,
        ILikeErrorMapper errorMapper,
        ILogger<FunctionalController> logger)
        : base(logger)
    {
        _likes = likes;
        _errorMapper = errorMapper;
    }

    /// <summary>Lista las pistas con me gusta, de la más reciente a la más antigua.</summary>
    [HttpGet(Name = "listLikedTracks")]
    [PagedQuery(CursorKind.TrackLike)]
    [ProducesResponseType<Page<TrackResponse>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> List(
        [FromQuery] int? limit, [FromQuery] string? cursor, CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _likes.ListAsync(
                userCode, PageRequest.Create(limit, cursor, CursorKind.TrackLike), cancellationToken),
            _errorMapper,
            nameof(List));

    /// <summary>Marca una pista con me gusta. Repetirlo no cambia nada.</summary>
    [HttpPut("{trackId:guid}", Name = "likeTrack")]
    [NoQuery]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> Like(Guid trackId, CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _likes.LikeAsync(userCode, trackId, cancellationToken),
            _errorMapper,
            nameof(Like),
            _ => NoContent());

    /// <summary>Quita el me gusta. Repetirlo no cambia nada.</summary>
    [HttpDelete("{trackId:guid}", Name = "unlikeTrack")]
    [NoQuery]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> Unlike(Guid trackId, CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _likes.UnlikeAsync(userCode, trackId, cancellationToken),
            _errorMapper,
            nameof(Unlike),
            _ => NoContent());
}
