using System.Net;
using Vibra.Migrations.Tests;
using Vibra.Modules.Testing;
using static Vibra.Modules.Library.Tests.LibraryRequests;
using static Vibra.Modules.Testing.PersonalApi;

namespace Vibra.Modules.Library.Tests;

public sealed class LikeTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _postgres;

    public LikeTests(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    [Fact]
    public async Task Liking_and_unliking_are_idempotent()
    {
        await using var api = await PersonalApi.StartAsync(_postgres);

        await AssertStatusAsync(api.Client.PutAsync($"{Likes}/{First}", null), HttpStatusCode.NoContent);
        await AssertStatusAsync(api.Client.PutAsync($"{Likes}/{First}", null), HttpStatusCode.NoContent);
        var liked = Assert.Single(await api.WalkAsync(Likes, 10));
        Assert.Equal(First, TrackId(liked));
        Assert.True(liked.GetProperty("isLocked").GetBoolean());

        await AssertStatusAsync(api.Client.DeleteAsync($"{Likes}/{First}"), HttpStatusCode.NoContent);
        await AssertStatusAsync(api.Client.DeleteAsync($"{Likes}/{First}"), HttpStatusCode.NoContent);
        Assert.Empty(await api.WalkAsync(Likes, 10));
    }

    [Fact]
    public async Task Likes_are_listed_newest_first_across_pages()
    {
        await using var api = await PersonalApi.StartAsync(_postgres);

        foreach (var track in new[] { Second, First, Third })
            await AssertStatusAsync(api.Client.PutAsync($"{Likes}/{track}", null), HttpStatusCode.NoContent);

        Assert.Equal([Third, First, Second], (await api.WalkAsync(Likes, 1)).Select(TrackId));
    }

    [Fact]
    public async Task A_liked_track_that_stops_being_visible_is_omitted_and_can_still_be_unliked()
    {
        await using var api = await PersonalApi.StartAsync(_postgres);

        foreach (var track in new[] { First, Second, Third })
            await AssertStatusAsync(api.Client.PutAsync($"{Likes}/{track}", null), HttpStatusCode.NoContent);

        await api.ExecuteAsync(
            """UPDATE catalog."Track" SET "Status" = 'Failed' WHERE "TrackCode" = @Code""", new { Code = Second });

        // Páginas de dos: la pista oculta es la del cursor.
        Assert.Equal([Third, First], (await api.WalkAsync(Likes, 2)).Select(TrackId));
        await AssertStatusAsync(api.Client.DeleteAsync($"{Likes}/{Second}"), HttpStatusCode.NoContent);
        Assert.Equal(2, await api.ScalarAsync<int>("""SELECT count(*)::int FROM library."TrackLike" """));
    }

    [Theory]
    [InlineData("d0000000-0000-4000-8000-000000000004")]
    [InlineData("d0000000-0000-4000-8000-0000000000ff")]
    public async Task A_hidden_or_unknown_track_cannot_be_liked(string trackId)
    {
        await using var api = await PersonalApi.StartAsync(_postgres);

        await AssertStatusAsync(api.Client.PutAsync($"{Likes}/{trackId}", null), HttpStatusCode.NotFound);
    }
}
