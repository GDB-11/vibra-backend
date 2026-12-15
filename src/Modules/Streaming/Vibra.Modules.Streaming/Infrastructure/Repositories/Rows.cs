using Vibra.Modules.Streaming.Domain;

namespace Vibra.Modules.Streaming.Infrastructure.Repositories;

internal sealed record IngestJobRow(
    long IngestJobId,
    Guid IngestJobCode,
    long TrackId,
    Guid UploadKey,
    string Status,
    string? ErrorMessage,
    int AttemptCount)
{
    public IngestJob ToDomain() =>
        new(IngestJobId, IngestJobCode, TrackId, UploadKey, Enum.Parse<IngestJobStatus>(Status), ErrorMessage,
            AttemptCount);
}
