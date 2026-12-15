using System.Diagnostics;

namespace Vibra.Modules.Streaming.Infrastructure.Media;

/// <summary>Ejecuta <c>ffmpeg</c> o <c>ffprobe</c> (deben estar en el <c>PATH</c>) con un límite de tiempo.</summary>
internal static class FfmpegProcess
{
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(5);

    public static async Task<ProcessOutput> RunAsync(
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
        timeout.CancelAfter(Timeout);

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
}

internal sealed record ProcessOutput(int ExitCode, string Output, string Errors);
