namespace Vibra.Modules.Billing.Infrastructure.Sql;

internal static class PlanRepositorySql
{
    public const string List =
        """
        SELECT p."PlanCode", p."Interval", p."PriceCents", p."Currency", p."StoreProductId"
        FROM billing."Plan" p
        ORDER BY p."PriceCents", p."PlanCode"
        """;
}
