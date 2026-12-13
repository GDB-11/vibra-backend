using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Vibra.Migrations.Tests;
using Vibra.Modules.Testing;
using static Vibra.Modules.Testing.PersonalApi;

namespace Vibra.Modules.History.Tests;

public sealed class HistoryTests : IClassFixture<PostgresFixture>
{
    private const string History = "/v1/me/history";

    private readonly PostgresFixture _postgres;

    public HistoryTests(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    [Fact]
    public async Task A_play_is_recorded_with_its_time_and_played_ms()
    {
        await using var api = await PersonalApi.StartAsync(_postgres);

        await RecordAsync(api.Client, First, 1234);

        var play = Assert.Single(await api.WalkAsync(History, 10));
        Assert.Equal(First, play.GetProperty("track").GetProperty("id").GetGuid());
        Assert.Equal(1234, play.GetProperty("playedMs").GetInt32());
        Assert.Equal(api.Clock.GetUtcNow(), play.GetProperty("playedAt").GetDateTimeOffset());
        Assert.EndsWith("+00:00", play.GetProperty("playedAt").GetString()!.Replace("Z", "+00:00"));
    }

    [Fact]
    public async Task Every_play_is_listed_newest_first_across_pages()
    {
        await using var api = await PersonalApi.StartAsync(_postgres);
        await RecordAsync(api.Client, First, 0);
        api.Clock.Advance(TimeSpan.FromSeconds(1));
        await RecordAsync(api.Client, Second, 1);
        // Dos en el mismo instante: desempata el orden de registro.
        await RecordAsync(api.Client, Third, 2);
        api.Clock.Advance(TimeSpan.FromSeconds(1));
        await RecordAsync(api.Client, First, 3);

        var plays = await api.WalkAsync(History, 1);

        Assert.Equal([3, 2, 1, 0], plays.Select(PlayedMs));
        Assert.Equal(4, plays.Select(play => play.GetProperty("id").GetGuid()).Distinct().Count());
    }

    [Fact]
    public async Task A_play_of_a_track_that_stops_being_visible_is_omitted_without_breaking_the_pages()
    {
        await using var api = await PersonalApi.StartAsync(_postgres);
        await RecordAsync(api.Client, First, 0);
        await RecordAsync(api.Client, Second, 1);
        await RecordAsync(api.Client, Third, 2);

        await api.ExecuteAsync(
            """UPDATE catalog."Track" SET "Status" = 'Failed' WHERE "TrackCode" = @Code""", new { Code = Second });

        Assert.Equal([2, 0], (await api.WalkAsync(History, 2)).Select(PlayedMs));
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task Every_route_requires_a_session(string method)
    {
        await using var api = await PersonalApi.StartAsync(_postgres);
        using var client = api.CreateAnonymousClient();

        await AssertStatusAsync(
            client.SendAsync(new HttpRequestMessage(new HttpMethod(method), History)), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Each_user_sees_only_their_own_history_and_cursors()
    {
        await using var api = await PersonalApi.StartAsync(_postgres);
        await RecordAsync(api.Client, First, 0);
        await RecordAsync(api.Client, Second, 1);
        var cursor = (await api.GetJsonAsync($"{History}?limit=1")).GetProperty("nextCursor").GetString();
        using var other = await api.CreateOtherUserAsync();

        using var response = await other.GetAsync(History);
        Assert.Equal(0, (await ReadAsync(response, HttpStatusCode.OK)).GetProperty("items").GetArrayLength());
        await AssertStatusAsync(other.GetAsync($"{History}?cursor={cursor}"), HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("d0000000-0000-4000-8000-000000000004")]
    [InlineData("d0000000-0000-4000-8000-0000000000ff")]
    public async Task A_hidden_or_unknown_track_is_not_recorded(string trackId)
    {
        await using var api = await PersonalApi.StartAsync(_postgres);

        await AssertStatusAsync(
            api.Client.PostAsJsonAsync(History, new { trackId, playedMs = 1 }), HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("""{"playedMs":1}""", "trackId")]
    [InlineData("""{"trackId":null,"playedMs":1}""", "trackId")]
    [InlineData("""{"trackId":"00000000-0000-0000-0000-000000000000","playedMs":1}""", "trackId")]
    [InlineData("""{"trackId":"d0000000-0000-4000-8000-000000000001"}""", "playedMs")]
    [InlineData("""{"trackId":"d0000000-0000-4000-8000-000000000001","playedMs":null}""", "playedMs")]
    [InlineData("""{"trackId":"d0000000-0000-4000-8000-000000000001","playedMs":-1}""", "playedMs")]
    [InlineData("""{"trackId":"d0000000-0000-4000-8000-000000000001","playedMs":86400001}""", "playedMs")]
    [InlineData("""{"trackId":"d0000000-0000-4000-8000-000000000001","playedMs":1,"playedAt":1}""", "playedAt")]
    public async Task Invalid_plays_are_rejected(string body, string field)
    {
        await using var api = await PersonalApi.StartAsync(_postgres);

        using var response = await api.Client.PostAsync(
            History, new StringContent(body, Encoding.UTF8, "application/json"));
        var problem = await ReadAsync(response, HttpStatusCode.BadRequest);

        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _), problem.ToString());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(86_400_000)]
    public async Task The_limits_of_played_ms_are_accepted(int playedMs)
    {
        await using var api = await PersonalApi.StartAsync(_postgres);

        await RecordAsync(api.Client, First, playedMs);
    }

    private static Task RecordAsync(HttpClient client, Guid trackId, int playedMs) =>
        AssertStatusAsync(client.PostAsJsonAsync(History, new { trackId, playedMs }), HttpStatusCode.NoContent);

    private static int PlayedMs(JsonElement play) => play.GetProperty("playedMs").GetInt32();
}
