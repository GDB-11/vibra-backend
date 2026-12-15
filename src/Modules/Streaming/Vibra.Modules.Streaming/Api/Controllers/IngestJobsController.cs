using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Vibra.Modules.Streaming.Api.ErrorMappers;
using Vibra.Modules.Streaming.Application.Contracts;
using Vibra.Modules.Streaming.Application.Services;
using Vibra.Shared.Api;

namespace Vibra.Modules.Streaming.Api.Controllers;

/// <summary>Ingesta de audio. Solo para administradores.</summary>
[Route("v1/ingest-jobs")]
[Authorize(Policy = AdminAuthorization.Policy)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class IngestJobsController : FunctionalController
{
    private readonly IIngestService _ingest;
    private readonly IIngestErrorMapper _errorMapper;

    public IngestJobsController(
        IIngestService ingest, IIngestErrorMapper errorMapper, ILogger<FunctionalController> logger)
        : base(logger)
    {
        _ingest = ingest;
        _errorMapper = errorMapper;
    }

    /// <summary>
    /// Crea un trabajo para una pista sin audio y devuelve una URL firmada de corta duración para subir
    /// el FLAC con <c>PUT</c> y <c>Content-Type: audio/flac</c>.
    /// </summary>
    [HttpPost(Name = "createIngestJob")]
    [NoQuery]
    [ProducesResponseType<CreateIngestJobResponse>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> Create(
        [FromBody] CreateIngestJobRequest request, CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => _ingest.CreateAsync(request, cancellationToken),
            _errorMapper,
            nameof(Create),
            job => CreatedAtRoute("getIngestJob", new { id = job.Id }, job));

    /// <summary>Confirma que el archivo se subió y deja el trabajo en cola para el worker.</summary>
    [HttpPost("{id:guid}/complete", Name = "completeIngestUpload")]
    [NoQuery]
    [ProducesResponseType<IngestJobResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken) =>
        ExecuteAsync(() => _ingest.CompleteUploadAsync(id, cancellationToken), _errorMapper, nameof(Complete));

    /// <summary>Devuelve el estado de un trabajo.</summary>
    [HttpGet("{id:guid}", Name = "getIngestJob")]
    [NoQuery]
    [ProducesResponseType<IngestJobResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> Get(Guid id, CancellationToken cancellationToken) =>
        ExecuteAsync(() => _ingest.GetAsync(id, cancellationToken), _errorMapper, nameof(Get));
}
