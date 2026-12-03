using System.Net;
using System.Net.Http.Json;
using Vibra.Migrations.Tests;
using Vibra.Modules.Identity.Application.Contracts;

namespace Vibra.Modules.Identity.Tests;

public sealed class RateLimitTests : IClassFixture<PostgresFixture>
{
    private const string Proxy = "10.1.2.3";
    private const string Stranger = "203.0.113.9";

    private static readonly IReadOnlyDictionary<string, string> Settings = new Dictionary<string, string>
    {
        ["RateLimiting:Auth:PermitLimit"] = "2",
        ["RateLimiting:Auth:WindowSeconds"] = "3600",
        ["Proxy:TrustedNetworks:0"] = "10.0.0.0/8",
    };

    private readonly PostgresFixture _postgres;

    public RateLimitTests(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    [Fact]
    public async Task Auth_requests_over_the_limit_get_429_problem()
    {
        await using var api = await IdentityApi.StartAsync(_postgres, settings: Settings);

        await ExhaustAsync(api, Proxy, "198.51.100.1");
        using var response = await LoginAsync(api, Proxy, "198.51.100.1");

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.NotNull(response.Headers.RetryAfter);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("urn:vibra:problem:too-many-requests", body);
        Assert.Contains("traceId", body);
    }

    [Fact]
    public async Task Each_client_behind_the_proxy_has_its_own_limit()
    {
        await using var api = await IdentityApi.StartAsync(_postgres, settings: Settings);

        await ExhaustAsync(api, Proxy, "198.51.100.1");
        using var response = await LoginAsync(api, Proxy, "198.51.100.2");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Forwarded_address_from_untrusted_source_is_ignored()
    {
        await using var api = await IdentityApi.StartAsync(_postgres, settings: Settings);

        await ExhaustAsync(api, Stranger, "198.51.100.1");
        using var response = await LoginAsync(api, Stranger, "198.51.100.2");

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    private static async Task ExhaustAsync(IdentityApi api, string remote, string forwardedFor)
    {
        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var response = await LoginAsync(api, remote, forwardedFor);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }

    private static async Task<HttpResponseMessage> LoginAsync(IdentityApi api, string remote, string forwardedFor)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/v1/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest("nadie@example.com", IdentityApi.Password)),
        };
        request.Headers.Add(RemoteAddressFilter.Header, remote);
        request.Headers.Add("X-Forwarded-For", forwardedFor);

        return await api.Client.SendAsync(request);
    }
}
