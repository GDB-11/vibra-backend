using BindSharp;
using Vibra.Modules.Streaming.Application.Errors;

namespace Vibra.Modules.Streaming.Application.Media;

/// <summary>Genera la vista previa AAC de 30 s de un FLAC ya validado.</summary>
internal interface IPreviewEncoder
{
    /// <summary>Escribe la vista previa en <paramref name="destinationPath"/> (un <c>.m4a</c>).</summary>
    /// <param name="sourceDurationMs">Duración del FLAC; decide de dónde se toma el recorte.</param>
    Task<Result<PreviewInfo, PreviewEncodingFailed>> EncodeAsync(
        string sourcePath, string destinationPath, int sourceDurationMs, CancellationToken cancellationToken);
}

/// <summary>Datos de la vista previa generada.</summary>
internal sealed record PreviewInfo(int DurationMs, int SampleRateHz, int Channels);
