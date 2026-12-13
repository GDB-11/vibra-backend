namespace Vibra.Modules.History.Domain;

/// <summary>Una reproducción.</summary>
/// <param name="PlayedMs">Cuánto se escuchó, en milisegundos.</param>
internal sealed record PlayEvent(Guid PlayEventCode, long TrackId, DateTimeOffset PlayedAt, int PlayedMs);
