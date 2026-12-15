using BindSharp;
using BindSharp.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Vibra.Modules.Catalog.Application.Services;
using Vibra.Modules.Streaming.Application.Errors;
using Vibra.Modules.Streaming.Application.Media;
using Vibra.Modules.Streaming.Application.Repositories;
using Vibra.Modules.Streaming.Application.Storage;
using Vibra.Modules.Streaming.Domain;
using static Vibra.Modules.Streaming.Application.Errors.ErrorTranslation;

namespace Vibra.Modules.Streaming.Application.Services;

internal sealed class IngestProcessor : IIngestProcessor
{
    private const string ExhaustedMessage = "No se pudo procesar el archivo. Crea un trabajo nuevo.";
    private const string MissingMessage = "El archivo subido ya no está en el almacenamiento.";
    private const string TooLargeMessage = "El archivo supera el tamaño máximo permitido.";

    private readonly IIngestJobRepository _jobs;
    private readonly IAudioFileRepository _audioFiles;
    private readonly IAudioObjectStorage _storage;
    private readonly IFlacInspector _inspector;
    private readonly IPreviewEncoder _encoder;
    private readonly ITrackPublisher _publisher;
    private readonly TimeProvider _timeProvider;
    private readonly IngestSettings _settings;
    private readonly ILogger<IngestProcessor> _logger;

    public IngestProcessor(
        IIngestJobRepository jobs,
        IAudioFileRepository audioFiles,
        IAudioObjectStorage storage,
        IFlacInspector inspector,
        IPreviewEncoder encoder,
        ITrackPublisher publisher,
        TimeProvider timeProvider,
        IOptions<IngestSettings> settings,
        ILogger<IngestProcessor> logger)
    {
        _jobs = jobs;
        _audioFiles = audioFiles;
        _storage = storage;
        _inspector = inspector;
        _encoder = encoder;
        _publisher = publisher;
        _timeProvider = timeProvider;
        _settings = settings.Value;
        _logger = logger;
    }

    public Task<Result<bool, StreamingModuleError>> ProcessNextAsync(CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();

        return _jobs.ClaimNextAsync(now, now - _settings.Lease, now - _settings.RetryDelay, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(job => job is null
                ? Task.FromResult<Result<bool, StreamingModuleError>>(false)
                : ProcessAsync(job, cancellationToken).MapAsync(_ => true));
    }

    private async Task<Result<Unit, StreamingModuleError>> ProcessAsync(
        IngestJob job, CancellationToken cancellationToken)
    {
        // Un trabajo abandonado una y otra vez (el proceso muere con él) no se reintenta para siempre.
        if (job.AttemptCount > _settings.MaxAttempts)
            return await FailAsync(job, ExhaustedMessage, cancellationToken);

        return await IngestAsync(job, cancellationToken)
            .MatchAsync(
                _ => Task.FromResult<Result<Unit, StreamingModuleError>>(Unit.Value),
                failure => failure switch
                {
                    Rejected rejected => FailAsync(job, rejected.Reason, cancellationToken),
                    Interrupted interrupted => GiveBackAsync(job, interrupted.Error, cancellationToken),
                });
    }

    private async Task<Result<Unit, IngestFailure>> IngestAsync(IngestJob job, CancellationToken cancellationToken)
    {
        using var file = new TemporaryFile("flac");
        using var preview = new TemporaryFile("m4a");

        return await _storage
            .DownloadUploadAsync(job.UploadKey, file.Path, _settings.MaxUploadBytes, cancellationToken)
            .MapErrorAsync(error => Interrupt(ToModuleError(error)))
            .BindAsync(outcome => outcome switch
            {
                DownloadOutcome.Downloaded => Result<Unit, IngestFailure>.Success(Unit.Value),
                DownloadOutcome.Missing => new Rejected(MissingMessage),
                _ => new Rejected(TooLargeMessage),
            })
            .BindAsync(_ => InspectAsync(file.Path, cancellationToken))
            .BindAsync(info => EncodeAsync(file.Path, preview.Path, info, cancellationToken)
                .BindAsync(clip => PublishAsync(job, file.Path, info, preview.Path, clip, cancellationToken)));
    }

    private Task<Result<FlacInfo, IngestFailure>> InspectAsync(string path, CancellationToken cancellationToken) =>
        _inspector.InspectAsync(path, cancellationToken)
            .MapErrorAsync(error => error switch
            {
                InvalidFlac invalid => (IngestFailure)new Rejected(invalid.Reason),
                InspectionFailed failed => Interrupt(new StreamingModuleError.DataAccess(failed.Exception)),
            });

    private Task<Result<PreviewInfo, IngestFailure>> EncodeAsync(
        string sourcePath, string destinationPath, FlacInfo info, CancellationToken cancellationToken) =>
        _encoder.EncodeAsync(sourcePath, destinationPath, info.DurationMs, cancellationToken)
            .MapErrorAsync(failed => Interrupt(new StreamingModuleError.DataAccess(failed.Exception)));

    // Cada paso se puede repetir si el intento se corta a medias. Los dos archivos se registran a la vez,
    // la pista se publica cuando ya están registrados y el trabajo termina al final.
    private Task<Result<Unit, IngestFailure>> PublishAsync(
        IngestJob job,
        string path,
        FlacInfo info,
        string previewPath,
        PreviewInfo clip,
        CancellationToken cancellationToken)
    {
        // Claves nuevas en cada intento: un objeto nunca se sobrescribe.
        var full = new NewAudioFile(
            job.TrackId, Guid.NewGuid(), new FileInfo(path).Length, info.DurationMs, info.SampleRateHz,
            info.BitDepth, info.Channels);
        var preview = new NewAudioFile(
            job.TrackId, Guid.NewGuid(), new FileInfo(previewPath).Length, clip.DurationMs, clip.SampleRateHz,
            null, clip.Channels);

        return _storage.UploadTrackAsync(full.FileKey, path, cancellationToken)
            .BindAsync(_ => _storage.UploadPreviewAsync(preview.FileKey, previewPath, cancellationToken))
            .MapErrorAsync(ToModuleError)
            .BindAsync(_ => _audioFiles.SaveIngestedAsync(full, preview, cancellationToken)
                .MapErrorAsync(ToModuleError))
            .BindAsync(_ => _publisher.PublishAsync(job.TrackId, info.DurationMs, cancellationToken)
                .MapErrorAsync(ToModuleError))
            .BindAsync(_ => _jobs.SucceedAsync(job, cancellationToken).MapErrorAsync(ToModuleError))
            .MapErrorAsync(Interrupt);
    }

    private Task<Result<Unit, StreamingModuleError>> FailAsync(
        IngestJob job, string reason, CancellationToken cancellationToken)
    {
        _logger.LogWarning("El trabajo de ingesta {Job} falló: {Reason}", job.IngestJobCode, reason);

        return _jobs.FailAsync(job, reason, cancellationToken).MapErrorAsync(ToModuleError);
    }

    // Vuelve a la cola, o falla si era el último intento. Se devuelve el error original para registrarlo.
    private Task<Result<Unit, StreamingModuleError>> GiveBackAsync(
        IngestJob job, StreamingModuleError error, CancellationToken cancellationToken) =>
        (job.AttemptCount >= _settings.MaxAttempts
            ? FailAsync(job, ExhaustedMessage, cancellationToken)
            : _jobs.RequeueAsync(job, cancellationToken).MapErrorAsync(ToModuleError))
        .BindAsync(_ => Result<Unit, StreamingModuleError>.Failure(error));

    private static IngestFailure Interrupt(StreamingModuleError error) => new Interrupted(error);

    private sealed class TemporaryFile : IDisposable
    {
        public TemporaryFile(string extension)
        {
            Path = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), $"vibra-ingest-{Guid.NewGuid():N}.{extension}");
        }

        public string Path { get; }

        public void Dispose() => File.Delete(Path);
    }
}
