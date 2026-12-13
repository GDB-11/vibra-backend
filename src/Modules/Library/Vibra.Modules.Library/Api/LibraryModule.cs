using Microsoft.Extensions.DependencyInjection;
using Vibra.Modules.Library.Api.ErrorMappers;
using Vibra.Modules.Library.Api.Validators;
using Vibra.Modules.Library.Application.Contracts;
using Vibra.Modules.Library.Application.Repositories;
using Vibra.Modules.Library.Application.Services;
using Vibra.Modules.Library.Infrastructure.Repositories;
using Vibra.Shared.Api;
using Vibra.Shared.Infrastructure.Migrations;

namespace Vibra.Modules.Library.Api;

/// <summary>Punto de entrada del módulo Library.</summary>
public static class LibraryModule
{
    /// <summary>Migraciones del módulo Library.</summary>
    public static ModuleMigrations Migrations { get; } = new("library", typeof(LibraryModule).Assembly);

    /// <summary>Registra los servicios del módulo Library.</summary>
    public static IServiceCollection AddLibraryModule(this IServiceCollection services)
    {
        services.AddScoped<IPlaylistRepository, PlaylistRepository>();
        services.AddScoped<IPlaylistTrackRepository, PlaylistTrackRepository>();
        services.AddScoped<ITrackLikeRepository, TrackLikeRepository>();
        services.AddScoped<IPlaylistService, PlaylistService>();
        services.AddScoped<IPlaylistTrackService, PlaylistTrackService>();
        services.AddScoped<ILikeService, LikeService>();
        services.AddSingleton<IPlaylistErrorMapper, PlaylistErrorMapper>();
        services.AddSingleton<IPlaylistTrackErrorMapper, PlaylistTrackErrorMapper>();
        services.AddSingleton<ILikeErrorMapper, LikeErrorMapper>();
        services.AddSingleton<IRequestValidator<CreatePlaylistRequest>, CreatePlaylistRequestValidator>();
        services.AddSingleton<IRequestValidator<RenamePlaylistRequest>, RenamePlaylistRequestValidator>();
        services.AddSingleton<IRequestValidator<AddPlaylistTrackRequest>, AddPlaylistTrackRequestValidator>();
        services.AddSingleton<IRequestValidator<MovePlaylistTrackRequest>, MovePlaylistTrackRequestValidator>();

        return services;
    }
}
