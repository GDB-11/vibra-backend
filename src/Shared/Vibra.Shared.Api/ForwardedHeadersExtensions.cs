using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using IPNetwork = System.Net.IPNetwork;

namespace Vibra.Shared.Api;

/// <summary>IP y esquema reales del cliente cuando la API está detrás de un proxy inverso.</summary>
public static class ForwardedHeadersExtensions
{
    private const string TrustedNetworksKey = "Proxy:TrustedNetworks";

    /// <summary>
    /// Solo se aceptan <c>X-Forwarded-For</c> y <c>X-Forwarded-Proto</c> desde las redes de
    /// <c>Proxy:TrustedNetworks</c> (CIDR). Sin redes configuradas, las cabeceras se ignoran:
    /// de lo contrario cualquier cliente podría fingir su IP.
    /// </summary>
    public static IServiceCollection AddVibraForwardedHeaders(this IServiceCollection services)
    {
        services.AddOptions<ForwardedHeadersOptions>().Configure<IConfiguration>((options, configuration) =>
        {
            var networks = configuration.GetSection(TrustedNetworksKey).Get<string[]>() ?? [];

            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();

            foreach (var network in networks)
                options.KnownIPNetworks.Add(IPNetwork.Parse(network));

            // Con las listas vacías el middleware confiaría en cualquiera: por eso se desactiva.
            options.ForwardedHeaders = networks.Length == 0
                ? ForwardedHeaders.None
                : ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;
        });

        return services;
    }
}
