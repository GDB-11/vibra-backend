using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Vibra.Migrations.Tests;

namespace Vibra.Modules.Identity.Tests;

public sealed class MeTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _postgres;

    public MeTests(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    [Fact]
    public async Task Valid_token_returns_the_registered_profile()
    {
        await using var api = await IdentityApi.StartAsync(_postgres);
        var email = IdentityApi.NewEmail();
        var session = await IdentityApi.TokensAsync(await api.RegisterAsync(email, displayName: "María José"));

        var response = await GetMeAsync(api, session.AccessToken);

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, body);
        Assert.True(response.Headers.CacheControl?.NoStore);

        var profile = JsonDocument.Parse(body).RootElement;
        // Solo estas propiedades: el UserId interno no sale del backend.
        Assert.Equal(["displayName", "email", "id"], profile.EnumerateObject().Select(p => p.Name).Order());
        Assert.Equal(Guid.Parse(new JsonWebToken(session.AccessToken).Subject), profile.GetProperty("id").GetGuid());
        Assert.Equal(email, profile.GetProperty("email").GetString());
        Assert.Equal("María José", profile.GetProperty("displayName").GetString());
    }

    [Fact]
    public async Task Missing_token_is_401()
    {
        await using var api = await IdentityApi.StartAsync(_postgres);

        await Problem.AssertAsync(await GetMeAsync(api, null), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Altered_token_is_401()
    {
        await using var api = await IdentityApi.StartAsync(_postgres);
        var mine = (await api.NewSessionAsync()).AccessToken.Split('.');
        var other = (await api.NewSessionAsync()).AccessToken.Split('.');

        // El contenido de otro usuario con mi firma.
        await Problem.AssertAsync(
            await GetMeAsync(api, $"{mine[0]}.{other[1]}.{mine[2]}"), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Expired_token_is_401()
    {
        await using var api = await IdentityApi.StartAsync(_postgres);
        var session = await api.NewSessionAsync();

        api.Clock.Advance(TimeSpan.FromMinutes(15));

        await Problem.AssertAsync(await GetMeAsync(api, session.AccessToken), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Deleted_user_is_401()
    {
        await using var api = await IdentityApi.StartAsync(_postgres);
        var email = IdentityApi.NewEmail();
        var session = await api.NewSessionAsync(email);

        await api.ScalarAsync<long>(
            """DELETE FROM identity."User" WHERE "Email" = @Email RETURNING "UserId" """, new { Email = email });

        await Problem.AssertAsync(
            await GetMeAsync(api, session.AccessToken), HttpStatusCode.Unauthorized, "unauthorized");
    }

    private static async Task<HttpResponseMessage> GetMeAsync(IdentityApi api, string? accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/v1/me");

        if (accessToken is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        return await api.Client.SendAsync(request);
    }
}
