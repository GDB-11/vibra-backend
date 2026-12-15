using System.ComponentModel.DataAnnotations;

namespace Vibra.Modules.Streaming.Application.Media;

/// <summary>Sección <c>Ingest</c> de la configuración, común a la API y al worker.</summary>
internal sealed class IngestSettings
{
    public const string Section = "Ingest";

    /// <summary>Tamaño máximo del archivo subido.</summary>
    [Range(1, 2_000_000_000)]
    public long MaxUploadBytes { get; set; } = 200 * 1024 * 1024;

    /// <summary>Intentos antes de dar por fallido un trabajo que no se pudo procesar.</summary>
    [Range(1, 20)]
    public int MaxAttempts { get; set; } = 3;

    /// <summary>Tras este tiempo en proceso, el trabajo se considera abandonado y se vuelve a tomar.</summary>
    public TimeSpan Lease { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>Espera antes de reintentar un trabajo.</summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromMinutes(1);
}
