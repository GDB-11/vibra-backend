using System.Net;
using System.Text.Json;
using Vibra.Migrations.Tests;

namespace Vibra.Modules.Billing.Tests;

/// <summary>Los valores de los planes son de prueba: la respuesta tiene que salir de la base.</summary>
public sealed class PlanTests : IClassFixture<PostgresFixture>
{
    private static readonly Guid Monthly = Guid.Parse("11111111-1111-4111-8111-111111111111");
    private static readonly Guid Annual = Guid.Parse("22222222-2222-4222-8222-222222222222");

    private readonly PostgresFixture _postgres;

    public PlanTests(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    private static Task InsertPlansAsync(BillingApi api) =>
        api.ExecuteAsync(
            """
            INSERT INTO billing."Plan" ("PlanCode", "Interval", "PriceCents", "Currency", "StoreProductId")
            VALUES (@Annual, 'Annual', 5000, 'USD', 'prueba.anual'),
                   (@Monthly, 'Monthly', 700, 'USD', 'prueba.mensual')
            """,
            new { Monthly, Annual });

    private static async Task<List<JsonElement>> ListAsync(BillingApi api)
    {
        using var response = await api.Client.GetAsync("/v1/plans");
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{response.StatusCode}: {body}");

        var root = JsonDocument.Parse(body).RootElement;

        Assert.Equal(["items"], root.EnumerateObject().Select(property => property.Name));

        return [.. root.GetProperty("items").EnumerateArray().Select(item => item.Clone())];
    }

    private static void AssertPlan(
        JsonElement plan, Guid id, string interval, int priceCents, string currency, string storeProductId)
    {
        Assert.Equal(
            ["currency", "id", "interval", "priceCents", "storeProductId"],
            plan.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
        Assert.Equal(id, plan.GetProperty("id").GetGuid());
        Assert.Equal(interval, plan.GetProperty("interval").GetString());
        Assert.Equal(priceCents, plan.GetProperty("priceCents").GetInt32());
        Assert.Equal(currency, plan.GetProperty("currency").GetString());
        Assert.Equal(storeProductId, plan.GetProperty("storeProductId").GetString());
    }

    [Fact]
    public async Task Plans_come_from_the_database_cheapest_first()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        await InsertPlansAsync(api);

        var plans = await ListAsync(api);

        Assert.Equal(2, plans.Count);
        AssertPlan(plans[0], Monthly, "Monthly", 700, "USD", "prueba.mensual");
        AssertPlan(plans[1], Annual, "Annual", 5000, "USD", "prueba.anual");
    }

    [Fact]
    public async Task A_price_changed_in_the_database_is_returned()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        await InsertPlansAsync(api);
        await ListAsync(api);

        await api.ExecuteAsync(
            """UPDATE billing."Plan" SET "PriceCents" = 800 WHERE "PlanCode" = @Monthly""", new { Monthly });

        var plans = await ListAsync(api);

        Assert.Equal(800, plans[0].GetProperty("priceCents").GetInt32());
    }

    [Fact]
    public async Task Without_plans_the_list_is_empty()
    {
        await using var api = await BillingApi.StartAsync(_postgres);

        Assert.Empty(await ListAsync(api));
    }

    [Fact]
    public async Task Without_a_session_it_responds_401()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        using var client = api.CreateAnonymousClient();

        using var response = await client.GetAsync("/v1/plans");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("limit=1", "limit")]
    [InlineData("cursor=x", "cursor")]
    [InlineData("interval=Monthly", "interval")]
    public async Task Any_query_parameter_is_rejected(string query, string field)
    {
        await using var api = await BillingApi.StartAsync(_postgres);

        using var response = await api.Client.GetAsync($"/v1/plans?{query}");

        var problem = await Problem.AssertAsync(response, HttpStatusCode.BadRequest, "validation");
        Assert.Equal([field], problem.GetProperty("errors").EnumerateObject().Select(error => error.Name));
    }

    [Fact]
    public async Task A_database_failure_responds_500_without_details()
    {
        await using var api = await BillingApi.StartAsync(_postgres);
        await api.ExecuteAsync("""ALTER TABLE billing."Plan" RENAME TO "PlanRota" """);

        using var response = await api.Client.GetAsync("/v1/plans");

        var problem = await Problem.AssertAsync(response, HttpStatusCode.InternalServerError);
        var body = problem.GetRawText();
        Assert.DoesNotContain("Plan", body, StringComparison.Ordinal);
        Assert.DoesNotContain("SELECT", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Exception", body, StringComparison.Ordinal);
    }
}
