using System.Net;
using System.Runtime.ExceptionServices;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using BindSharp;
using Microsoft.Extensions.Options;
using Vibra.Modules.Streaming.Application.Errors;
using Vibra.Modules.Streaming.Application.Storage;

namespace Vibra.Modules.Streaming.Infrastructure.Storage;

/// <summary>Cloudflare R2 a través de su API compatible con S3.</summary>
internal sealed class R2AudioObjectStorage : IAudioObjectStorage, IDisposable
{
    private const string FlacContentType = "audio/flac";
    private const string PreviewContentType = "audio/mp4";

    private readonly ObjectStorageSettings _settings;
    private readonly TimeProvider _timeProvider;
    private readonly Lazy<AmazonS3Client> _client;

    public R2AudioObjectStorage(IOptions<ObjectStorageSettings> settings, TimeProvider timeProvider)
    {
        _settings = settings.Value;
        _timeProvider = timeProvider;
        _client = new Lazy<AmazonS3Client>(CreateClient);
    }

    public Task<Result<UploadUrl, StorageError>> CreateUploadUrlAsync(
        Guid uploadKey, CancellationToken cancellationToken) =>
        TryAsync(
            async () =>
            {
                var expiresAt = _timeProvider.GetUtcNow().Add(_settings.UploadUrlLifetime);
                var url = await _client.Value.GetPreSignedURLAsync(new GetPreSignedUrlRequest
                {
                    BucketName = _settings.Bucket,
                    Key = UploadObject(uploadKey),
                    Verb = HttpVerb.PUT,
                    ContentType = FlacContentType,
                    Expires = expiresAt.UtcDateTime,
                });

                return new UploadUrl(new Uri(url), expiresAt);
            },
            exception => new CreateUploadUrlFailed(exception),
            cancellationToken);

    public Task<Result<long?, StorageError>> FindUploadSizeAsync(
        Guid uploadKey, CancellationToken cancellationToken) =>
        TryAsync(
            async () =>
            {
                try
                {
                    var metadata = await _client.Value.GetObjectMetadataAsync(
                        _settings.Bucket, UploadObject(uploadKey), cancellationToken);

                    return (long?)metadata.ContentLength;
                }
                catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
                {
                    return null;
                }
            },
            exception => new FindUploadFailed(exception),
            cancellationToken);

    public Task<Result<DownloadOutcome, StorageError>> DownloadUploadAsync(
        Guid uploadKey, string destinationPath, long maxBytes, CancellationToken cancellationToken) =>
        TryAsync(
            async () =>
            {
                try
                {
                    using var response = await _client.Value.GetObjectAsync(
                        _settings.Bucket, UploadObject(uploadKey), cancellationToken);

                    // El tamaño se comprueba antes de escribir: la URL de subida puede seguir vigente.
                    if (response.ContentLength > maxBytes)
                        return DownloadOutcome.TooLarge;

                    await response.WriteResponseStreamToFileAsync(destinationPath, false, cancellationToken);

                    return DownloadOutcome.Downloaded;
                }
                catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
                {
                    return DownloadOutcome.Missing;
                }
            },
            exception => new DownloadUploadFailed(exception),
            cancellationToken);

    public Task<Result<Unit, StorageError>> UploadTrackAsync(
        Guid fileKey, string sourcePath, CancellationToken cancellationToken) =>
        PutAsync(
            $"tracks/{fileKey:D}.flac", sourcePath, FlacContentType,
            exception => new UploadTrackFailed(exception),
            cancellationToken);

    public Task<Result<Unit, StorageError>> UploadPreviewAsync(
        Guid fileKey, string sourcePath, CancellationToken cancellationToken) =>
        PutAsync(
            $"previews/{fileKey:D}.m4a", sourcePath, PreviewContentType,
            exception => new UploadPreviewFailed(exception),
            cancellationToken);

    public void Dispose()
    {
        if (_client.IsValueCreated)
            _client.Value.Dispose();
    }

    private static string UploadObject(Guid uploadKey) => $"uploads/{uploadKey:D}.flac";

    private Task<Result<Unit, StorageError>> PutAsync(
        string key,
        string sourcePath,
        string contentType,
        Func<Exception, StorageError> errorFactory,
        CancellationToken cancellationToken) =>
        TryAsync(
            async () =>
            {
                await _client.Value.PutObjectAsync(
                    new PutObjectRequest
                    {
                        BucketName = _settings.Bucket,
                        Key = key,
                        FilePath = sourcePath,
                        ContentType = contentType,
                        // R2 no admite la firma por fragmentos.
                        DisablePayloadSigning = true,
                    },
                    cancellationToken);

                return Unit.Value;
            },
            errorFactory,
            cancellationToken);

    // La cancelación pedida no es un fallo del almacenamiento: se propaga.
    private static Task<Result<T, StorageError>> TryAsync<T>(
        Func<Task<T>> operation,
        Func<Exception, StorageError> errorFactory,
        CancellationToken cancellationToken) =>
        Result.TryAsync(
            operation,
            exception =>
            {
                if (exception is OperationCanceledException && cancellationToken.IsCancellationRequested)
                    ExceptionDispatchInfo.Throw(exception);

                return errorFactory(exception);
            });

    private AmazonS3Client CreateClient() =>
        new(
            new BasicAWSCredentials(_settings.AccessKeyId, _settings.SecretAccessKey),
            new AmazonS3Config
            {
                ServiceURL = _settings.ServiceUrl,
                ForcePathStyle = true,
                AuthenticationRegion = "auto",
                RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
            });
}
