using Microsoft.Extensions.DependencyInjection;
using Vibra.Modules.Streaming.Api.ErrorMappers;
using Vibra.Modules.Streaming.Application.Repositories;
using Vibra.Modules.Streaming.Application.Services;
using Vibra.Modules.Streaming.Application.Storage;
using Vibra.Modules.Streaming.Infrastructure.Repositories;
using Vibra.Modules.Streaming.Infrastructure.Storage;
using Vibra.Shared.Infrastructure.Migrations;

namespace Vibra.Modules.Streaming.Api;

/// <summary>Punto de entrada del módulo Streaming.</summary>
public static class StreamingModule
{
    /// <summary>Migraciones del módulo Streaming.</summary>
    public static ModuleMigrations Migrations { get; } = new("streaming", typeof(StreamingModule).Assembly);

    /// <summary>Registra los servicios del módulo Streaming.</summary>
    /// <param name="validateOnStart">
    /// Sin CDN ni clave válidas, la API no arranca. Solo la exportación de OpenAPI, que no tiene secretos, lo desactiva.
    /// </param>
    public static IServiceCollection AddStreamingModule(this IServiceCollection services, bool validateOnStart = true)
    {
        var settings = services.AddOptions<StreamingSettings>()
            .BindConfiguration(StreamingSettings.Section)
            .ValidateDataAnnotations()
            .Validate(options => options.HasValidCdnBaseUrl(), "Streaming:CdnBaseUrl debe ser una URL https sin consulta.")
            .Validate(options => options.HasValidLifetime(), "Streaming:UrlLifetime debe estar entre 1 minuto y 1 hora.");

        if (validateOnStart)
            settings.ValidateOnStart();

        services.AddScoped<IAudioFileRepository, AudioFileRepository>();
        services.AddSingleton<IStreamUrlSigner, HmacStreamUrlSigner>();
        services.AddScoped<IStreamService, StreamService>();
        services.AddSingleton<IStreamErrorMapper, StreamErrorMapper>();

        return services;
    }
}
