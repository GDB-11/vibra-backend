using System.ComponentModel.DataAnnotations;

namespace Vibra.Shared.Api;

/// <summary>Sección <c>RateLimiting:Auth</c> de la configuración.</summary>
public sealed class AuthRateLimitSettings
{
    public const string Section = "RateLimiting:Auth";

    /// <summary>Solicitudes permitidas por IP en cada ventana.</summary>
    [Range(1, 100_000)]
    public int PermitLimit { get; set; } = 20;

    /// <summary>Duración de la ventana, en segundos.</summary>
    [Range(1, 3600)]
    public int WindowSeconds { get; set; } = 60;
}
