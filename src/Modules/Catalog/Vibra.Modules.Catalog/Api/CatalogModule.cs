using Microsoft.Extensions.DependencyInjection;
using Vibra.Modules.Catalog.Api.ErrorMappers;
using Vibra.Modules.Catalog.Application.Repositories;
using Vibra.Modules.Catalog.Application.Services;
using Vibra.Modules.Catalog.Application.Storage;
using Vibra.Modules.Catalog.Infrastructure.Repositories;
using Vibra.Modules.Catalog.Infrastructure.Storage;
using Vibra.Shared.Infrastructure.Migrations;

namespace Vibra.Modules.Catalog.Api;

/// <summary>Punto de entrada del módulo Catalog.</summary>
public static class CatalogModule
{
    /// <summary>Migraciones del módulo Catalog.</summary>
    public static ModuleMigrations Migrations { get; } = new("catalog", typeof(CatalogModule).Assembly);

    /// <summary>
    /// Registra solo la publicación de pistas, para el worker de ingesta: no tiene el resto de dependencias
    /// del catálogo.
    /// </summary>
    public static IServiceCollection AddCatalogTrackPublishing(this IServiceCollection services)
    {
        services.AddScoped<ITrackRepository, TrackRepository>();
        services.AddScoped<ITrackPublisher, TrackPublisher>();

        return services;
    }

    /// <summary>Registra los servicios del módulo Catalog.</summary>
    public static IServiceCollection AddCatalogModule(this IServiceCollection services)
    {
        services.AddOptions<ImageSettings>()
            .BindConfiguration(ImageSettings.Section)
            .Validate(settings => settings.HasValidBaseUrl(), "Images:BaseUrl debe ser una URL https sin consulta.")
            .Validate(settings => settings.Widths.All(width => width > 0), "Images:CoverWidths debe ser positivo.")
            .ValidateOnStart();

        services.AddScoped<IArtistRepository, ArtistRepository>();
        services.AddScoped<IAlbumRepository, AlbumRepository>();
        services.AddScoped<ITrackRepository, TrackRepository>();
        services.AddScoped<ICatalogCodeRepository, CatalogCodeRepository>();
        services.AddScoped<ICatalogProductRepository, CatalogProductRepository>();
        services.AddSingleton<IImageUrlBuilder, ImageUrlBuilder>();
        services.AddSingleton<CatalogResponses>();
        services.AddScoped<IArtistService, ArtistService>();
        services.AddScoped<IAlbumService, AlbumService>();
        services.AddScoped<ITrackService, TrackService>();
        services.AddScoped<ISearchService, SearchService>();
        services.AddScoped<ITrackLookup, TrackLookup>();
        services.AddScoped<ITrackDirectory, TrackDirectory>();
        services.AddScoped<ICatalogCodeLookup, CatalogCodeLookup>();
        services.AddScoped<ICatalogProductLookup, CatalogProductLookup>();
        services.AddSingleton<IArtistErrorMapper, ArtistErrorMapper>();
        services.AddSingleton<IAlbumErrorMapper, AlbumErrorMapper>();
        services.AddSingleton<ITrackErrorMapper, TrackErrorMapper>();
        services.AddSingleton<ISearchErrorMapper, SearchErrorMapper>();

        return services;
    }
}
