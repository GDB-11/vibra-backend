using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Vibra.Shared.Api;

/// <summary>Sección <c>Admin</c> de la configuración.</summary>
public sealed class AdminSettings
{
    public const string Section = "Admin";

    /// <summary>
    /// Códigos públicos (<c>UserCode</c>) de las cuentas administradoras. Sin ninguno, nadie lo es. Las
    /// entradas vacías se ignoran, para poder dejar sin definir una variable de entorno.
    /// </summary>
    public List<string> UserCodes { get; set; } = [];

    public bool HasAdministrators => UserCodes.Any(code => !string.IsNullOrWhiteSpace(code));

    public bool IsAdministrator(Guid userCode) =>
        UserCodes.Any(code => Guid.TryParse(code, out var admin) && admin == userCode);

    internal bool IsValid() =>
        UserCodes.All(code => string.IsNullOrWhiteSpace(code) || Guid.TryParse(code, out _));
}

/// <summary>Autorización de los endpoints de administración. No hay roles (decisión 018).</summary>
public static class AdminAuthorization
{
    /// <summary>Política que exige una cuenta administradora; las demás reciben 403.</summary>
    public const string Policy = "admin";

    public static IServiceCollection AddVibraAdminPolicy(this IServiceCollection services)
    {
        services.AddOptions<AdminSettings>()
            .BindConfiguration(AdminSettings.Section)
            .Validate(settings => settings.IsValid(), "Admin:UserCodes solo admite códigos de usuario.")
            .ValidateOnStart();

        services.AddSingleton<IAuthorizationHandler, AdminHandler>();
        services.AddAuthorizationBuilder()
            .AddPolicy(Policy, policy => policy.RequireAuthenticatedUser().AddRequirements(new AdminRequirement()));

        return services;
    }

    private sealed class AdminRequirement : IAuthorizationRequirement;

    private sealed class AdminHandler : AuthorizationHandler<AdminRequirement>
    {
        private readonly IOptions<AdminSettings> _settings;

        public AdminHandler(IOptions<AdminSettings> settings)
        {
            _settings = settings;
        }

        protected override Task HandleRequirementAsync(
            AuthorizationHandlerContext context, AdminRequirement requirement)
        {
            var subject = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? context.User.FindFirstValue("sub");

            if (Guid.TryParse(subject, out var userCode) && _settings.Value.IsAdministrator(userCode))
                context.Succeed(requirement);

            return Task.CompletedTask;
        }
    }
}
