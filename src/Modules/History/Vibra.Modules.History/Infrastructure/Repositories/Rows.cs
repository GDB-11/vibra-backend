using Vibra.Modules.History.Domain;

namespace Vibra.Modules.History.Infrastructure.Repositories;

// Npgsql entrega timestamptz como DateTime en UTC.
internal sealed record PlayEventRow(Guid PlayEventCode, long TrackId, DateTime PlayedAt, int PlayedMs)
{
    public PlayEvent ToPlayEvent() => new(PlayEventCode, TrackId, new DateTimeOffset(PlayedAt), PlayedMs);
}
