using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Vibra.Modules.Library.Api.ErrorMappers;
using Vibra.Modules.Library.Application.Contracts;
using Vibra.Modules.Library.Application.Services;
using Vibra.Shared.Api;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Library.Api.Controllers;

/// <summary>Pistas de una lista del usuario autenticado.</summary>
[Route("v1/me/playlists/{id:guid}/tracks")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PlaylistTracksController : FunctionalController
{
    private readonly IPlaylistTrackService _entries;
    private readonly IPlaylistTrackErrorMapper _errorMapper;

    public PlaylistTracksController(
        IPlaylistTrackService entries,
        IPlaylistTrackErrorMapper errorMapper,
        ILogger<FunctionalController> logger)
        : base(logger)
    {
        _entries = entries;
        _errorMapper = errorMapper;
    }

    /// <summary>Lista las entradas en el orden de la lista.</summary>
    [HttpGet(Name = "listPlaylistTracks")]
    [PagedQuery(CursorKind.PlaylistTrack)]
    [ProducesResponseType<Page<PlaylistEntryResponse>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> List(
        Guid id, [FromQuery] int? limit, [FromQuery] string? cursor, CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _entries.ListAsync(
                userCode, id, PageRequest.Create(limit, cursor, CursorKind.PlaylistTrack), cancellationToken),
            _errorMapper,
            nameof(List));

    /// <summary>Añade una pista al final de la lista. La misma pista puede repetirse.</summary>
    [HttpPost(Name = "addPlaylistTrack")]
    [NoQuery]
    [ProducesResponseType<PlaylistEntryResponse>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> Add(
        Guid id, [FromBody] AddPlaylistTrackRequest request, CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _entries.AddAsync(userCode, id, request, cancellationToken),
            _errorMapper,
            nameof(Add),
            entry => CreatedAtRoute("listPlaylistTracks", new { id }, entry));

    /// <summary>Mueve una entrada a otra posición.</summary>
    [HttpPut("{entryId:guid}", Name = "movePlaylistTrack")]
    [NoQuery]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> Move(
        Guid id,
        Guid entryId,
        [FromBody] MovePlaylistTrackRequest request,
        CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _entries.MoveAsync(userCode, id, entryId, request, cancellationToken),
            _errorMapper,
            nameof(Move),
            _ => NoContent());

    /// <summary>Quita una entrada de la lista.</summary>
    [HttpDelete("{entryId:guid}", Name = "removePlaylistTrack")]
    [NoQuery]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> Remove(Guid id, Guid entryId, CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _entries.RemoveAsync(userCode, id, entryId, cancellationToken),
            _errorMapper,
            nameof(Remove),
            _ => NoContent());
}
