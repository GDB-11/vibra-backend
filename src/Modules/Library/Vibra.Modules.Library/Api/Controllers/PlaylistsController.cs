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

/// <summary>Listas del usuario autenticado.</summary>
[Route("v1/me/playlists")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PlaylistsController : FunctionalController
{
    private readonly IPlaylistService _playlists;
    private readonly IPlaylistErrorMapper _errorMapper;

    public PlaylistsController(
        IPlaylistService playlists,
        IPlaylistErrorMapper errorMapper,
        ILogger<FunctionalController> logger)
        : base(logger)
    {
        _playlists = playlists;
        _errorMapper = errorMapper;
    }

    /// <summary>Lista las listas del usuario, de la más nueva a la más antigua.</summary>
    [HttpGet(Name = "listPlaylists")]
    [PagedQuery(CursorKind.Playlist)]
    [ProducesResponseType<Page<PlaylistResponse>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> List(
        [FromQuery] int? limit, [FromQuery] string? cursor, CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _playlists.ListAsync(
                userCode, PageRequest.Create(limit, cursor, CursorKind.Playlist), cancellationToken),
            _errorMapper,
            nameof(List));

    /// <summary>Crea una lista.</summary>
    [HttpPost(Name = "createPlaylist")]
    [NoQuery]
    [ProducesResponseType<PlaylistResponse>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> Create(
        [FromBody] CreatePlaylistRequest request, CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _playlists.CreateAsync(userCode, request, cancellationToken),
            _errorMapper,
            nameof(Create),
            playlist => CreatedAtRoute("getPlaylist", new { id = playlist.Id }, playlist));

    /// <summary>Devuelve una lista.</summary>
    [HttpGet("{id:guid}", Name = "getPlaylist")]
    [NoQuery]
    [ProducesResponseType<PlaylistResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> Get(Guid id, CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _playlists.GetAsync(userCode, id, cancellationToken),
            _errorMapper,
            nameof(Get));

    /// <summary>Cambia el nombre de una lista.</summary>
    [HttpPut("{id:guid}", Name = "renamePlaylist")]
    [NoQuery]
    [ProducesResponseType<PlaylistResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> Rename(
        Guid id, [FromBody] RenamePlaylistRequest request, CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _playlists.RenameAsync(userCode, id, request, cancellationToken),
            _errorMapper,
            nameof(Rename));

    /// <summary>Borra una lista y sus entradas.</summary>
    [HttpDelete("{id:guid}", Name = "deletePlaylist")]
    [NoQuery]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _playlists.DeleteAsync(userCode, id, cancellationToken),
            _errorMapper,
            nameof(Delete),
            _ => NoContent());
}
