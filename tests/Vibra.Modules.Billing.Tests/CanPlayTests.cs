using Microsoft.Extensions.DependencyInjection;
using Vibra.Migrations.Tests;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Modules.Billing.Application.Services;
using static Vibra.Modules.Billing.Tests.EntitlementData;

namespace Vibra.Modules.Billing.Tests;

/// <summary>Reglas y casos límite de la decisión 009.</summary>
public sealed class CanPlayTests : IClassFixture<PostgresFixture>
{
    private static readonly TimeSpan Month = TimeSpan.FromDays(30);

    private readonly PostgresFixture _postgres;

    public CanPlayTests(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    [Fact]
    public async Task Without_subscription_or_purchase_nothing_plays()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);

        Assert.False(await CanPlayAsync(api, data, FirstTrack));
    }

    [Fact]
    public async Task Active_subscription_plays_any_track_until_the_period_ends()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.AddSubscriptionAsync(Month);

        Assert.True(await CanPlayAsync(api, data, FirstTrack));
        Assert.True(await CanPlayAsync(api, data, OtherAlbumTrack));

        api.Clock.Advance(Month - TimeSpan.FromSeconds(1));
        Assert.True(await CanPlayAsync(api, data, FirstTrack));

        // En el instante exacto del fin ya no hay acceso.
        api.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.False(await CanPlayAsync(api, data, FirstTrack));
    }

    [Fact]
    public async Task Subscription_canceled_at_period_end_plays_until_then()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.AddSubscriptionAsync(Month, cancelAtPeriodEnd: true);

        Assert.True(await CanPlayAsync(api, data, FirstTrack));

        api.Clock.Advance(Month);
        Assert.False(await CanPlayAsync(api, data, FirstTrack));
    }

    [Theory]
    [InlineData("PastDue")]
    [InlineData("Canceled")]
    [InlineData("Expired")]
    public async Task Subscription_that_is_not_active_does_not_play(string status)
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.AddSubscriptionAsync(Month, status);

        Assert.False(await CanPlayAsync(api, data, FirstTrack));
    }

    [Fact]
    public async Task Track_purchase_plays_only_that_track()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.PurchaseTrackAsync(FirstTrack);

        Assert.True(await CanPlayAsync(api, data, FirstTrack));
        Assert.False(await CanPlayAsync(api, data, SecondTrack));
        Assert.False(await CanPlayAsync(api, data, OtherAlbumTrack));
    }

    [Fact]
    public async Task Album_purchase_plays_all_its_tracks_including_later_ones()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.PurchaseAlbumAsync(FirstAlbum);

        Assert.True(await CanPlayAsync(api, data, FirstTrack));
        Assert.True(await CanPlayAsync(api, data, SecondTrack));
        Assert.False(await CanPlayAsync(api, data, OtherAlbumTrack));

        var added = new Guid("d0000000-0000-4000-8000-000000000009");
        await data.AddTrackAsync(added, FirstAlbum, 3);

        Assert.True(await CanPlayAsync(api, data, added));
    }

    [Fact]
    public async Task Purchases_survive_an_expired_subscription()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.AddSubscriptionAsync(Month);
        await data.PurchaseTrackAsync(FirstTrack);

        api.Clock.Advance(Month * 2);

        Assert.True(await CanPlayAsync(api, data, FirstTrack));
        Assert.False(await CanPlayAsync(api, data, SecondTrack));
    }

    [Fact]
    public async Task Refunded_purchase_stops_playing()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.PurchaseTrackAsync(FirstTrack);

        await data.RefundAllAsync();

        Assert.False(await CanPlayAsync(api, data, FirstTrack));
    }

    [Fact]
    public async Task Another_users_rights_do_not_apply()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await data.AddSubscriptionAsync(Month, userId: data.OtherUserId);
        await data.PurchaseTrackAsync(FirstTrack, data.OtherUserId);
        await data.PurchaseAlbumAsync(SecondAlbum, data.OtherUserId);

        Assert.False(await CanPlayAsync(api, data, FirstTrack));
        Assert.False(await CanPlayAsync(api, data, OtherAlbumTrack));
    }

    [Fact]
    public async Task Unknown_track_without_subscription_is_TrackNotFound()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await SeedAsync(api);
        await using var scope = api.CreateScope();
        var entitlements = scope.ServiceProvider.GetRequiredService<IEntitlementService>();

        var result = await entitlements.CanPlayAsync(data.UserId, long.MaxValue, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.IsType<BillingModuleError.TrackNotFound>(result.Error);
    }

    private static async Task<bool> CanPlayAsync(BillingApi api, EntitlementData data, Guid trackCode)
    {
        var trackId = await data.TrackIdAsync(trackCode);
        await using var scope = api.CreateScope();
        var entitlements = scope.ServiceProvider.GetRequiredService<IEntitlementService>();

        var result = await entitlements.CanPlayAsync(data.UserId, trackId, CancellationToken.None);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.ToString() : null);

        return result.Value;
    }
}
