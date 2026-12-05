using BindSharp;
using Npgsql;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Modules.Billing.Application.Repositories;
using Vibra.Modules.Billing.Domain;
using Vibra.Modules.Billing.Infrastructure.Sql;
using Vibra.Shared.Infrastructure;

namespace Vibra.Modules.Billing.Infrastructure.Repositories;

internal sealed class SubscriptionRepository : BaseDatabaseService, ISubscriptionRepository
{
    public SubscriptionRepository(NpgsqlDataSource dataSource)
        : base(dataSource)
    {
    }

    public Task<Result<Subscription?, RepositoryError>> FindLatestAsync(
        long userId, DateTimeOffset now, CancellationToken cancellationToken) =>
        TryDbAsync(
                () => QuerySingleOrDefaultAsync<SubscriptionRow>(
                    SubscriptionRepositorySql.FindLatest, new { UserId = userId, Now = now }, cancellationToken),
                exception => (RepositoryError)new FindSubscriptionFailed(exception),
                cancellationToken)
            .MapAsync(row => row?.ToSubscription());

    public Task<Result<bool, RepositoryError>> CancelAtPeriodEndAsync(
        long userId, DateTimeOffset now, CancellationToken cancellationToken) =>
        TryDbAsync(
            async () => await ExecuteAsync(
                SubscriptionRepositorySql.CancelAtPeriodEnd, new { UserId = userId, Now = now }, cancellationToken) > 0,
            exception => (RepositoryError)new CancelSubscriptionFailed(exception),
            cancellationToken);
}
