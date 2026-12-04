using BindSharp;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Modules.Billing.Domain;

namespace Vibra.Modules.Billing.Application.Repositories;

internal interface IPlanRepository
{
    /// <summary>Todos los planes, del más barato al más caro.</summary>
    Task<Result<IReadOnlyList<Plan>, RepositoryError>> ListAsync(CancellationToken cancellationToken);
}
