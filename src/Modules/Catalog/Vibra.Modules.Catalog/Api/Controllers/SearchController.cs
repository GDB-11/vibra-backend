using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Vibra.Modules.Catalog.Api.ErrorMappers;
using Vibra.Modules.Catalog.Api.Validators;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Catalog.Application.Services;
using Vibra.Shared.Api;

namespace Vibra.Modules.Catalog.Api.Controllers;

/// <summary>Búsqueda en el catálogo.</summary>
[Route("v1/search")]
[Authorize]
[ETag]
public sealed class SearchController : FunctionalController
{
    private readonly ISearchService _search;
    private readonly ISearchErrorMapper _errorMapper;

    public SearchController(
        ISearchService search,
        ISearchErrorMapper errorMapper,
        ILogger<FunctionalController> logger)
        : base(logger)
    {
        _search = search;
        _errorMapper = errorMapper;
    }

    /// <summary>Busca artistas, álbumes y pistas sin distinguir mayúsculas ni tildes.</summary>
    /// <param name="q">Texto buscado, de 2 a 100 caracteres.</param>
    /// <param name="limit">Máximo por tipo, de 1 a 20; 5 por defecto.</param>
    /// <param name="type">Para pedir un solo tipo: artist, album o track.</param>
    /// <param name="cursor">Página siguiente de un tipo; requiere <paramref name="type"/>.</param>
    /// <param name="cancellationToken">Cancelación de la solicitud.</param>
    [HttpGet(Name = "search")]
    [SearchQuery]
    [ProducesResponseType<SearchResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> Search(
        [FromQuery, Required] string? q,
        [FromQuery] int? limit,
        [FromQuery] string? type,
        [FromQuery] string? cursor,
        CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _search.SearchAsync(
                userCode, SearchRequest.Create(q, type, limit, cursor), cancellationToken),
            _errorMapper, nameof(Search));
}
