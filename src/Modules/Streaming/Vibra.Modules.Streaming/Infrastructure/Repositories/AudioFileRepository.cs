using BindSharp;
using Dapper;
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

    public Task<Result<Unit, RepositoryError>> SaveIngestedAsync(
        NewAudioFile full, NewAudioFile preview, CancellationToken cancellationToken) =>
        TryTransactionAsync<Unit, RepositoryError>(
            async (connection, transaction) =>
            {
                await connection.ExecuteAsync(Command(
                    AudioFileRepositorySql.Save, Parameters(full, "Full"), cancellationToken, transaction));
                await connection.ExecuteAsync(Command(
                    AudioFileRepositorySql.Save, Parameters(preview, "Preview"), cancellationToken, transaction));

                return Unit.Value;
            },
            exception => new SaveAudioFilesFailed(exception),
            cancellationToken);

    private static DynamicParameters Parameters(NewAudioFile file, string kind)
    {
        var parameters = new DynamicParameters(file);
        parameters.Add("Kind", kind);

        return parameters;
    }
}
