using BindSharp;
using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Modules.Billing.Application.Repositories;
using Vibra.Modules.Billing.Domain;
using Vibra.Modules.Catalog.Application.Services;
using Vibra.Modules.Identity.Application.Services;
using static Vibra.Modules.Billing.Application.Errors.ErrorTranslation;

namespace Vibra.Modules.Billing.Application.Services;

internal sealed class EntitlementService : IEntitlementService
{
    private readonly ISubscriptionRepository _subscriptions;
    private readonly IPurchaseRepository _purchases;
    private readonly IUserLookup _users;
    private readonly ITrackLookup _tracks;
    private readonly ICatalogCodeLookup _catalogCodes;
    private readonly TimeProvider _time;

    public EntitlementService(
        ISubscriptionRepository subscriptions,
        IPurchaseRepository purchases,
        IUserLookup users,
        ITrackLookup tracks,
        ICatalogCodeLookup catalogCodes,
        TimeProvider time)
    {
        _subscriptions = subscriptions;
        _purchases = purchases;
        _users = users;
        _tracks = tracks;
        _catalogCodes = catalogCodes;
        _time = time;
    }

    public Task<Result<bool, BillingModuleError>> CanPlayAsync(
        long userId, long trackId, CancellationToken cancellationToken)
    {
        var now = _time.GetUtcNow();

        return _subscriptions.FindLatestAsync(userId, now, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(subscription => subscription?.IsActiveAt(now) == true
                ? Task.FromResult(Result<bool, BillingModuleError>.Success(true))
                : HasPurchasedAsync(userId, trackId, cancellationToken));
    }

    public Task<Result<DownloadRight, BillingModuleError>> GetDownloadRightAsync(
        long userId, long trackId, CancellationToken cancellationToken) =>
        HasPurchasedAsync(userId, trackId, cancellationToken)
            .BindAsync(purchased => purchased
                ? Task.FromResult(Result<DownloadRight, BillingModuleError>.Success(new DownloadRight.Permanent()))
                : FindSubscriptionRightAsync(userId, cancellationToken));

    public Task<Result<EntitlementsResponse, BillingModuleError>> GetAsync(
        Guid userCode, CancellationToken cancellationToken) =>
        _users.FindUserIdAsync(userCode, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(userId => ReadAsync(userId, cancellationToken));

    private Task<Result<bool, BillingModuleError>> HasPurchasedAsync(
        long userId, long trackId, CancellationToken cancellationToken) =>
        _tracks.FindAlbumIdAsync(trackId, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(albumId => _purchases.CoversTrackAsync(userId, trackId, albumId, cancellationToken)
                .MapErrorAsync(ToModuleError));

    private Task<Result<DownloadRight, BillingModuleError>> FindSubscriptionRightAsync(
        long userId, CancellationToken cancellationToken)
    {
        var now = _time.GetUtcNow();

        return _subscriptions.FindLatestAsync(userId, now, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .MapAsync<Subscription?, DownloadRight, BillingModuleError>(subscription =>
                subscription?.IsActiveAt(now) == true
                    ? new DownloadRight.Until(subscription.CurrentPeriodEnd)
                    : new DownloadRight.Denied());
    }

    private Task<Result<EntitlementsResponse, BillingModuleError>> ReadAsync(
        long userId, CancellationToken cancellationToken)
    {
        var now = _time.GetUtcNow();

        return _subscriptions.FindLatestAsync(userId, now, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(subscription => _purchases.ListItemsAsync(userId, cancellationToken)
                .MapErrorAsync(ToModuleError)
                .BindAsync(items => ToResponseAsync(subscription, items, now, cancellationToken)));
    }

    private Task<Result<EntitlementsResponse, BillingModuleError>> ToResponseAsync(
        Subscription? subscription,
        IReadOnlyList<PurchasedItem> items,
        DateTimeOffset now,
        CancellationToken cancellationToken) =>
        _catalogCodes.FindTrackCodesAsync([.. items.Select(item => item.TrackId).OfType<long>()], cancellationToken)
            .BindAsync(trackCodes => _catalogCodes
                .FindAlbumCodesAsync([.. items.Select(item => item.AlbumId).OfType<long>()], cancellationToken)
                .MapAsync(albumCodes => new EntitlementsResponse(
                    subscription?.IsActiveAt(now) == true,
                    subscription is null ? null : ToResponse(subscription, now),
                    trackCodes,
                    albumCodes)))
            .MapErrorAsync(ToModuleError);

    private static SubscriptionResponse ToResponse(Subscription subscription, DateTimeOffset now) =>
        new(
            subscription.PlanCode,
            subscription.Interval,
            subscription.StatusAt(now),
            subscription.CurrentPeriodEnd,
            subscription.CancelAtPeriodEnd);
}
