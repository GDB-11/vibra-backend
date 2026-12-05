namespace Vibra.Modules.Billing.Infrastructure.Sql;

internal static class SubscriptionRepositorySql
{
    // Primero la vigente; si no la hay, la de periodo más reciente.
    public const string FindLatest =
        """
        SELECT p."PlanCode", p."Interval", s."Status", s."CurrentPeriodEnd", s."CancelAtPeriodEnd"
        FROM billing."Subscription" s
        JOIN billing."Plan" p ON p."PlanId" = s."PlanId"
        WHERE s."UserId" = @UserId
        ORDER BY (s."Status" = 'Active' AND @Now < s."CurrentPeriodEnd") DESC,
                 s."CurrentPeriodEnd" DESC, s."SubscriptionId" DESC
        LIMIT 1
        """;

    public const string CancelAtPeriodEnd =
        """
        UPDATE billing."Subscription"
        SET "CancelAtPeriodEnd" = true
        WHERE "UserId" = @UserId
          AND ("Status" = 'PastDue' OR ("Status" = 'Active' AND @Now < "CurrentPeriodEnd"))
        """;
}
