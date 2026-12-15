using System.Diagnostics;
using System.Globalization;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using BindSharp;
using Vibra.Modules.Streaming.Application.Errors;
using Vibra.Modules.Streaming.Application.Media;

namespace Vibra.Modules.Streaming.Infrastructure.Media;

/// <summary>
/// Valida un FLAC con <c>ffprobe</c> y <c>ffmpeg</c> (deben estar en el <c>PATH</c>). El archivo no es de
/// confianza: se fuerza el demultiplexor FLAC, solo se permite leer archivos y hay un límite de tiempo.
/// </summary>
internal sealed class FfmpegFlacInspector : IFlacInspector
{
    private const string NotFlac = "El archivo no es un FLAC.";
    private const string Damaged = "El FLAC está dañado o incompleto.";

    // Margen entre la duración declarada y la decodificada.
    private const long ToleranceMicroseconds = 100_000;

    private static readonly TimeSpan ProcessTimeout = TimeSpan.FromMinutes(5);
    private static readonly byte[] Magic = "fLaC"u8.ToArray();

    public Task<Result<FlacInfo, InspectionError>> InspectAsync(string path, CancellationToken cancellationToken) =>
        Result.TryAsync(
                () => InspectFileAsync(path, cancellationToken),
                exception =>
                {
                    if (exception is OperationCanceledException && cancellationToken.IsCancellationRequested)
                        ExceptionDispatchInfo.Throw(exception);

                    return (InspectionError)new InspectionFailed(exception);
                })
            .BindAsync(result => result);

    private static async Task<Result<FlacInfo, InspectionError>> InspectFileAsync(
        string path, CancellationToken cancellationToken)
    {
        if (!await StartsWithMagicAsync(path, cancellationToken))
            return Invalid(NotFlac);

        var probe = await RunAsync(
            "ffprobe",
            [
                "-v", "error", "-protocol_whitelist", "file", "-f", "flac",
                "-show_entries",
                "stream=codec_type,codec_name,sample_rate,channels,bits_per_raw_sample:format=duration",
                "-of", "json", path,
            ],
            cancellationToken);

        if (probe.ExitCode != 0 || ReadInfo(probe.Output) is not { } info)
            return Invalid(Damaged);

        // Decodificar entero detecta lo que la cabecera no dice: cortes y tramas corruptas.
        var decode = await RunAsync(
            "ffmpeg",
            [
                "-nostdin", "-v", "error", "-xerror", "-err_detect", "explode",
                "-protocol_whitelist", "file", "-f", "flac", "-i", path,
                "-map", "0:a:0", "-f", "null", "-progress", "pipe:1", "-",
            ],
            cancellationToken);

        var complete = decode.ExitCode == 0
                       && string.IsNullOrWhiteSpace(decode.Errors)
                       && DecodedMicroseconds(decode.Output) is { } decoded
                       && decoded >= info.DurationMs * 1000L - ToleranceMicroseconds;

        return complete ? info : Invalid(Damaged);
    }

    private static Result<FlacInfo, InspectionError> Invalid(string reason) =>
        Result<FlacInfo, InspectionError>.Failure(new InvalidFlac(reason));

    private static async Task<bool> StartsWithMagicAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        var header = new byte[Magic.Length];
        var read = await stream.ReadAtLeastAsync(header, header.Length, false, cancellationToken);

        return read == header.Length && header.AsSpan().SequenceEqual(Magic);
    }

    // Exactamente una pista de audio FLAC (la carátula incrustada es una pista de vídeo) con duración.
    private static FlacInfo? ReadInfo(string json)
    {
        using var document = JsonDocument.Parse(json);

        if (!document.RootElement.TryGetProperty("streams", out var streams)
            || !document.RootElement.TryGetProperty("format", out var format))
            return null;

        var audio = streams.EnumerateArray().Where(stream => Text(stream, "codec_type") == "audio").ToList();

        if (audio is not [var track] || Text(track, "codec_name") != "flac")
            return null;

        var sampleRate = Number(Text(track, "sample_rate"));
        var bitDepth = Number(Text(track, "bits_per_raw_sample"));
        var channels = track.TryGetProperty("channels", out var value) ? value.GetInt32() : 0;

        if (!decimal.TryParse(
                Text(format, "duration"), NumberStyles.Number, CultureInfo.InvariantCulture, out var seconds)
            || seconds <= 0 || seconds * 1000 > int.MaxValue
            || sampleRate <= 0 || bitDepth <= 0 || channels <= 0)
            return null;

        return new FlacInfo((int)Math.Round(seconds * 1000), sampleRate, bitDepth, channels);
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) ? value.GetString() : null;

    private static int Number(string? text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : 0;

    // La última línea "out_time_us=" de -progress es lo que se decodificó.
    private static long? DecodedMicroseconds(string progress)
    {
        const string Key = "out_time_us=";

        var last = progress.Split('\n', StringSplitOptions.TrimEntries)
            .LastOrDefault(line => line.StartsWith(Key, StringComparison.Ordinal));

        return last is not null
               && long.TryParse(last.AsSpan(Key.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var time)
            ? time
            : null;
    }

    private static async Task<ProcessOutput> RunAsync(
        string program, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo(program)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);

        using var process = Process.Start(start)
                            ?? throw new InvalidOperationException($"No se pudo iniciar {program}.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(ProcessTimeout);

        try
        {
            var output = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var errors = process.StandardError.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);

            // Un proceso terminado por una señal (p. ej. sin memoria) no dice nada sobre el archivo.
            if (process.ExitCode is < 0 or > 128 and < 160)
                throw new InvalidOperationException($"{program} terminó con la señal {process.ExitCode - 128}.");

            return new ProcessOutput(process.ExitCode, await output, await errors);
        }
        finally
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
        }
    }

    private sealed record ProcessOutput(int ExitCode, string Output, string Errors);
}
