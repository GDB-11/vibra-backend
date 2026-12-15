using BindSharp;
using Npgsql;
using Vibra.Modules.Streaming.Application.Errors;
using Vibra.Modules.Streaming.Application.Repositories;
using Vibra.Modules.Streaming.Domain;
using Vibra.Modules.Streaming.Infrastructure.Sql;
using Vibra.Shared.Infrastructure;

namespace Vibra.Modules.Streaming.Infrastructure.Repositories;

internal sealed class IngestJobRepository : BaseDatabaseService, IIngestJobRepository
{
    private const string ActiveJobIndex = "ux_ingest_job_track_id_active";

    public IngestJobRepository(NpgsqlDataSource dataSource)
        : base(dataSource)
    {
    }

    public Task<Result<IngestJob, RepositoryError>> CreateAsync(
        long trackId, Guid uploadKey, CancellationToken cancellationToken) =>
        TryDbAsync(
            async () => (await QuerySingleOrDefaultAsync<IngestJobRow>(
                IngestJobRepositorySql.Create, new { TrackId = trackId, UploadKey = uploadKey },
                cancellationToken))!.ToDomain(),
            exception => (RepositoryError)new CreateIngestJobFailed(exception),
            cancellationToken);

    public Task<Result<IngestJob?, RepositoryError>> FindAsync(Guid jobCode, CancellationToken cancellationToken) =>
        TryDbAsync(
            async () => (await QuerySingleOrDefaultAsync<IngestJobRow>(
                IngestJobRepositorySql.Find, new { JobCode = jobCode }, cancellationToken))?.ToDomain(),
            exception => (RepositoryError)new FindIngestJobFailed(exception),
            cancellationToken);

    public Task<Result<bool, RepositoryError>> QueueAsync(long jobId, CancellationToken cancellationToken) =>
        TryDbAsync(
            async () => await ExecuteAsync(
                IngestJobRepositorySql.Queue, new { JobId = jobId }, cancellationToken) == 1,
            exception => IsUniqueViolation(exception, out var constraint) && constraint == ActiveJobIndex
                ? (RepositoryError)new ActiveIngestJobExists(exception)
                : new QueueIngestJobFailed(exception),
            cancellationToken);

    public Task<Result<IngestJob?, RepositoryError>> ClaimNextAsync(
        DateTimeOffset now,
        DateTimeOffset staleBefore,
        DateTimeOffset retryBefore,
        CancellationToken cancellationToken) =>
        TryDbAsync(
            async () => (await QuerySingleOrDefaultAsync<IngestJobRow>(
                IngestJobRepositorySql.ClaimNext,
                new { Now = now, StaleBefore = staleBefore, RetryBefore = retryBefore },
                cancellationToken))?.ToDomain(),
            exception => (RepositoryError)new ClaimIngestJobFailed(exception),
            cancellationToken);

    public Task<Result<Unit, RepositoryError>> SucceedAsync(IngestJob job, CancellationToken cancellationToken) =>
        FinishAsync(
            IngestJobRepositorySql.Succeed,
            new { job.IngestJobId, job.AttemptCount },
            exception => new SucceedIngestJobFailed(exception),
            cancellationToken);

    public Task<Result<Unit, RepositoryError>> RequeueAsync(IngestJob job, CancellationToken cancellationToken) =>
        FinishAsync(
            IngestJobRepositorySql.Requeue,
            new { job.IngestJobId, job.AttemptCount },
            exception => new RequeueIngestJobFailed(exception),
            cancellationToken);

    public Task<Result<Unit, RepositoryError>> FailAsync(
        IngestJob job, string errorMessage, CancellationToken cancellationToken) =>
        FinishAsync(
            IngestJobRepositorySql.Fail,
            new { job.IngestJobId, job.AttemptCount, ErrorMessage = errorMessage },
            exception => new FailIngestJobFailed(exception),
            cancellationToken);

    private Task<Result<Unit, RepositoryError>> FinishAsync(
        string sql,
        object parameters,
        Func<Exception, RepositoryError> errorFactory,
        CancellationToken cancellationToken) =>
        TryDbAsync(
            async () =>
            {
                await ExecuteAsync(sql, parameters, cancellationToken);

                return Unit.Value;
            },
            errorFactory,
            cancellationToken);
}
