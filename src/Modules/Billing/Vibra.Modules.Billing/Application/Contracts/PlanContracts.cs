using Vibra.Modules.Billing.Domain;

namespace Vibra.Modules.Billing.Application.Contracts;

/// <summary>Plan de suscripción. El precio va en centavos con su código de moneda ISO 4217.</summary>
public sealed record PlanResponse(
    Guid Id,
    PlanInterval Interval,
    int PriceCents,
    string Currency,
    string StoreProductId);

/// <summary>Todos los planes. Son pocos y fijos, así que la lista no se pagina.</summary>
public sealed record PlanListResponse(IReadOnlyList<PlanResponse> Items);
