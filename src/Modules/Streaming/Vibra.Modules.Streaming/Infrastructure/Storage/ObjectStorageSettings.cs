namespace Vibra.Modules.Streaming.Infrastructure.Storage;

/// <summary>
/// Sección <c>ObjectStorage</c>: el acceso S3 a R2. Las claves son secretos: nunca se versionan.
/// </summary>
internal sealed class ObjectStorageSettings
{
    public const string Section = "ObjectStorage";

    /// <summary>Extremo S3 de la cuenta: <c>https://{cuenta}.r2.cloudflarestorage.com</c>.</summary>
    public string ServiceUrl { get; set; } = string.Empty;

    public string Bucket { get; set; } = "vibra-music";

    public string AccessKeyId { get; set; } = string.Empty;

    public string SecretAccessKey { get; set; } = string.Empty;

    /// <summary>Vigencia de la URL de subida.</summary>
    public TimeSpan UploadUrlLifetime { get; set; } = TimeSpan.FromMinutes(15);

    public bool IsComplete() =>
        Uri.TryCreate(ServiceUrl, UriKind.Absolute, out var url)
        && url.Scheme == Uri.UriSchemeHttps
        && !string.IsNullOrWhiteSpace(Bucket)
        && !string.IsNullOrWhiteSpace(AccessKeyId)
        && !string.IsNullOrWhiteSpace(SecretAccessKey)
        && UploadUrlLifetime >= TimeSpan.FromMinutes(1)
        && UploadUrlLifetime <= TimeSpan.FromHours(1);
}
