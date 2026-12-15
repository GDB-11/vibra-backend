using BindSharp;
using Vibra.Modules.Streaming.Application.Errors;

namespace Vibra.Modules.Streaming.Application.Media;

/// <summary>Valida un archivo local y lee sus datos de audio.</summary>
internal interface IFlacInspector
{
    Task<Result<FlacInfo, InspectionError>> InspectAsync(string path, CancellationToken cancellationToken);
}

/// <summary>Datos de un FLAC válido.</summary>
internal sealed record FlacInfo(int DurationMs, int SampleRateHz, int BitDepth, int Channels);
