using BindSharp;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Modules.Billing.Domain;

namespace Vibra.Modules.Billing.Application.Repositories;

internal interface ISubscriptionRepository
{
    /// <summary>
    /// La suscripción vigente en <paramref name="now"/> o, si no la hay, la de periodo más reciente.
    /// <c>null</c> si el usuario nunca se ha suscrito.
    /// </summary>
    Task<Result<Subscription?, RepositoryError>> FindLatestAsync(
        long userId, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>
    /// Marca la suscripción vigente en <paramref name="now"/> para que termine con su periodo.
    /// <c>false</c> si no hay ninguna.
    /// </summary>
    Task<Result<bool, RepositoryError>> CancelAtPeriodEndAsync(
        long userId, DateTimeOffset now, CancellationToken cancellationToken);
}
