using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using VirtualArboretum.Persistence.SqlServer;
using VirtualArboretum.Plant.Core;

namespace VirtualArboretum.Api.Tests;

/// <summary>Following a garden, and showing a flower to whoever gave its seed (docs/spec/phase-4.md, M28 and M29a; ADR 0048).</summary>
public sealed partial class ApiTests
{
    // 9A, G13 and G14.
    [Fact]
    public async Task NewsComeOnceTheOwnerHasSeenThemAndEndWithTheGarden()
    {
        var garden = await OpenSomeGardenAsync();
        var (ben, _) = await VisitorAsync();
        var (cleo, _) = await VisitorAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await ben.PutAsync($"/api/gardens/{Guid.NewGuid()}/follow", null, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _page.PutAsync($"/api/gardens/{garden}/follow", null, Token)).StatusCode); // one's own
        Assert.False(await IsFollowedAsync());
        await PlantAsync("annual-02", 1, Spot.Greenhouse);
        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => FollowAsync(ben))); // at the same moment
        Assert.True(await IsFollowedAsync());
        Assert.Matches("^Guest \\d+ follows your garden$", Assert.Single(await TitlesAsync(_page, "garden_followed")));

        // In flower, and nobody hears of it before its owner has had it on the screen.
        JsonNode shown;
        while ((string)(shown = await GetAsync("/api/garden"))["plants"]![0]!["stage"]! != "flowering")
        {
            Assert.True(_clock.Now < Morning.AddDays(60));
            _clock.Now += TimeSpan.FromHours(12);
            await PostAsync("/api/garden/care", new { action = "water", requestId = Guid.NewGuid() });
            await PostAsync("/api/garden/care", new { action = "feed", requestId = Guid.NewGuid() });
        }

        await CheckAsync();
        Assert.Empty(await TitlesAsync(ben, "garden_news"));
        await _page.PostAsJsonAsync("/api/garden/seen", new { worldTime = (DateTimeOffset)shown["environment"]!["worldTime"]! }, Token);
        await CheckAsync();
        await CheckAsync();
        var news = Assert.Single(await ReadAsync(ben, "garden_news"));
        Assert.Equal(($"News from Ada {_gardener}'s garden", "In flower for the first time: White button."), ((string)news["title"]!, (string)news["body"]!));

        // Once a day, so a variety that is named now is told tomorrow. Who begins to follow after the flower hears only of that.
        await FollowAsync(cleo);
        _clock.Now += TimeSpan.FromMinutes(1);
        await NameAsync("Lantern", 1);
        await CheckAsync();
        Assert.Single(await ReadAsync(ben, "garden_news"));
        Assert.Equal("A new variety: Lantern.", (string)Assert.Single(await ReadAsync(cleo, "garden_news"))["body"]!);
        _clock.Now += TimeSpan.FromDays(1);
        await CheckAsync();
        Assert.Equal("A new variety: Lantern.", (string)(await ReadAsync(ben, "garden_news"))[0]["body"]!);
        Assert.Single(await ReadAsync(cleo, "garden_news"));

        // Cleo stops, and the garden is closed and opened again. Following it anew isn't told again.
        for (var i = 0; i < 2; i++)
        {
            Assert.Equal(HttpStatusCode.NoContent, (await cleo.DeleteAsync($"/api/gardens/{garden}/follow", Token)).StatusCode);
        }

        await OpenGardenAsync(false);
        _clock.Now += TimeSpan.FromDays(1);
        await OpenGardenAsync(true);
        Assert.False(await IsFollowedAsync());
        await NameAsync("Ember", 2);
        await CheckAsync();
        Assert.Equal((2, 1), ((await ReadAsync(ben, "garden_news")).Count, (await ReadAsync(cleo, "garden_news")).Count));
        await FollowAsync(ben);
        Assert.True(await IsFollowedAsync());
        Assert.Equal(2, (await TitlesAsync(_page, "garden_followed")).Count); // Ben's and Cleo's first
        _clock.Now += TimeSpan.FromDays(1);
        await CheckAsync();
        Assert.Equal(2, (await ReadAsync(ben, "garden_news")).Count);

        async Task CheckAsync() => await _program.Services.GetRequiredService<NewsWatch>().CheckAsync(Token);

        async Task FollowAsync(HttpClient page) => Assert.Equal(HttpStatusCode.NoContent, (await page.PutAsync($"/api/gardens/{garden}/follow", null, Token)).StatusCode);

        async Task<bool> IsFollowedAsync() =>
            (bool)(await ApiTests.ReadAsync(await ben.GetAsync("/api/gardens", Token))).AsArray().Single(each => (Guid)each!["id"]! == garden)!["isFollowed"]!;

        async Task NameAsync(string name, int look) => await database.RowsAsync(
            "INSERT dbo.variety (gardener_id, name, looks, named_at) VALUES (@id, @name, CONCAT('{\"look\":', @look, '}'), @now);",
            ("@id", _gardener), ("@name", name), ("@look", look), ("@now", _clock.Now));

        static async Task<List<JsonNode>> ReadAsync(HttpClient page, string kind) => await NoticesAsync(page, kind);

        static async Task<List<string>> TitlesAsync(HttpClient page, string kind) => [.. (await NoticesAsync(page, kind)).Select(notice => (string)notice["title"]!)];
    }

    // 7B.
    [Fact]
    public async Task AFlowerFromAGiftIsShownToTheGiverOnce()
    {
        var keeper = await OpenSomeGardenAsync();
        var (ben, benId) = await VisitorAsync();
        await ben.PutAsJsonAsync("/api/gifts/taking", new { isOn = true }, Token);
        var (pod, white, _) = await BreedAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await _page.PostAsJsonAsync("/api/gifts", new { to = benId, pod, requestId = Guid.NewGuid() }, Token)).StatusCode);
        var gift = (Guid)(await ReadAsync(await ben.GetAsync("/api/gifts", Token)))[0]!["gift"]!["id"]!;
        var plant = (Guid)(await ReadAsync(await ben.PostAsJsonAsync("/api/garden", new { gift, name = "My own name" }, Token)))["plant"]!["id"]!;
        await database.RowsAsync("UPDATE dbo.plant SET genome_id = (SELECT genome_id FROM dbo.founder WHERE code = 'annual-02'), random_seed = 1 WHERE public_id = @plant;", ("@plant", plant));
        Assert.Null((await LookAsync())["canShowTo"]);
        Assert.Equal(HttpStatusCode.Conflict, await ShowAsync(ben, plant));
        Assert.Equal(HttpStatusCode.Conflict, await ShowAsync(_page, white)); // no gift
        Assert.Equal(HttpStatusCode.NotFound, await ShowAsync(_page, plant));

        while ((string)(await LookAsync())["stage"]! != "flowering")
        {
            Assert.True(_clock.Now < Morning.AddDays(90));
            _clock.Now += TimeSpan.FromHours(12);
            await ben.PostAsJsonAsync("/api/garden/care", new { action = "water", requestId = Guid.NewGuid() }, Token);
            await ben.PostAsJsonAsync("/api/garden/care", new { action = "feed", requestId = Guid.NewGuid() }, Token);
        }

        Assert.Equal($"Ada {_gardener}", (string)(await LookAsync())["canShowTo"]!);
        Assert.Equal($"Ada {_gardener}", (string)(await ReadAsync(await ben.GetAsync($"/api/plants/{plant}", Token)))["canShowTo"]!);
        Assert.Empty(await NoticesAsync(_page, "flower_shown")); // nobody tells the giver that it could be shown
        Assert.All(await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => ShowAsync(ben, plant))), answer => Assert.Equal(HttpStatusCode.NoContent, answer));
        Assert.Null((await LookAsync())["canShowTo"]);

        // The giver sees the flower, and neither what the plant is called nor anything else of a garden that is closed.
        var notice = Assert.Single(await NoticesAsync(_page, "flower_shown"));
        Assert.Matches("^Guest \\d+ shows you a flower from your seed$", (string)notice["title"]!);
        Assert.DoesNotContain("My own name", notice.ToJsonString());
        Assert.Null(notice["plantId"]);
        Assert.Equal(plant, (Guid)notice["flower"]!["id"]!);
        Assert.True((double)notice["flower"]!["looks"]!["flowers"]!["opened"]! > 0);
        Assert.Equal(HttpStatusCode.NotFound, (await _page.GetAsync($"/api/plants/{plant}", Token)).StatusCode);

        await ben.PutAsync($"/api/gardens/{keeper}/follow", null, Token);
        ContractSamples.Check("following",
            ("gardens", "OpenGarden[]", "The open gardens, of which one is followed.",
                new JsonArray(Anonymous((await ReadAsync(await ben.GetAsync("/api/gardens", Token))).AsArray().Single(each => (Guid)each!["id"]! == keeper)!))),
            ("shown", "Notice", "The notice with a flower from a seed that one gave.", Anonymous(notice)),
            ("followed", "Notice", "The notice that somebody follows one's garden.", Anonymous(Assert.Single(await NoticesAsync(_page, "garden_followed")))));

        async Task<JsonNode> LookAsync() => (await ReadAsync(await ben.GetAsync("/api/garden", Token)))["plants"]![0]!;

        static async Task<HttpStatusCode> ShowAsync(HttpClient page, Guid plant) => (await page.PostAsync($"/api/plants/{plant}/show", null, Token)).StatusCode;

        static JsonNode Anonymous(JsonNode answer) => JsonNode.Parse(NumberedName().Replace(answer.ToJsonString(), "$1"))!;
    }

    private static async Task<List<JsonNode>> NoticesAsync(HttpClient page, string kind) =>
        [.. (await ReadAsync(await page.GetAsync("/api/notices", Token)))["notices"]!.AsArray().Where(notice => (string)notice!["kind"]! == kind).Select(notice => notice!)];
}
