using Microsoft.Extensions.DependencyInjection;
using Vibra.Modules.History.Api.ErrorMappers;
using Vibra.Modules.History.Api.Validators;
using Vibra.Modules.History.Application.Contracts;
using Vibra.Modules.History.Application.Repositories;
using Vibra.Modules.History.Application.Services;
using Vibra.Modules.History.Infrastructure.Repositories;
using Vibra.Shared.Api;
using Vibra.Shared.Infrastructure.Migrations;

namespace Vibra.Modules.History.Api;

/// <summary>Punto de entrada del módulo History.</summary>
public static class HistoryModule
{
    /// <summary>Migraciones del módulo History.</summary>
    public static ModuleMigrations Migrations { get; } = new("history", typeof(HistoryModule).Assembly);

    /// <summary>Registra los servicios del módulo History.</summary>
    public static IServiceCollection AddHistoryModule(this IServiceCollection services)
    {
        services.AddScoped<IPlayEventRepository, PlayEventRepository>();
        services.AddScoped<IHistoryService, HistoryService>();
        services.AddSingleton<IHistoryErrorMapper, HistoryErrorMapper>();
        services.AddSingleton<IRequestValidator<RecordPlayRequest>, RecordPlayRequestValidator>();

        return services;
    }
}
