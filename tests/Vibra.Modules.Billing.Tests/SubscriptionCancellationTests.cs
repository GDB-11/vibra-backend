using System.Net;
using Vibra.Migrations.Tests;
using static Vibra.Modules.Billing.Tests.StoreData;

namespace Vibra.Modules.Billing.Tests;

public sealed class SubscriptionCancellationTests : IClassFixture<PostgresFixture>
{
    private const string CancelRoute = "/v1/subscriptions/current";

    private static readonly TimeSpan Month = TimeSpan.FromDays(30);

    private readonly PostgresFixture _postgres;

    public SubscriptionCancellationTests(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    [Fact]
    public async Task Without_a_session_it_is_401()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        using var client = api.CreateAnonymousClient();

        using var response = await client.DeleteAsync(CancelRoute);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Access_lasts_until_the_period_ends_and_then_it_reads_canceled()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        await StoreData.SeedAsync(api);
        await OkAsync(SendAsync(api, MonthlyPlan, "1", api.Clock.GetUtcNow() + Month));

        var canceled = await OkAsync(api.Client.DeleteAsync(CancelRoute));
        var repeated = await OkAsync(api.Client.DeleteAsync(CancelRoute));

        foreach (var body in new[] { canceled, repeated })
        {
            Assert.True(body.GetProperty("hasActiveSubscription").GetBoolean());
            Assert.True(body.GetProperty("subscription").GetProperty("cancelAtPeriodEnd").GetBoolean());
        }

        api.Clock.Advance(Month);
        await api.SignInAgainAsync();
        var over = await OkAsync(api.Client.GetAsync("/v1/me/entitlements"));

        Assert.False(over.GetProperty("hasActiveSubscription").GetBoolean());
        Assert.Equal("Canceled", over.GetProperty("subscription").GetProperty("status").GetString());
        await FailsAsync(api.Client.DeleteAsync(CancelRoute), HttpStatusCode.NotFound, "no-active-subscription");
    }

    [Fact]
    public async Task A_renewal_clears_the_cancellation_but_a_repeat_does_not()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        await StoreData.SeedAsync(api);
        var end = api.Clock.GetUtcNow() + Month;
        await OkAsync(SendAsync(api, MonthlyPlan, "1", end));
        await OkAsync(api.Client.DeleteAsync(CancelRoute));

        var repeated = await OkAsync(SendAsync(api, MonthlyPlan, "1", end));
        var renewed = await OkAsync(SendAsync(api, MonthlyPlan, "2", end + Month));

        Assert.True(repeated.GetProperty("subscription").GetProperty("cancelAtPeriodEnd").GetBoolean());
        Assert.False(renewed.GetProperty("subscription").GetProperty("cancelAtPeriodEnd").GetBoolean());
    }

    [Fact]
    public async Task Without_a_subscription_there_is_nothing_to_cancel()
    {
        await using var api = await BillingApi.StartAsync(_postgres);

        await FailsAsync(api.Client.DeleteAsync(CancelRoute), HttpStatusCode.NotFound, "no-active-subscription");
    }

    [Fact]
    public async Task Only_the_owners_subscription_is_canceled()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        var data = await StoreData.SeedAsync(api);
        await api.ExecuteAsync("""DELETE FROM billing."Plan" WHERE "Interval" = 'Annual'""");
        await data.AddSubscriptionAsync(Month, userId: data.OtherUserId);

        await FailsAsync(api.Client.DeleteAsync(CancelRoute), HttpStatusCode.NotFound, "no-active-subscription");

        Assert.False(await api.ScalarAsync<bool>("""SELECT "CancelAtPeriodEnd" FROM billing."Subscription" """));
    }
}
