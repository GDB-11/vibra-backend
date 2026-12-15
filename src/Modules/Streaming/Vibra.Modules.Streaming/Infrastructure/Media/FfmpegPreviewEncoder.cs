using System.Globalization;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using BindSharp;
using Vibra.Modules.Streaming.Application.Errors;
using Vibra.Modules.Streaming.Application.Media;

namespace Vibra.Modules.Streaming.Infrastructure.Media;

/// <summary>
/// Recorta 30 s con fundidos y los codifica en AAC estéreo. Usa los mismos ajustes que
/// <c>vibra-cdn-worker/scripts/vistas-previas.py</c>, para que todas las vistas previas suenen igual.
/// </summary>
internal sealed class FfmpegPreviewEncoder : IPreviewEncoder
{
    private const double Length = 30;
    private const double Start = 30;
    private const double FadeIn = 0.5;
    private const double FadeOut = 1.5;

    public Task<Result<PreviewInfo, PreviewEncodingFailed>> EncodeAsync(
        string sourcePath, string destinationPath, int sourceDurationMs, CancellationToken cancellationToken) =>
        Result.TryAsync(
            async () =>
            {
                await CutAsync(sourcePath, destinationPath, sourceDurationMs / 1000d, cancellationToken);

                return await ReadInfoAsync(destinationPath, cancellationToken);
            },
            exception =>
            {
                if (exception is OperationCanceledException && cancellationToken.IsCancellationRequested)
                    ExceptionDispatchInfo.Throw(exception);

                return new PreviewEncodingFailed(exception);
            });

    private static async Task CutAsync(
        string sourcePath, string destinationPath, double seconds, CancellationToken cancellationToken)
    {
        // El segundo 30 evita las introducciones; una pista de menos de 60 s se toma desde el principio.
        var start = seconds >= Start + Length ? Start : 0;
        var length = Math.Min(Length, seconds);
        var fades = string.Create(
            CultureInfo.InvariantCulture,
            $"afade=t=in:d={FadeIn},afade=t=out:st={Math.Max(length - FadeOut, 0):F3}:d={FadeOut}");

        await RunAsync(
            "ffmpeg",
            [
                "-nostdin", "-v", "error", "-y", "-protocol_whitelist", "file", "-f", "flac",
                "-ss", Number(start), "-i", sourcePath, "-t", Number(length),
                "-map", "0:a:0", "-map_metadata", "-1", "-af", fades,
                "-c:a", "aac", "-b:a", "128k", "-ar", "44100", "-ac", "2",
                "-movflags", "+faststart", destinationPath,
            ],
            cancellationToken);
    }

    private static async Task<PreviewInfo> ReadInfoAsync(string path, CancellationToken cancellationToken)
    {
        var json = await RunAsync(
            "ffprobe",
            [
                "-v", "error", "-protocol_whitelist", "file", "-select_streams", "a:0",
                "-show_entries", "stream=sample_rate,channels:format=duration", "-of", "json", path,
            ],
            cancellationToken);

        using var document = JsonDocument.Parse(json);
        var stream = document.RootElement.GetProperty("streams")[0];
        var duration = document.RootElement.GetProperty("format").GetProperty("duration").GetString()!;

        return new PreviewInfo(
            (int)Math.Round(decimal.Parse(duration, CultureInfo.InvariantCulture) * 1000),
            int.Parse(stream.GetProperty("sample_rate").GetString()!, CultureInfo.InvariantCulture),
            stream.GetProperty("channels").GetInt32());
    }

    private static async Task<string> RunAsync(
        string program, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        var result = await FfmpegProcess.RunAsync(program, arguments, cancellationToken);

        return result.ExitCode == 0
            ? result.Output
            : throw new InvalidOperationException(
                $"{program} terminó con el código {result.ExitCode}: {result.Errors.Trim()}");
    }

    private static string Number(double value) => value.ToString("F3", CultureInfo.InvariantCulture);
}
