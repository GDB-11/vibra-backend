namespace Vibra.Modules.Streaming.Domain;

/// <summary>Trabajo de ingesta. Los identificadores internos no salen del backend.</summary>
/// <param name="UploadKey">Clave del objeto subido: <c>uploads/{UploadKey}.flac</c>.</param>
/// <param name="AttemptCount">Veces que el worker lo ha tomado.</param>
internal sealed record IngestJob(
    long IngestJobId,
    Guid IngestJobCode,
    long TrackId,
    Guid UploadKey,
    IngestJobStatus Status,
    string? ErrorMessage,
    int AttemptCount);
