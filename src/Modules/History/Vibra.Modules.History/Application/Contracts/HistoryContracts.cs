using Vibra.Modules.Catalog.Application.Contracts;

namespace Vibra.Modules.History.Application.Contracts;

/// <summary>Reproducción que envía la app.</summary>
/// <param name="TrackId">Pista escuchada.</param>
/// <param name="PlayedMs">Cuánto se escuchó, en milisegundos.</param>
public sealed record RecordPlayRequest(Guid? TrackId, int? PlayedMs);

/// <summary>Reproducción del historial.</summary>
/// <param name="Id">Código público de la reproducción.</param>
/// <param name="Track">La pista.</param>
/// <param name="PlayedAt">Momento en que se registró, en UTC.</param>
/// <param name="PlayedMs">Cuánto se escuchó, en milisegundos.</param>
public sealed record PlayEventResponse(Guid Id, TrackResponse Track, DateTimeOffset PlayedAt, int PlayedMs);
