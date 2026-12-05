using Microsoft.Extensions.DependencyInjection;
using Vibra.Modules.Billing.Api.ErrorMappers;
using Vibra.Modules.Billing.Application.Repositories;
using Vibra.Modules.Billing.Application.Services;
using Vibra.Modules.Billing.Infrastructure.Repositories;
using Vibra.Shared.Infrastructure.Migrations;

namespace Vibra.Modules.Billing.Api;

/// <summary>Punto de entrada del módulo Billing.</summary>
public static class BillingModule
{
    /// <summary>Migraciones del módulo Billing.</summary>
    public static ModuleMigrations Migrations { get; } = new("billing", typeof(BillingModule).Assembly);

    /// <summary>Registra los servicios del módulo Billing.</summary>
    public static IServiceCollection AddBillingModule(this IServiceCollection services)
    {
        services.AddScoped<IPlanRepository, PlanRepository>();
        services.AddScoped<IPlanService, PlanService>();
        services.AddSingleton<IPlanErrorMapper, PlanErrorMapper>();
        services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
        services.AddScoped<IPurchaseRepository, PurchaseRepository>();
        services.AddScoped<IEntitlementService, EntitlementService>();
        services.AddSingleton<IEntitlementErrorMapper, EntitlementErrorMapper>();

        return services;
    }
}
