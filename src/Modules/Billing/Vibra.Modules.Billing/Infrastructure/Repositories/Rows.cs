using Vibra.Modules.Billing.Domain;

namespace Vibra.Modules.Billing.Infrastructure.Repositories;

internal sealed record PlanRow(Guid PlanCode, string Interval, int PriceCents, string Currency, string StoreProductId)
{
    public Plan ToPlan() =>
        new()
        {
            PlanCode = PlanCode,
            Interval = Enum.Parse<PlanInterval>(Interval),
            PriceCents = PriceCents,
            Currency = Currency,
            StoreProductId = StoreProductId,
        };
}
