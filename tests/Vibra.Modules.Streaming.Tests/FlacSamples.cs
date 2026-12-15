using System.Diagnostics;

namespace Vibra.Modules.Streaming.Tests;

/// <summary>Genera archivos de prueba con FFmpeg: no se versionan binarios.</summary>
public sealed class FlacSamples : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("vibra-samples-").FullName;

    /// <summary>Ruido de 2 s: comprime poco, así que tiene muchas tramas que dañar.</summary>
    public string Flac(int sampleRate = 44100, int bitDepth = 16, int channels = 2) =>
        Generate(
            $"{sampleRate}-{bitDepth}-{channels}.flac",
            [
                "-f", "lavfi", "-i", $"anoisesrc=duration=2:sample_rate={sampleRate}:amplitude=0.5",
                "-ac", channels.ToString(), "-c:a", "flac",
                "-sample_fmt", bitDepth == 16 ? "s16" : "s32", "-bits_per_raw_sample", bitDepth.ToString(),
            ]);

    /// <summary>Ruido con los primeros 30 s en silencio, para saber de dónde se tomó un recorte.</summary>
    public string SilentStart(int seconds) =>
        Generate(
            $"silent-start-{seconds}.flac",
            [
                "-f", "lavfi", "-i", $"anoisesrc=duration={seconds}:sample_rate=22050:amplitude=0.5",
                "-af", "volume=0:enable='lt(t,30)'", "-ac", "1", "-c:a", "flac",
            ]);

    public string FlacWithCover()
    {
        var cover = Generate("cover.png", ["-f", "lavfi", "-i", "color=c=red:s=64x64", "-frames:v", "1"]);

        return Generate(
            "cover.flac",
            [
                "-i", Flac(), "-i", cover, "-map", "0:a", "-map", "1:v", "-c:a", "copy", "-c:v", "copy",
                "-disposition:v", "attached_pic",
            ]);
    }

    public string Other(string fileName, params string[] codec) =>
        Generate(fileName, ["-f", "lavfi", "-i", "anoisesrc=duration=2:amplitude=0.5", .. codec]);

    public string Write(string fileName, byte[] content)
    {
        var path = Path.Combine(_folder, fileName);
        File.WriteAllBytes(path, content);

        return path;
    }

    /// <summary>Un FLAC cortado: conserva la cabecera, que sigue declarando 2 s.</summary>
    public string Truncated()
    {
        var bytes = File.ReadAllBytes(Flac());

        return Write("truncated.flac", bytes[..(bytes.Length * 6 / 10)]);
    }

    /// <summary>Un FLAC con un tramo central sobrescrito.</summary>
    public string Corrupted(int length = 4096)
    {
        var bytes = File.ReadAllBytes(Flac());
        bytes.AsSpan(bytes.Length / 2, length).Fill(0x5A);

        return Write($"corrupted-{length}.flac", bytes);
    }

    public void Dispose() => Directory.Delete(_folder, true);

    private string Generate(string fileName, IReadOnlyList<string> arguments)
    {
        var path = Path.Combine(_folder, fileName);

        if (File.Exists(path))
            return path;

        var start = new ProcessStartInfo("ffmpeg") { RedirectStandardError = true };

        foreach (var argument in (IEnumerable<string>)["-nostdin", "-v", "error", .. arguments, "-y", path])
            start.ArgumentList.Add(argument);

        using var process = Process.Start(start)!;
        var errors = process.StandardError.ReadToEnd();
        process.WaitForExit();

        Assert.True(process.ExitCode == 0, errors);

        return path;
    }
}
