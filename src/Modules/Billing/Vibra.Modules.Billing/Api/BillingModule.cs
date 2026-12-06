using Microsoft.Extensions.DependencyInjection;
using Vibra.Modules.Billing.Api.ErrorMappers;
using Vibra.Modules.Billing.Api.Validators;
using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Modules.Billing.Application.Payments;
using Vibra.Modules.Billing.Application.Repositories;
using Vibra.Modules.Billing.Application.Services;
using Vibra.Modules.Billing.Infrastructure.Payments;
using Vibra.Modules.Billing.Infrastructure.Repositories;
using Vibra.Modules.Catalog.Application.Services;
using Vibra.Shared.Api;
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
        services.AddScoped<ICatalogAccess, CatalogAccess>();
        services.AddSingleton<IEntitlementErrorMapper, EntitlementErrorMapper>();

        services.AddOptions<BillingSettings>().BindConfiguration(BillingSettings.Section);
        services.AddSingleton<IPaymentGateway, StoreKitDemoGateway>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IStoreKitService, StoreKitService>();
        services.AddSingleton<IStoreKitErrorMapper, StoreKitErrorMapper>();
        services.AddScoped<IPurchaseService, PurchaseService>();
        services.AddSingleton<IPurchaseErrorMapper, PurchaseErrorMapper>();
        services.AddScoped<ISubscriptionService, SubscriptionService>();
        services.AddSingleton<ISubscriptionErrorMapper, SubscriptionErrorMapper>();
        services.AddSingleton<IRequestValidator<StoreKitTransactionRequest>, StoreKitTransactionRequestValidator>();

        return services;
    }
}
