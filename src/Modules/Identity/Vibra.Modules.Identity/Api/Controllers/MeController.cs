using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Vibra.Modules.Identity.Api.ErrorMappers;
using Vibra.Modules.Identity.Application.Contracts;
using Vibra.Modules.Identity.Application.Services;
using Vibra.Shared.Api;

namespace Vibra.Modules.Identity.Api.Controllers;

/// <summary>Cuenta del usuario autenticado.</summary>
[Route("v1/me")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MeController : FunctionalController
{
    private readonly IUserProfileService _profiles;
    private readonly IMeErrorMapper _errorMapper;

    public MeController(IUserProfileService profiles, IMeErrorMapper errorMapper, ILogger<FunctionalController> logger)
        : base(logger)
    {
        _profiles = profiles;
        _errorMapper = errorMapper;
    }

    /// <summary>Devuelve los datos de la cuenta con la sesión iniciada.</summary>
    [HttpGet(Name = "getCurrentUser")]
    [ProducesResponseType<UserProfileResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public Task<IActionResult> GetCurrentUser(CancellationToken cancellationToken) =>
        ExecuteAuthenticatedAsync(
            userCode => _profiles.GetCurrentAsync(userCode, cancellationToken), _errorMapper, nameof(GetCurrentUser));
}
