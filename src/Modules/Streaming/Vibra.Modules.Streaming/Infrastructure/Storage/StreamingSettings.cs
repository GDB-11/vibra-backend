using System.ComponentModel.DataAnnotations;

namespace Vibra.Modules.Streaming.Infrastructure.Storage;

/// <summary>Sección <c>Streaming</c> de la configuración. <c>SigningKey</c> es un secreto: nunca se versiona.</summary>
internal sealed class StreamingSettings
{
    public const string Section = "Streaming";

    private static readonly TimeSpan MinLifetime = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan MaxLifetime = TimeSpan.FromHours(1);

    /// <summary>URL https de la CDN que valida la firma y lee de <c>vibra-music</c>.</summary>
    [Required]
    public string CdnBaseUrl { get; set; } = string.Empty;

    // HMAC-SHA256 necesita al menos 256 bits. La misma clave la conoce quien valida la firma.
    [Required, MinLength(32)]
    public string SigningKey { get; set; } = string.Empty;

    // Debe superar la duración de la pista: tras expirar, la reproducción continua deja de recibir datos.
    public TimeSpan UrlLifetime { get; set; } = TimeSpan.FromMinutes(15);

    public bool HasValidCdnBaseUrl() =>
        Uri.TryCreate(CdnBaseUrl, UriKind.Absolute, out var url)
        && url.Scheme == Uri.UriSchemeHttps
        && url.Query.Length == 0
        && url.Fragment.Length == 0;

    public bool HasValidLifetime() => UrlLifetime >= MinLifetime && UrlLifetime <= MaxLifetime;
}
