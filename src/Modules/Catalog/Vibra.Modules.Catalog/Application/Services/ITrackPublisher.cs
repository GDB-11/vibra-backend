using BindSharp;
using Vibra.Modules.Catalog.Application.Errors;

namespace Vibra.Modules.Catalog.Application.Services;

/// <summary>Hace visible una pista cuando otro módulo ya tiene su audio.</summary>
public interface ITrackPublisher
{
    /// <summary>Marca la pista como <c>Ready</c> con la duración real de su audio. Repetirlo no falla.</summary>
    Task<Result<Unit, CatalogModuleError>> PublishAsync(
        long trackId, int durationMs, CancellationToken cancellationToken);
}
