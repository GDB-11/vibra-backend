using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Vibra.Modules.Streaming.Api.ErrorMappers;
using Vibra.Modules.Streaming.Application.Contracts;
using Vibra.Modules.Streaming.Application.Services;
using Vibra.Shared.Api;

namespace Vibra.Modules.Streaming.Api.Controllers;

/// <summary>Reproducción de pistas.</summary>
[Route("v1/tracks")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StreamController : FunctionalController
{
    private readonly IStreamService _streams;
    private readonly IStreamErrorMapper _errorMapper;

    public StreamController(IStreamService streams, IStreamErrorMapper errorMapper, ILogger<FunctionalController> logger)
        : base(logger)
    {
        _streams = streams;
        _errorMapper = errorMapper;
    }

    /// <summary>
    /// Devuelve una URL firmada de corta duración para reproducir la pista completa. Sin suscripción activa
    /// ni compra de la pista o de su álbum, responde 403 con la URL de la vista previa de 30 s.
    /// </summary>
    [HttpGet("{id:guid}/stream", Name = "getTrackStream")]
    [NoQuery]
    [ProducesResponseType<StreamResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<PlaybackLockedProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> GetStream(Guid id, CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _streams.GetStreamAsync(userCode, id, cancellationToken), _errorMapper, nameof(GetStream));

    /// <summary>
    /// Devuelve una URL firmada de corta duración para descargar la pista completa y hasta cuándo se puede
    /// escuchar la descarga: sin límite (<c>null</c>) si está comprada, o hasta el fin del periodo de la
    /// suscripción. Sin derecho, responde 403: las vistas previas no se descargan.
    /// </summary>
    [HttpGet("{id:guid}/download", Name = "getTrackDownload")]
    [NoQuery]
    [ProducesResponseType<DownloadResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> GetDownload(Guid id, CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _streams.GetDownloadAsync(userCode, id, cancellationToken), _errorMapper, nameof(GetDownload));
}
