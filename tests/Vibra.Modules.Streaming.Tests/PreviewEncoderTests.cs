using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using Vibra.Modules.Streaming.Infrastructure.Media;

namespace Vibra.Modules.Streaming.Tests;

public sealed class PreviewEncoderTests : IClassFixture<FlacSamples>, IDisposable
{
    private readonly FfmpegPreviewEncoder _encoder = new();
    private readonly string _folder = Directory.CreateTempSubdirectory("vibra-previews-").FullName;
    private readonly FlacSamples _samples;

    public PreviewEncoderTests(FlacSamples samples)
    {
        _samples = samples;
    }

    private string Destination => Path.Combine(_folder, "preview.m4a");

    public void Dispose() => Directory.Delete(_folder, true);

    [Theory]
    [InlineData(44100, 16, 2)]
    [InlineData(96000, 24, 1)]
    public async Task Encodes_a_short_track_whole_as_stereo_aac(int sampleRate, int bitDepth, int channels)
    {
        var info = await EncodeAsync(_samples.Flac(sampleRate, bitDepth, channels), 2000);

        Assert.InRange(info.DurationMs, 1900, 2100);
        Assert.Equal(44100, info.SampleRateHz);
        Assert.Equal(2, info.Channels);
        Assert.Equal("aac,audio", await ProbeStreamsAsync());
    }

    [Fact]
    public async Task Leaves_the_embedded_cover_out() =>
        Assert.Equal("aac,audio", await EncodeAndProbeAsync(_samples.FlacWithCover()));

    // Los primeros 30 s están en silencio: solo se oye algo si el recorte empieza en el segundo 30.
    [Theory]
    [InlineData(45, false)]
    [InlineData(60, true)]
    [InlineData(75, true)]
    public async Task Starts_at_second_30_only_when_the_track_lasts_a_minute(int seconds, bool audible)
    {
        var info = await EncodeAsync(_samples.SilentStart(seconds), seconds * 1000);

        Assert.InRange(info.DurationMs, 29_900, 30_100);
        Assert.Equal(audible, await MeanVolumeAsync() > -60);
    }

    [Fact]
    public async Task Fails_when_ffmpeg_cannot_read_the_source()
    {
        var source = _samples.Write("not-audio.flac", "no es audio"u8.ToArray());

        var result = await _encoder.EncodeAsync(source, Destination, 2000, CancellationToken.None);

        Assert.True(result.IsFailure);
    }

    private async Task<Application.Media.PreviewInfo> EncodeAsync(string source, int durationMs)
    {
        var result = await _encoder.EncodeAsync(source, Destination, durationMs, CancellationToken.None);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Exception.Message : null);

        return result.Value;
    }

    private async Task<string> EncodeAndProbeAsync(string source)
    {
        await EncodeAsync(source, 2000);

        return await ProbeStreamsAsync();
    }

    // Una línea por pista del archivo generado.
    private async Task<string> ProbeStreamsAsync() =>
        (await RunAsync("ffprobe", "-v", "error", "-show_entries", "stream=codec_name,codec_type",
            "-of", "csv=p=0", Destination)).Output.Trim();

    private async Task<double> MeanVolumeAsync()
    {
        var (_, errors) = await RunAsync(
            "ffmpeg", "-nostdin", "-i", Destination, "-af", "volumedetect", "-f", "null", "-");

        return double.Parse(
            Regex.Match(errors, @"mean_volume: (-?[\d.]+) dB").Groups[1].Value, CultureInfo.InvariantCulture);
    }

    private static async Task<(string Output, string Errors)> RunAsync(string program, params string[] arguments)
    {
        var start = new ProcessStartInfo(program, arguments)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        Assert.True(process.ExitCode == 0, await errors);

        return (await output, await errors);
    }
}
