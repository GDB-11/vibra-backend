using BindSharp;
using Npgsql;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Modules.Billing.Application.Repositories;
using Vibra.Modules.Billing.Domain;
using Vibra.Modules.Billing.Infrastructure.Sql;
using Vibra.Shared.Infrastructure;

namespace Vibra.Modules.Billing.Infrastructure.Repositories;

internal sealed class PlanRepository : BaseDatabaseService, IPlanRepository
{
    public PlanRepository(NpgsqlDataSource dataSource)
        : base(dataSource)
    {
    }

    public Task<Result<IReadOnlyList<Plan>, RepositoryError>> ListAsync(CancellationToken cancellationToken) =>
        TryDbAsync(
            async () =>
            {
                var rows = await QueryAsync<PlanRow>(
                    PlanRepositorySql.List, parameters: null, cancellationToken);

                return (IReadOnlyList<Plan>)[.. rows.Select(row => row.ToPlan())];
            },
            exception => (RepositoryError)new ListPlansFailed(exception),
            cancellationToken);
}
