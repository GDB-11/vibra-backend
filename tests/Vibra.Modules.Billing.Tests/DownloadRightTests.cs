using Microsoft.Extensions.DependencyInjection;
using Vibra.Migrations.Tests;
using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Modules.Billing.Application.Services;
using static Vibra.Modules.Billing.Tests.EntitlementData;

namespace Vibra.Modules.Billing.Tests;

/// <summary>Derecho de descarga: quién lo tiene y hasta cuándo (decisión 009).</summary>
public sealed class DownloadRightTests : IClassFixture<PostgresFixture>
{
    private static readonly TimeSpan Month = TimeSpan.FromDays(30);

    private readonly PostgresFixture _postgres;

    public DownloadRightTests(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    [Fact]
    public async Task Without_subscription_or_purchase_it_is_denied()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);

        Assert.IsType<DownloadRight.Denied>(await RightAsync(api, data, FirstTrack));
    }

    [Fact]
    public async Task Active_subscription_lasts_until_the_period_end()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        var end = api.Clock.GetUtcNow() + Month;
        await data.AddSubscriptionAsync(Month);

        var right = Assert.IsType<DownloadRight.Until>(await RightAsync(api, data, FirstTrack));
        Assert.Equal(end, right.End, TimeSpan.FromMilliseconds(1));

        // En el instante exacto del fin ya no hay derecho.
        api.Clock.Advance(Month);
        Assert.IsType<DownloadRight.Denied>(await RightAsync(api, data, FirstTrack));
    }

    [Fact]
    public async Task Subscription_canceled_at_period_end_keeps_the_right_until_then()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.AddSubscriptionAsync(Month, cancelAtPeriodEnd: true);

        Assert.IsType<DownloadRight.Until>(await RightAsync(api, data, FirstTrack));

        api.Clock.Advance(Month);
        Assert.IsType<DownloadRight.Denied>(await RightAsync(api, data, FirstTrack));
    }

    [Theory]
    [InlineData("PastDue")]
    [InlineData("Canceled")]
    [InlineData("Expired")]
    public async Task Subscription_that_is_not_active_is_denied(string status)
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.AddSubscriptionAsync(Month, status);

        Assert.IsType<DownloadRight.Denied>(await RightAsync(api, data, FirstTrack));
    }

    [Fact]
    public async Task Track_purchase_is_permanent_only_for_that_track()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.PurchaseTrackAsync(FirstTrack);

        api.Clock.Advance(Month * 24);

        Assert.IsType<DownloadRight.Permanent>(await RightAsync(api, data, FirstTrack));
        Assert.IsType<DownloadRight.Denied>(await RightAsync(api, data, SecondTrack));
    }

    [Fact]
    public async Task Album_purchase_is_permanent_for_its_tracks()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.PurchaseAlbumAsync(FirstAlbum);

        Assert.IsType<DownloadRight.Permanent>(await RightAsync(api, data, FirstTrack));
        Assert.IsType<DownloadRight.Permanent>(await RightAsync(api, data, SecondTrack));
        Assert.IsType<DownloadRight.Denied>(await RightAsync(api, data, OtherAlbumTrack));
    }

    [Fact]
    public async Task A_purchase_wins_over_an_active_subscription()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.AddSubscriptionAsync(Month);
        await data.PurchaseTrackAsync(FirstTrack);

        Assert.IsType<DownloadRight.Permanent>(await RightAsync(api, data, FirstTrack));
        Assert.IsType<DownloadRight.Until>(await RightAsync(api, data, SecondTrack));
    }

    [Fact]
    public async Task Refunded_purchase_is_denied()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.PurchaseTrackAsync(FirstTrack);

        await data.RefundAllAsync();

        Assert.IsType<DownloadRight.Denied>(await RightAsync(api, data, FirstTrack));
    }

    [Fact]
    public async Task Another_users_rights_do_not_apply()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.AddSubscriptionAsync(Month, userId: data.OtherUserId);
        await data.PurchaseTrackAsync(FirstTrack, data.OtherUserId);

        Assert.IsType<DownloadRight.Denied>(await RightAsync(api, data, FirstTrack));
    }

    [Fact]
    public async Task Unknown_track_is_TrackNotFound()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await using var scope = api.CreateScope();
        var entitlements = scope.ServiceProvider.GetRequiredService<IEntitlementService>();

        var result = await entitlements.GetDownloadRightAsync(data.UserId, long.MaxValue, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.IsType<BillingModuleError.TrackNotFound>(result.Error);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    [InlineData(true, true, true)]
    public async Task It_is_granted_exactly_when_the_track_can_be_played(
        bool subscription, bool trackPurchase, bool albumPurchase)
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        if (subscription)
            await data.AddSubscriptionAsync(Month);
        if (trackPurchase)
            await data.PurchaseTrackAsync(FirstTrack);
        if (albumPurchase)
            await data.PurchaseAlbumAsync(FirstAlbum);

        foreach (var advance in new[] { TimeSpan.Zero, Month })
        {
            api.Clock.Advance(advance);
            var trackId = await data.TrackIdAsync(FirstTrack);
            await using var scope = api.CreateScope();
            var entitlements = scope.ServiceProvider.GetRequiredService<IEntitlementService>();

            var canPlay = await entitlements.CanPlayAsync(data.UserId, trackId, CancellationToken.None);
            var right = await entitlements.GetDownloadRightAsync(data.UserId, trackId, CancellationToken.None);

            Assert.True(canPlay.IsSuccess && right.IsSuccess);
            Assert.Equal(canPlay.Value, right.Value is not DownloadRight.Denied);
        }
    }

    private static async Task<DownloadRight> RightAsync(BillingApi api, EntitlementData data, Guid trackCode)
    {
        var trackId = await data.TrackIdAsync(trackCode);
        await using var scope = api.CreateScope();
        var entitlements = scope.ServiceProvider.GetRequiredService<IEntitlementService>();

        var result = await entitlements.GetDownloadRightAsync(data.UserId, trackId, CancellationToken.None);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.ToString() : null);

        return result.Value;
    }
}
