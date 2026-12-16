namespace Vibra.Modules.Streaming.Application.Contracts;

/// <summary>URL firmada de corta duración para reproducir una pista completa.</summary>
/// <param name="Url">Dirección de la CDN. Es un secreto temporal: no se registra.</param>
/// <param name="ExpiresAt">Instante UTC a partir del cual la URL deja de servir.</param>
public sealed record StreamResponse(Uri Url, DateTimeOffset ExpiresAt);

/// <summary>URL firmada ya construida por el firmador.</summary>
internal sealed record SignedUrl(Uri Url, DateTimeOffset ExpiresAt);

/// <summary>URL firmada de corta duración para descargar una pista completa.</summary>
/// <param name="Url">Dirección de la CDN. Es un secreto temporal: no se registra.</param>
/// <param name="ExpiresAt">Instante UTC a partir del cual la URL deja de servir.</param>
/// <param name="AvailableUntil">
/// Instante UTC a partir del cual la descarga no debe reproducirse sin volver a consultar. Es <c>null</c>
/// si la pista o su álbum están comprados.
/// </param>
public sealed record DownloadResponse(Uri Url, DateTimeOffset ExpiresAt, DateTimeOffset? AvailableUntil);
