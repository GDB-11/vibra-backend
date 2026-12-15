using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Vibra.Modules.Streaming.Api.ErrorMappers;
using Vibra.Modules.Streaming.Api.Validators;
using Vibra.Modules.Streaming.Application.Contracts;
using Vibra.Modules.Streaming.Application.Media;
using Vibra.Modules.Streaming.Application.Repositories;
using Vibra.Modules.Streaming.Application.Services;
using Vibra.Modules.Streaming.Application.Storage;
using Vibra.Modules.Streaming.Infrastructure.Media;
using Vibra.Modules.Streaming.Infrastructure.Repositories;
using Vibra.Modules.Streaming.Infrastructure.Storage;
using Vibra.Shared.Api;
using Vibra.Shared.Infrastructure.Migrations;

namespace Vibra.Modules.Streaming.Api;

/// <summary>Punto de entrada del módulo Streaming.</summary>
public static class StreamingModule
{
    private const string StorageMessage =
        "ObjectStorage necesita ServiceUrl (https), Bucket, AccessKeyId y SecretAccessKey.";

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

        // Sin administradores nadie llega a la ingesta, así que el almacenamiento puede faltar.
        var storage = AddIngestInfrastructure(services)
            .Validate<IOptions<AdminSettings>>(
                (options, admin) => !admin.Value.HasAdministrators || options.IsComplete(), StorageMessage);

        if (validateOnStart)
            storage.ValidateOnStart();

        services.AddScoped<IIngestService, IngestService>();
        services.AddSingleton<IIngestErrorMapper, IngestErrorMapper>();
        services.AddSingleton<IRequestValidator<CreateIngestJobRequest>, CreateIngestJobRequestValidator>();

        services.AddSingleton<IStreamUrlSigner, HmacStreamUrlSigner>();
        services.AddScoped<IStreamService, StreamService>();
        services.AddSingleton<IStreamErrorMapper, StreamErrorMapper>();

        return services;
    }

    /// <summary>
    /// Registra lo que el worker necesita para procesar los trabajos de ingesta. Necesita además la
    /// publicación de pistas de Catalog.
    /// </summary>
    public static IServiceCollection AddStreamingIngestWorker(this IServiceCollection services)
    {
        AddIngestInfrastructure(services)
            .Validate(options => options.IsComplete(), StorageMessage)
            .ValidateOnStart();

        services.AddSingleton<IFlacInspector, FfmpegFlacInspector>();
        services.AddSingleton<IPreviewEncoder, FfmpegPreviewEncoder>();
        services.AddScoped<IIngestProcessor, IngestProcessor>();

        return services;
    }

    private static OptionsBuilder<ObjectStorageSettings> AddIngestInfrastructure(IServiceCollection services)
    {
        services.AddOptions<IngestSettings>()
            .BindConfiguration(IngestSettings.Section)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<IAudioFileRepository, AudioFileRepository>();
        services.AddScoped<IIngestJobRepository, IngestJobRepository>();
        services.AddSingleton<IAudioObjectStorage, R2AudioObjectStorage>();

        return services.AddOptions<ObjectStorageSettings>().BindConfiguration(ObjectStorageSettings.Section);
    }
}
