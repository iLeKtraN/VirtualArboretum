using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using VirtualArboretum.Plant.Core.Tests.Genetics;
using VirtualArboretum.Tests.Shared;

namespace VirtualArboretum.Api.Tests;

/// <summary>The program as the page uses it, over HTTP and with a real database. Each test has its own gardener.</summary>
public sealed class ApiTests(TestDatabase database) : IAsyncLifetime
{
    private const string Password = "correct horse battery";
    private static readonly DateTimeOffset Morning = new(2027, 3, 14, 8, 20, 0, TimeSpan.Zero);
    private static readonly string PasswordHash = SignIn.Hash(Password);

    private readonly TestClock _clock = new(Morning);
    private WebApplicationFactory<Program> _program = null!;
    private HttpClient _page = null!;

    public async ValueTask InitializeAsync()
    {
        _program = Start(PasswordHash);
        _page = Open(_program);
        _program.Services.GetRequiredService<Gardener>().Id = await database.AddGardenerAsync();
    }

    public async ValueTask DisposeAsync() => await _program.DisposeAsync();

    [Theory]
    [InlineData("GET", "/api/plant")]
    [InlineData("POST", "/api/plant")]
    [InlineData("POST", "/api/plant/care")]
    [InlineData("GET", "/api/plants")]
    [InlineData("GET", "/api/plants/7b1a3c1e-0000-4000-8000-000000000000")]
    [InlineData("GET", "/api/seeds")]
    public async Task NothingIsShownWithoutSigningIn(string method, string path)
    {
        var answer = await _page.SendAsync(new HttpRequestMessage(new HttpMethod(method), path) { Content = JsonContent.Create(new { }) }, Token);
        Assert.Equal(HttpStatusCode.Unauthorized, answer.StatusCode);
    }

    [Fact]
    public async Task ThePasswordSignsInAndSigningOutEndsIt()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(_page, "wrong")).StatusCode);

        var answer = await SignInAsync(_page, Password);
        Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode);
        var cookie = Assert.Single(answer.Headers.GetValues("Set-Cookie"));
        Assert.All(["httponly", "secure", "samesite=strict", "expires="], part => Assert.Contains(part, cookie));
        Assert.Equal(HttpStatusCode.OK, (await _page.GetAsync("/api/plant", Token)).StatusCode);

        await _page.DeleteAsync("/api/session", Token);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _page.GetAsync("/api/plant", Token)).StatusCode);
    }

    [Fact]
    public async Task GuessingIsSlowedDown()
    {
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(_page, $"guess {i}")).StatusCode);
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, (await SignInAsync(_page, Password)).StatusCode);
    }

    [Fact]
    public async Task ANewPasswordSignsEveryDeviceOut()
    {
        var cookie = (await SignInAsync(_page, Password)).Headers.GetValues("Set-Cookie").Single().Split(';')[0];

        // The same keys, so only the password differs.
        await using var restarted = Start(SignIn.Hash("another password"));
        await using var unchanged = Start(PasswordHash);
        Assert.Equal(HttpStatusCode.Unauthorized, await LookAsync(restarted));
        Assert.Equal(HttpStatusCode.OK, await LookAsync(unchanged));

        async Task<HttpStatusCode> LookAsync(WebApplicationFactory<Program> program)
        {
            var page = program.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = Address, HandleCookies = false });
            page.DefaultRequestHeaders.Add("Cookie", cookie);
            return (await page.GetAsync("/api/seeds", Token)).StatusCode;
        }
    }

    [Fact]
    public async Task ASeedIsPlantedAndLookedAfter()
    {
        await SignInAsync(_page, Password);
        Assert.Null((await GetAsync("/api/plant"))["plant"]);
        Assert.Contains((await GetAsync("/api/seeds")).AsArray(), seed => (string)seed!["code"]! == "annual-01");

        var plant = (await PostAsync("/api/plant", new { seed = "annual-01" }))["plant"]!;
        Assert.Equal(("seed", "healthy", "2027-03-14T09:00:00+00:00"), ((string)plant["stage"]!, (string)plant["condition"]!, (string)plant["plantedAt"]!));
        Assert.Equal(HttpStatusCode.Conflict, (await _page.PostAsJsonAsync("/api/plant", new { seed = "annual-01" }, Token)).StatusCode);

        // Three days on it is thirsty, and says so.
        _clock.Now = Morning.AddDays(3);
        plant = (await GetAsync("/api/plant"))["plant"]!;
        Assert.Equal(["dry"], Troubles(plant));
        Assert.True((bool)plant["water"]!["isNeededNow"]!);
        Assert.Null(plant["water"]!["neededAt"]);

        var request = Guid.NewGuid();
        var answer = await PostAsync("/api/plant/care", new { action = "water", requestId = request });
        Assert.Equal("recorded", (string)answer["outcome"]!);
        Assert.Empty(Troubles(answer["plant"]!));
        Assert.InRange((double)answer["plant"]!["water"]!["level"]!, 0.98, 1);
        Assert.InRange((DateTimeOffset)answer["plant"]!["water"]!["neededAt"]!, Morning.AddDays(5), Morning.AddDays(6));
        Assert.Equal("already_recorded", (string)(await PostAsync("/api/plant/care", new { action = "water", requestId = request }))["outcome"]!);

        // Twenty minutes later the meter has moved, though nothing more is saved until the hour.
        var before = (double)answer["plant"]!["water"]!["level"]!;
        _clock.Now += TimeSpan.FromMinutes(20);
        plant = (await GetAsync("/api/plant"))["plant"]!;
        Assert.True((double)plant["water"]!["level"]! < before);
        Assert.Equal(_clock.Now, (DateTimeOffset)plant["seenAt"]!);
    }

    [Fact]
    public async Task ADeadPlantStaysUntilTheNextSeed()
    {
        await SignInAsync(_page, Password);
        var first = (await PostAsync("/api/plant", new { seed = "annual-01" }))["plant"]!["id"]!.GetValue<Guid>();
        _clock.Now += TimeSpan.FromDays(1);
        await PostAsync("/api/plant/care", new { action = "prune_damage", requestId = Guid.NewGuid() });
        _clock.Now += TimeSpan.FromDays(20);

        var plant = (await GetAsync("/api/plant"))["plant"]!;
        Assert.Equal(("dead", "neglect"), ((string)plant["condition"]!, (string)plant["causeOfDeath"]!));
        Assert.Empty(Troubles(plant));
        Assert.Null(plant["water"]!["neededAt"]);
        Assert.Equal("plant_is_dead", (string)(await PostAsync("/api/plant/care", new { action = "water", requestId = Guid.NewGuid() }))["outcome"]!);

        var second = (await PostAsync("/api/plant", new { seed = "annual-01" }))["plant"]!["id"]!.GetValue<Guid>();
        Assert.NotEqual(first, second);
        var past = Assert.Single((await GetAsync("/api/plants")).AsArray())!;
        Assert.Equal((first, "neglect"), (past["id"]!.GetValue<Guid>(), (string)past["causeOfDeath"]!));

        var history = (await GetAsync($"/api/plants/{first}"))["history"]!.AsArray();
        Assert.Equal(("died", "neglect"), ((string)history[0]!["kind"]!, (string)history[0]!["detail"]!["cause"]!));
        Assert.Equal("prune_damage", (string)Assert.Single(history, line => (string)line!["kind"]! == "care")!["care"]!);
    }

    [Fact]
    public async Task APlantCanHaveAName()
    {
        await SignInAsync(_page, Password);
        var plant = (await PostAsync("/api/plant", new { seed = "annual-01", name = "  Zoë 🌱 " }))["plant"]!;
        Assert.Equal("Zoë 🌱", (string)plant["name"]!);

        var path = $"/api/plants/{(string)plant["id"]!}";
        Assert.Equal(HttpStatusCode.NoContent, await RenameAsync(path, "Rosa"));
        Assert.Equal("Rosa", (string)(await GetAsync(path))["plant"]!["name"]!);
        Assert.Equal(HttpStatusCode.BadRequest, await RenameAsync(path, new string('a', 41)));
        Assert.Equal(HttpStatusCode.BadRequest, await RenameAsync(path, "two\nlines"));
        Assert.Equal("Rosa", (string)(await GetAsync("/api/plant"))["plant"]!["name"]!);
        Assert.Equal(HttpStatusCode.NoContent, await RenameAsync(path, " "));
        Assert.Null((await GetAsync("/api/plant"))["plant"]!["name"]);

        // Somebody else's plant can't be named.
        _program.Services.GetRequiredService<Gardener>().Id = await database.AddGardenerAsync();
        Assert.Equal(HttpStatusCode.NotFound, await RenameAsync(path, "Mine"));

        async Task<HttpStatusCode> RenameAsync(string plantPath, string name) =>
            (await _page.PutAsJsonAsync($"{plantPath}/name", new { name }, Token)).StatusCode;
    }

    [Fact]
    public async Task WhatIsHiddenIsNotSent()
    {
        await database.AddFounderAsync("api-touch", TestGenetics.FounderWith("TCH=T"));
        await SignInAsync(_page, Password);
        Assert.DoesNotContain("Hidden", (await GetAsync("/api/seeds")).ToJsonString()); // in the founder's description
        await PostAsync("/api/plant", new { seed = "api-touch" });
        _clock.Now += TimeSpan.FromDays(1.5);

        var text = (await GetAsync("/api/plant")).ToJsonString();
        Assert.All(["TCH", "stress\"", "genome", "random", "average", "next_event", "sport"], word => Assert.DoesNotContain(word, text));

        // Found by touching it, and named from then on.
        await PostAsync("/api/plant/care", new { action = "touch", requestId = Guid.NewGuid() });
        _clock.Now += TimeSpan.FromHours(1);
        var plant = (await GetAsync("/api/plant"))["plant"]!;
        Assert.Equal("Touch-closing leaves", (string)Assert.Single(plant["discoveries"]!.AsArray())!["name"]!);
        var history = (await GetAsync($"/api/plants/{(string)plant["id"]!}"))["history"]!.AsArray();
        Assert.Contains(history, line => (string?)line!["detail"]!["trait_name"] == "Touch-closing leaves");
    }

    [Theory]
    [InlineData("""{"action":"water"}""")]
    [InlineData("""{"requestId":"7b1a3c1e-0000-4000-8000-000000000000"}""")]
    [InlineData("""{"action":"sing","requestId":"7b1a3c1e-0000-4000-8000-000000000000"}""")]
    [InlineData("""{"action":0,"requestId":"7b1a3c1e-0000-4000-8000-000000000000"}""")]
    public async Task AnIncompleteRequestIsRefused(string body)
    {
        await SignInAsync(_page, Password);
        var answer = await _page.PostAsync("/api/plant/care", new StringContent(body, System.Text.Encoding.UTF8, "application/json"), Token);
        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
    }

    [Fact]
    public async Task WhatDoesNotExistIsSaidPlainly()
    {
        await SignInAsync(_page, Password);
        Assert.Equal(HttpStatusCode.NotFound, (await _page.GetAsync($"/api/plants/{Guid.NewGuid()}", Token)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _page.PostAsJsonAsync("/api/plant", new { seed = "no-such" }, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await _page.PostAsJsonAsync("/api/plant/care", new { action = "water", requestId = Guid.NewGuid() }, Token)).StatusCode);
    }

    private static readonly Uri Address = new("https://localhost");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static IEnumerable<string> Troubles(JsonNode plant) => plant["troubles"]!.AsArray().Select(trouble => (string)trouble!);

    private static HttpClient Open(WebApplicationFactory<Program> program) =>
        program.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = Address });

    private static Task<HttpResponseMessage> SignInAsync(HttpClient page, string password) =>
        page.PostAsJsonAsync("/api/session", new { password }, Token);

    private WebApplicationFactory<Program> Start(string passwordHash)
    {
        var connectionString = database.ConnectionString;
        return new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Production");
            host.UseSetting("ConnectionStrings:VirtualArboretum", connectionString);
            host.UseSetting("Gardener:PasswordHash", passwordHash);
            host.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(_clock));
        });
    }

    private async Task<JsonNode> GetAsync(string path) => await ReadAsync(await _page.GetAsync(path, Token));

    private async Task<JsonNode> PostAsync(string path, object body) => await ReadAsync(await _page.PostAsJsonAsync(path, body, Token));

    private static async Task<JsonNode> ReadAsync(HttpResponseMessage answer)
    {
        var text = await answer.Content.ReadAsStringAsync(Token);
        Assert.True(answer.IsSuccessStatusCode, $"{answer.StatusCode}: {text}");
        return JsonNode.Parse(text)!;
    }
}
