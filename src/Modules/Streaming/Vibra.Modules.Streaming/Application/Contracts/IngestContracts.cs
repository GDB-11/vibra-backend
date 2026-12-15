using Vibra.Modules.Streaming.Domain;

namespace Vibra.Modules.Streaming.Application.Contracts;

/// <summary>Alta de un trabajo de ingesta.</summary>
/// <param name="TrackId">Código público de la pista que recibirá el audio.</param>
public sealed record CreateIngestJobRequest(Guid? TrackId);

/// <summary>Trabajo recién creado, con la URL para subir el archivo.</summary>
/// <param name="Id">Código público del trabajo.</param>
/// <param name="TrackId">Código público de la pista.</param>
/// <param name="Status">Estado del trabajo.</param>
/// <param name="UploadUrl">
/// URL firmada para subir el FLAC con <c>PUT</c> y <c>Content-Type: audio/flac</c>. Es un secreto temporal.
/// </param>
/// <param name="UploadExpiresAt">Momento en que la URL deja de servir, en UTC.</param>
public sealed record CreateIngestJobResponse(
    Guid Id, Guid TrackId, IngestJobStatus Status, Uri UploadUrl, DateTimeOffset UploadExpiresAt);

/// <summary>Estado de un trabajo de ingesta.</summary>
/// <param name="Id">Código público del trabajo.</param>
/// <param name="TrackId">Código público de la pista.</param>
/// <param name="Status">Estado del trabajo.</param>
/// <param name="ErrorMessage">Motivo del fallo; <c>null</c> salvo que el estado sea <c>Failed</c>.</param>
public sealed record IngestJobResponse(Guid Id, Guid TrackId, IngestJobStatus Status, string? ErrorMessage);
