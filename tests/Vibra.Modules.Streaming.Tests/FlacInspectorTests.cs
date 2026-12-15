using Vibra.Modules.Streaming.Application.Errors;
using Vibra.Modules.Streaming.Infrastructure.Media;

namespace Vibra.Modules.Streaming.Tests;

public sealed class FlacInspectorTests : IClassFixture<FlacSamples>
{
    private readonly FlacSamples _samples;
    private readonly FfmpegFlacInspector _inspector = new();

    public FlacInspectorTests(FlacSamples samples)
    {
        _samples = samples;
    }

    [Theory]
    [InlineData(44100, 16, 2)]
    [InlineData(96000, 24, 1)]
    [InlineData(48000, 24, 2)]
    public async Task Reads_the_audio_data_of_a_valid_flac(int sampleRate, int bitDepth, int channels)
    {
        var result = await _inspector.InspectAsync(
            _samples.Flac(sampleRate, bitDepth, channels), CancellationToken.None);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.ToString() : null);
        Assert.Equal(2000, result.Value.DurationMs);
        Assert.Equal(sampleRate, result.Value.SampleRateHz);
        Assert.Equal(bitDepth, result.Value.BitDepth);
        Assert.Equal(channels, result.Value.Channels);
    }

    [Fact]
    public async Task Accepts_a_flac_with_embedded_cover_art()
    {
        var result = await _inspector.InspectAsync(_samples.FlacWithCover(), CancellationToken.None);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.ToString() : null);
        Assert.Equal(2, result.Value.Channels);
    }

    public static TheoryData<string> InvalidFiles =>
        ["text", "empty", "header-only", "wav", "mp3", "ogg-flac", "truncated", "corrupted", "slightly-corrupted"];

    [Theory]
    [MemberData(nameof(InvalidFiles))]
    public async Task Rejects_what_is_not_a_complete_flac(string kind)
    {
        var path = kind switch
        {
            "text" => _samples.Write("text.flac", "esto no es audio"u8.ToArray()),
            "empty" => _samples.Write("empty.flac", []),
            "header-only" => _samples.Write("header.flac", "fLaC"u8.ToArray()),
            "wav" => _samples.Other("audio.wav", "-c:a", "pcm_s16le"),
            "mp3" => _samples.Other("audio.mp3", "-c:a", "libmp3lame"),
            "ogg-flac" => _samples.Other("audio.ogg", "-c:a", "flac", "-f", "ogg"),
            "truncated" => _samples.Truncated(),
            // Tan poco que las tramas se siguen leyendo: solo lo delata el CRC.
            "slightly-corrupted" => _samples.Corrupted(16),
            _ => _samples.Corrupted(),
        };

        var result = await _inspector.InspectAsync(path, CancellationToken.None);

        Assert.True(result.IsFailure, "El archivo se aceptó.");
        Assert.IsType<InvalidFlac>(result.Error);
    }
}
