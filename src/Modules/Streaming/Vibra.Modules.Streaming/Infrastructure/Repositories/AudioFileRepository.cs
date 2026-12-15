using BindSharp;
using Npgsql;
using Vibra.Modules.Streaming.Application.Errors;
using Vibra.Modules.Streaming.Application.Repositories;
using Vibra.Modules.Streaming.Infrastructure.Sql;
using Vibra.Shared.Infrastructure;

namespace Vibra.Modules.Streaming.Infrastructure.Repositories;

internal sealed class AudioFileRepository : BaseDatabaseService, IAudioFileRepository
{
    public AudioFileRepository(NpgsqlDataSource dataSource)
        : base(dataSource)
    {
    }

    public Task<Result<Guid?, RepositoryError>> FindFullFileKeyAsync(
        long trackId, CancellationToken cancellationToken) =>
        TryDbAsync(
            async () => await QuerySingleOrDefaultAsync<Guid?>(
                AudioFileRepositorySql.FindFullFileKey, new { TrackId = trackId }, cancellationToken),
            exception => (RepositoryError)new FindFullAudioFileFailed(exception),
            cancellationToken);

    public Task<Result<Guid?, RepositoryError>> FindPreviewFileKeyAsync(
        long trackId, CancellationToken cancellationToken) =>
        TryDbAsync(
            async () => await QuerySingleOrDefaultAsync<Guid?>(
                AudioFileRepositorySql.FindPreviewFileKey, new { TrackId = trackId }, cancellationToken),
            exception => (RepositoryError)new FindPreviewAudioFileFailed(exception),
            cancellationToken);

    public Task<Result<Unit, RepositoryError>> SaveFullAsync(
        NewAudioFile file, CancellationToken cancellationToken) =>
        TryDbAsync(
            async () =>
            {
                await ExecuteAsync(AudioFileRepositorySql.SaveFull, file, cancellationToken);

                return Unit.Value;
            },
            exception => (RepositoryError)new SaveFullAudioFileFailed(exception),
            cancellationToken);
}
