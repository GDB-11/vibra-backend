using BindSharp;
using BindSharp.Extensions;
using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Modules.Billing.Application.Repositories;
using Vibra.Modules.Identity.Application.Services;
using static Vibra.Modules.Billing.Application.Errors.ErrorTranslation;

namespace Vibra.Modules.Billing.Application.Services;

internal sealed class SubscriptionService : ISubscriptionService
{
    private readonly ISubscriptionRepository _subscriptions;
    private readonly IUserLookup _users;
    private readonly IEntitlementService _entitlements;
    private readonly TimeProvider _time;

    public SubscriptionService(
        ISubscriptionRepository subscriptions,
        IUserLookup users,
        IEntitlementService entitlements,
        TimeProvider time)
    {
        _subscriptions = subscriptions;
        _users = users;
        _entitlements = entitlements;
        _time = time;
    }

    public Task<Result<EntitlementsResponse, BillingModuleError>> CancelAsync(
        Guid userCode, CancellationToken cancellationToken) =>
        _users.FindUserIdAsync(userCode, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(userId => _subscriptions
                .CancelAtPeriodEndAsync(userId, _time.GetUtcNow(), cancellationToken)
                .MapErrorAsync(ToModuleError))
            .EnsureAsync(canceled => canceled, new BillingModuleError.NoActiveSubscription())
            .BindAsync(_ => _entitlements.GetAsync(userCode, cancellationToken));
}
