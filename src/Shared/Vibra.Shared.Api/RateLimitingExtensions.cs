using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Vibra.Shared.Api;

/// <summary>Límite de solicitudes por IP. Los contadores viven en memoria: valen para una sola instancia.</summary>
public static class RateLimitingExtensions
{
    /// <summary>Política de los endpoints de registro e inicio y renovación de sesión.</summary>
    public const string AuthPolicy = "auth";

    /// <summary>Registra las políticas. Al superar el límite se responde 429 con Problem Details.</summary>
    public static IServiceCollection AddVibraRateLimiting(this IServiceCollection services)
    {
        services.AddOptions<AuthRateLimitSettings>()
            .BindConfiguration(AuthRateLimitSettings.Section)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services.AddRateLimiter(options =>
        {
            options.OnRejected = (context, _) => new ValueTask(RejectAsync(context));
            options.AddPolicy(AuthPolicy, httpContext =>
            {
                var settings = httpContext.RequestServices
                    .GetRequiredService<IOptions<AuthRateLimitSettings>>().Value;

                return RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = settings.PermitLimit,
                        Window = TimeSpan.FromSeconds(settings.WindowSeconds),
                        QueueLimit = 0,
                    });
            });
        });
    }

    private static Task RejectAsync(OnRejectedContext context)
    {
        var httpContext = context.HttpContext;

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            httpContext.Response.Headers.RetryAfter =
                ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

        return Problems.TooManyRequests()
            .ToActionResult(httpContext)
            .ExecuteResultAsync(new ActionContext(httpContext, new RouteData(), new ActionDescriptor()));
    }
}
