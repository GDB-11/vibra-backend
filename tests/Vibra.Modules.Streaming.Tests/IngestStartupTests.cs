using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;

namespace Vibra.Modules.Streaming.Tests;

/// <summary>La configuración de la ingesta se comprueba al arrancar. No necesita base de datos.</summary>
public sealed class IngestStartupTests
{
    private static WebApplicationFactory<Program> Host(string adminCode) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Jwt:SigningKey", "clave-solo-para-pruebas-0123456789abcdef");
            builder.UseSetting("Streaming:CdnBaseUrl", StreamingApi.CdnBaseUrl);
            builder.UseSetting("Streaming:SigningKey", StreamingApi.SigningKey);
            builder.UseSetting("Admin:UserCodes:0", adminCode);
            builder.UseSetting("Database:MigrateOnStartup", "false");
        });

    [Theory]
    // Con un administrador hace falta el almacenamiento.
    [InlineData("a0000000-0000-4000-8000-000000000001", "ObjectStorage")]
    [InlineData("persona@example.com", "Admin:UserCodes")]
    public void Refuses_to_start_with_an_incomplete_configuration(string adminCode, string section)
    {
        using var host = Host(adminCode);

        var error = Assert.ThrowsAny<Exception>(() => host.CreateClient());

        Assert.Contains(section, error is OptionsValidationException ? error.Message : error.ToString());
    }

    // Una variable de entorno sin definir llega vacía.
    [Fact]
    public void Starts_without_administrators_or_storage()
    {
        using var host = Host(string.Empty);
        using var client = host.CreateClient();
    }
}
