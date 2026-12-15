using BindSharp;
using BindSharp.Extensions;
using Microsoft.Extensions.Options;
using Vibra.Modules.Catalog.Application.Services;
using Vibra.Modules.Streaming.Application.Contracts;
using Vibra.Modules.Streaming.Application.Errors;
using Vibra.Modules.Streaming.Application.Media;
using Vibra.Modules.Streaming.Application.Repositories;
using Vibra.Modules.Streaming.Application.Storage;
using Vibra.Modules.Streaming.Domain;
using static Vibra.Modules.Streaming.Application.Errors.ErrorTranslation;

namespace Vibra.Modules.Streaming.Application.Services;

internal sealed class IngestService : IIngestService
{
    private readonly ITrackLookup _tracks;
    private readonly ICatalogCodeLookup _codes;
    private readonly IAudioFileRepository _audioFiles;
    private readonly IIngestJobRepository _jobs;
    private readonly IAudioObjectStorage _storage;
    private readonly IngestSettings _settings;

    public IngestService(
        ITrackLookup tracks,
        ICatalogCodeLookup codes,
        IAudioFileRepository audioFiles,
        IIngestJobRepository jobs,
        IAudioObjectStorage storage,
        IOptions<IngestSettings> settings)
    {
        _tracks = tracks;
        _codes = codes;
        _audioFiles = audioFiles;
        _jobs = jobs;
        _storage = storage;
        _settings = settings.Value;
    }

    public Task<Result<CreateIngestJobResponse, StreamingModuleError>> CreateAsync(
        CreateIngestJobRequest request, CancellationToken cancellationToken)
    {
        // El validador garantiza que llega el código.
        var trackCode = request.TrackId!.Value;
        var uploadKey = Guid.NewGuid();

        return _tracks.FindTrackIdAsync(trackCode, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(trackId => EnsureWithoutAudioAsync(trackId, cancellationToken))
            // Se firma antes de guardar: un fallo al firmar no deja un trabajo sin URL.
            .BindAsync(trackId => _storage.CreateUploadUrlAsync(uploadKey, cancellationToken)
                .MapErrorAsync(ToModuleError)
                .BindAsync(upload => _jobs.CreateAsync(trackId, uploadKey, cancellationToken)
                    .MapErrorAsync(ToModuleError)
                    .MapAsync(job => new CreateIngestJobResponse(
                        job.IngestJobCode, trackCode, job.Status, upload.Url, upload.ExpiresAt))));
    }

    public Task<Result<IngestJobResponse, StreamingModuleError>> CompleteUploadAsync(
        Guid jobCode, CancellationToken cancellationToken) =>
        FindAsync(jobCode, cancellationToken)
            .BindAsync(job => job.Status switch
            {
                IngestJobStatus.AwaitingUpload => QueueAsync(job, cancellationToken),
                IngestJobStatus.Failed => Task.FromResult<Result<IngestJob, StreamingModuleError>>(
                    new StreamingModuleError.IngestJobFailed()),
                // En cola, en proceso o terminado: repetir la confirmación no cambia nada.
                _ => Task.FromResult<Result<IngestJob, StreamingModuleError>>(job),
            })
            .BindAsync(job => ToResponseAsync(job, cancellationToken));

    public Task<Result<IngestJobResponse, StreamingModuleError>> GetAsync(
        Guid jobCode, CancellationToken cancellationToken) =>
        FindAsync(jobCode, cancellationToken)
            .BindAsync(job => ToResponseAsync(job, cancellationToken));

    private Task<Result<IngestJob, StreamingModuleError>> FindAsync(
        Guid jobCode, CancellationToken cancellationToken) =>
        _jobs.FindAsync(jobCode, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(job => job is not null
                ? Result<IngestJob, StreamingModuleError>.Success(job)
                : new StreamingModuleError.IngestJobNotFound());

    private Task<Result<long, StreamingModuleError>> EnsureWithoutAudioAsync(
        long trackId, CancellationToken cancellationToken) =>
        _audioFiles.FindFullFileKeyAsync(trackId, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(fileKey => fileKey is null
                ? Result<long, StreamingModuleError>.Success(trackId)
                : new StreamingModuleError.TrackAlreadyHasAudio());

    private Task<Result<IngestJob, StreamingModuleError>> QueueAsync(
        IngestJob job, CancellationToken cancellationToken) =>
        _storage.FindUploadSizeAsync(job.UploadKey, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(size => size switch
            {
                null => Result<IngestJob, StreamingModuleError>.Failure(new StreamingModuleError.UploadMissing()),
                { } bytes when bytes > _settings.MaxUploadBytes => new StreamingModuleError.UploadTooLarge(),
                _ => job,
            })
            .BindAsync(_ => _jobs.QueueAsync(job.IngestJobId, cancellationToken)
                .MapErrorAsync(ToModuleError))
            .BindAsync(queued => queued
                ? Task.FromResult<Result<IngestJob, StreamingModuleError>>(
                    job with { Status = IngestJobStatus.Queued })
                : ExplainNotQueuedAsync(job.IngestJobCode, cancellationToken));

    // No se puso en cola: otra confirmación se adelantó, o la pista ya tiene audio.
    private Task<Result<IngestJob, StreamingModuleError>> ExplainNotQueuedAsync(
        Guid jobCode, CancellationToken cancellationToken) =>
        FindAsync(jobCode, cancellationToken)
            .BindAsync(job => job.Status == IngestJobStatus.AwaitingUpload
                ? Result<IngestJob, StreamingModuleError>.Failure(new StreamingModuleError.TrackAlreadyHasAudio())
                : job);

    private Task<Result<IngestJobResponse, StreamingModuleError>> ToResponseAsync(
        IngestJob job, CancellationToken cancellationToken) =>
        _codes.MapTrackCodesAsync([job.TrackId], cancellationToken)
            .MapErrorAsync(ToModuleError)
            .MapAsync(codes => new IngestJobResponse(
                job.IngestJobCode, codes[job.TrackId], job.Status, job.ErrorMessage));
}
