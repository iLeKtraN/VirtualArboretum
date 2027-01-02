using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualArboretum.Environment.Fixed;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Environment.World.Tests;
using VirtualArboretum.Persistence.SqlServer;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Tests.Genetics;
using VirtualArboretum.Tests.Shared;

namespace VirtualArboretum.Api.Tests;

/// <summary>The program as the page uses it, over HTTP and with a real database. Each test has its own gardener.</summary>
public sealed partial class ApiTests(TestDatabase database) : IAsyncLifetime
{
    private const string Password = "correct horse battery";
    private static readonly DateTimeOffset Morning = new(2027, 3, 14, 8, 20, 0, TimeSpan.Zero);
    private static readonly string PasswordHash = SignIn.Hash(Password);

    private static readonly (string PublicKey, string PrivateKey) PushKeys = PushSettings.MakeKeys();

    private readonly TestClock _clock = new(Morning);
    private readonly StandInPushService _pushService = new();
    private StandInWeather _weather = null!;
    private WebApplicationFactory<Program> _program = null!;
    private HttpClient _page = null!;
    private long _gardener;

    public async ValueTask InitializeAsync()
    {
        _weather = new StandInWeather(() => _clock.Now) { IsDown = true };
        _program = Start(PasswordHash).WithWebHostBuilder(host => host.UseSetting("Host:IsBehindProxy", "true"));
        _page = Open(_program);
        _gardener = await BecomeKeeperAsync();
    }

    public async ValueTask DisposeAsync() => await _program.DisposeAsync();

    [Theory]
    [InlineData("GET", "/api/garden")]
    [InlineData("POST", "/api/garden")]
    [InlineData("POST", "/api/garden/care")]
    [InlineData("GET", "/api/garden/7b1a3c1e-0000-4000-8000-000000000000")]
    [InlineData("DELETE", "/api/garden/7b1a3c1e-0000-4000-8000-000000000000")]
    [InlineData("POST", "/api/garden/7b1a3c1e-0000-4000-8000-000000000000/care")]
    [InlineData("POST", "/api/garden/7b1a3c1e-0000-4000-8000-000000000000/place")]
    [InlineData("POST", "/api/garden/7b1a3c1e-0000-4000-8000-000000000000/pollen")]
    [InlineData("POST", "/api/garden/7b1a3c1e-0000-4000-8000-000000000000/pods/7b1a3c1e-0000-4000-8000-000000000001/seeds")]
    [InlineData("GET", "/api/gardens")]
    [InlineData("POST", "/api/account/leave")]
    [InlineData("GET", "/api/gardens/7b1a3c1e-0000-4000-8000-000000000000")]
    [InlineData("GET", "/api/garden/as-visitor")]
    [InlineData("GET", "/api/garden/open")]
    [InlineData("PUT", "/api/garden/open")]
    [InlineData("POST", "/api/garden/seen")]
    [InlineData("GET", "/api/seeds/bred")]
    [InlineData("PUT", "/api/crosses/7b1a3c1e-0000-4000-8000-000000000000/name")]
    [InlineData("POST", "/api/kinds/seen")]
    [InlineData("GET", "/api/park")]
    [InlineData("POST", "/api/park/beds/1/water")]
    [InlineData("POST", "/api/park/pods/7b1a3c1e-0000-4000-8000-000000000000/take")]
    [InlineData("GET", "/api/parks")]
    [InlineData("GET", "/api/parks/8328d5fffffffff")]
    [InlineData("GET", "/api/parks/8328d5fffffffff/journal")]
    [InlineData("POST", "/api/parks/8328d5fffffffff/beds/1/water")]
    [InlineData("PUT", "/api/here")]
    [InlineData("PUT", "/api/park/name")]
    [InlineData("GET", "/api/gifts")]
    [InlineData("POST", "/api/gifts")]
    [InlineData("GET", "/api/gifts/taking")]
    [InlineData("PUT", "/api/gifts/taking")]
    [InlineData("GET", "/api/gifts/people")]
    [InlineData("POST", "/api/seeds/let-go")]
    [InlineData("PUT", "/api/gardens/7b1a3c1e-0000-4000-8000-000000000000/follow")]
    [InlineData("DELETE", "/api/gardens/7b1a3c1e-0000-4000-8000-000000000000/follow")]
    [InlineData("POST", "/api/plants/7b1a3c1e-0000-4000-8000-000000000000/show")]
    [InlineData("GET", "/api/herbarium")]
    [InlineData("GET", "/api/place")]
    [InlineData("PUT", "/api/place")]
    [InlineData("GET", "/api/region")]
    [InlineData("GET", "/api/region/wild")]
    [InlineData("POST", "/api/region/wild/1/take")]
    [InlineData("GET", "/api/seeds/found")]
    [InlineData("GET", "/api/region/sighting")]
    [InlineData("PUT", "/api/region/sighting/note")]
    [InlineData("GET", "/api/sightings")]
    [InlineData("PATCH", "/api/sightings/7b1a3c1e-0000-4000-8000-000000000000")]
    [InlineData("DELETE", "/api/sightings/7b1a3c1e-0000-4000-8000-000000000000")]
    [InlineData("GET", "/api/plants")]
    [InlineData("GET", "/api/plants/7b1a3c1e-0000-4000-8000-000000000000")]
    [InlineData("GET", "/api/seeds")]
    [InlineData("POST", "/api/seeds/annual-04/take")]
    [InlineData("GET", "/api/plants/7b1a3c1e-0000-4000-8000-000000000000/replay")]
    [InlineData("PUT", "/api/plants/7b1a3c1e-0000-4000-8000-000000000000/notes/7b1a3c1e-0000-4000-8000-000000000001")]
    [InlineData("PATCH", "/api/plants/7b1a3c1e-0000-4000-8000-000000000000/notes/7b1a3c1e-0000-4000-8000-000000000001")]
    [InlineData("DELETE", "/api/plants/7b1a3c1e-0000-4000-8000-000000000000/notes/7b1a3c1e-0000-4000-8000-000000000001")]
    [InlineData("GET", "/api/plants/7b1a3c1e-0000-4000-8000-000000000000/guess-help")]
    [InlineData("POST", "/api/plants/7b1a3c1e-0000-4000-8000-000000000000/guesses")]
    [InlineData("GET", "/api/notices")]
    [InlineData("POST", "/api/notices/read")]
    [InlineData("DELETE", "/api/notices/7b1a3c1e-0000-4000-8000-000000000000")]
    [InlineData("GET", "/api/notices/settings")]
    [InlineData("PUT", "/api/notices/settings")]
    [InlineData("GET", "/api/push")]
    [InlineData("POST", "/api/push/devices")]
    [InlineData("DELETE", "/api/push/devices/1")]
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
        Assert.Equal(HttpStatusCode.OK, (await _page.GetAsync("/api/garden", Token)).StatusCode);

        await _page.DeleteAsync("/api/session", Token);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _page.GetAsync("/api/garden", Token)).StatusCode);
    }

    [Fact]
    public async Task ThePageIsServedToAnyoneAndAllowsNothingFromElsewhere()
    {
        var folder = Directory.CreateTempSubdirectory("arboretum-page");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(folder.FullName, "index.html"), "<title>Arboretum</title>", Token);
            await File.WriteAllTextAsync(Path.Combine(folder.CreateSubdirectory("assets").FullName, "page-1a2b.js"), "", Token);
            await using var program = Start(PasswordHash).WithWebHostBuilder(host => host.UseWebRoot(folder.FullName));
            var page = Open(program);

            var shell = await page.GetAsync("/", Token);
            Assert.Contains("Arboretum", await shell.Content.ReadAsStringAsync(Token));
            Assert.Equal("no-cache", shell.Headers.CacheControl!.ToString());
            Assert.Contains("default-src 'self'", shell.Headers.GetValues("Content-Security-Policy").Single());
            Assert.Contains("immutable", (await page.GetAsync("/assets/page-1a2b.js", Token)).Headers.CacheControl!.ToString());

            var refused = await page.GetAsync("/api/garden", Token);
            Assert.Equal((HttpStatusCode.Unauthorized, "no-store"), (refused.StatusCode, refused.Headers.CacheControl!.ToString()));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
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
    public async Task BehindAProxyEachVisitorHasTheirOwnTries()
    {
        await using var program = Start(PasswordHash).WithWebHostBuilder(host => host.UseSetting("Host:IsBehindProxy", "true"));
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, await TryAsync($"10.0.0.{i}, 100.64.0.1", "guess", $"Nobody {i}")); // only the last address counts
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, await TryAsync("100.64.0.1", Password));
        Assert.Equal(HttpStatusCode.NoContent, await TryAsync("100.64.0.2", Password));

        async Task<HttpStatusCode> TryAsync(string address, string password, string? name = null)
        {
            var page = Open(program);
            page.DefaultRequestHeaders.Add("X-Forwarded-For", address);
            return (await SignInAsync(page, password, name)).StatusCode;
        }
    }

    [Fact]
    public async Task AnUpdateSignsNobodyOut()
    {
        var folder = Directory.CreateTempSubdirectory("arboretum-keys");
        try
        {
            await using var before = StartWithKeys();
            var cookie = (await SignInAsync(Open(before), Password)).Headers.GetValues("Set-Cookie").Single().Split(';')[0];
            Assert.NotEmpty(folder.GetFiles("key-*.xml"));

            await using var after = StartWithKeys();
            var page = Open(after);
            page.DefaultRequestHeaders.Add("Cookie", cookie);
            Assert.Equal(HttpStatusCode.OK, (await page.GetAsync("/api/seeds", Token)).StatusCode);
        }
        finally
        {
            folder.Delete(recursive: true);
        }

        WebApplicationFactory<Program> StartWithKeys() =>
            Start(PasswordHash).WithWebHostBuilder(host => host.UseSetting("Host:KeysFolder", folder.FullName));
    }

    [Fact]
    public async Task HealthSaysOneWordToAnyone()
    {
        var answer = await _page.GetAsync("/health", Token);
        Assert.Equal((HttpStatusCode.OK, "Healthy"), (answer.StatusCode, await answer.Content.ReadAsStringAsync(Token)));
    }

    [Fact]
    public async Task ANewPasswordSignsEveryOtherDeviceOut()
    {
        var phone = Open(_program);
        await SignInAsync(_page, Password);
        await SignInAsync(phone, Password);

        Assert.Equal(HttpStatusCode.Forbidden, await ChangeAsync("wrong", "a longer password"));
        Assert.Equal(HttpStatusCode.BadRequest, await ChangeAsync(Password, "short"));
        Assert.Equal(HttpStatusCode.NoContent, await ChangeAsync(Password, "a longer password"));
        Assert.Equal(HttpStatusCode.OK, (await _page.GetAsync("/api/seeds", Token)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await phone.GetAsync("/api/seeds", Token)).StatusCode);

        // The setting made the account once and is no longer read.
        await using var restarted = Start(PasswordHash);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(Open(restarted), Password)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await SignInAsync(Open(restarted), "a longer password")).StatusCode);

        // A lost one is replaced at the computer.
        var accounts = _program.Services.GetRequiredService<AccountStore>();
        Assert.Equal(0, await PasswordTool.ReplaceAsync(accounts, new StringReader("found it again"), TextWriter.Null));
        Assert.Equal(HttpStatusCode.Unauthorized, (await _page.GetAsync("/api/seeds", Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await SignInAsync(Open(restarted), "found it again")).StatusCode);

        async Task<HttpStatusCode> ChangeAsync(string password, string newPassword) =>
            (await _page.PutAsJsonAsync("/api/account/password", new { password, newPassword }, Token)).StatusCode;
    }

    [Fact]
    public async Task ASeedIsPlantedAndLookedAfter()
    {
        await SignInAsync(_page, Password);
        Assert.Null(await LookAsync());
        var packet = (await GetAsync("/api/seeds")).AsArray().Single(seed => (string)seed!["code"]! == "annual-01")!["packet"]!;
        Assert.Equal(("red", 65), ((string)packet["looks"]!["plant"]!["flowerColour"]!, (double)packet["looks"]!["heightCm"]!));

        var plant = (await PostAsync("/api/garden", new { seed = "annual-01" }))["plant"]!;
        Assert.Equal(("seed", "healthy", "2027-03-14T09:00:00+00:00"), ((string)plant["stage"]!, (string)plant["condition"]!, (string)plant["plantedAt"]!));
        Assert.Equal(("greenhouse", 1), ((string)plant["spot"]!, (int)plant["number"]!));

        // Three days on it is thirsty, and says so.
        _clock.Now = Morning.AddDays(3);
        plant = (await LookAsync())!;
        Assert.Equal(["dry"], Troubles(plant));
        var droop = (double)plant["looks"]!["droop"]!;
        Assert.True((bool)plant["water"]!["isNeededNow"]!);
        Assert.Null(plant["water"]!["neededAt"]);

        var request = Guid.NewGuid();
        var answer = await CareAsync(new { action = "water", requestId = request });
        Assert.Equal("recorded", (string)answer["outcome"]!);
        Assert.Empty(Troubles(answer["plant"]!));
        Assert.InRange((double)answer["plant"]!["looks"]!["droop"]!, 0.001, droop - 0.001); // the leaves lift at once
        Assert.InRange((double)answer["plant"]!["water"]!["level"]!, 0.98, 1);
        Assert.InRange((DateTimeOffset)answer["plant"]!["water"]!["neededAt"]!, Morning.AddDays(5), Morning.AddDays(6));
        Assert.Equal("already_recorded", (string)(await CareAsync(new { action = "water", requestId = request }))["outcome"]!);

        // Twenty minutes later the meter has moved, though nothing more is saved until the hour.
        var before = (double)answer["plant"]!["water"]!["level"]!;
        _clock.Now += TimeSpan.FromMinutes(20);
        plant = (await LookAsync())!;
        Assert.True((double)plant["water"]!["level"]! < before);
        Assert.Equal(_clock.Now, (DateTimeOffset)plant["seenAt"]!);
    }

    [Fact]
    public async Task APlaceOpensTheOutdoors()
    {
        await SignInAsync(_page, Password);
        Assert.Null((await GetAsync("/api/place"))["place"]);
        Assert.Equal(HttpStatusCode.Conflict, (await _page.PostAsJsonAsync("/api/garden", new { seed = "annual-01", spot = "outdoors" }, Token)).StatusCode);

        // Coordinates are no place, and a new hexagon needs the climate service, which is off here.
        foreach (var (hexagon, status) in new[] { ("47.6,-122.3", HttpStatusCode.BadRequest), ("8428d47ffffffff", HttpStatusCode.FailedDependency) })
        {
            Assert.Equal(status, (await _page.PutAsJsonAsync("/api/place", new { hexagon }, Token)).StatusCode);
        }

        Assert.Null((await GetAsync("/api/place"))["place"]);

        // One whose climate is known doesn't.
        var (oslo, climate) = Places.Oslo;
        await new PlaceStore(database.ConnectionString).AddClimateAsync(oslo, climate, Token);
        var place = (await ReadAsync(await _page.PutAsJsonAsync("/api/place", new { hexagon = oslo.Code }, Token)))["place"]!;
        Assert.Equal((oslo.Code, false, 12), ((string)place["hexagon"]!, (bool)place["isGrowingSeason"]!, place["months"]!.AsArray().Count));
        Assert.StartsWith("2027-05-", (string)place["seasonStarts"]!, StringComparison.Ordinal);
        Assert.Equal(-5, (double)place["months"]![0]!["nightTemperature"]!);

        // A seed out of season rests, until it is moved.
        var plant = (await PostAsync("/api/garden", new { seed = "annual-01", spot = "outdoors" }))["plant"]!;
        Assert.Equal(("outdoors", (string)place["seasonStarts"]!), ((string)plant["spot"]!, (string)plant["rest"]!["until"]!));
        Assert.Equal("plant_is_resting", (string)(await CareAsync(new { action = "water", requestId = Guid.NewGuid() }))["outcome"]!);
        plant = (await MoveAsync(new { spot = "greenhouse" }))["plant"]!;
        Assert.Equal("greenhouse", (string)plant["spot"]!);
        Assert.Null(plant["rest"]);

        // Two days on it has sprouted, and goes out again.
        _clock.Now = new DateTimeOffset(2027, 3, 16, 8, 0, 0, TimeSpan.Zero);
        plant = (await MoveAsync(new { spot = "outdoors" }))["plant"]!;
        Assert.Equal("seedling", (string)plant["stage"]!);
        var isCold = Troubles(plant).Contains("too_cold");
        Assert.Equal(Places.Oslo.Outdoors().Sample(_clock.Now).IsFreezing, isCold);
        Assert.Equal(isCold, plant["frostAt"] is not null && (DateTimeOffset)plant["frostAt"]! <= _clock.Now);

        var id = (string)plant["id"]!;
        var kinds = (await GetAsync($"/api/plants/{id}"))["history"]!.AsArray().Select(line => (string)line!["kind"]!).ToList();
        Assert.Contains("moved", kinds);
        Assert.True((bool)(await GetAsync($"/api/plants/{id}/replay"))["isExact"]!);
        Assert.Equal(HttpStatusCode.BadRequest, (await _page.PostAsJsonAsync($"/api/garden/{id}/place", new { spot = "windowsill" }, Token)).StatusCode);
    }

    // M1 to M3 of Phase 4; X1 and X8 of ADR 0046.
    [Fact]
    public async Task APlaceHasARegionWithParks()
    {
        await SignInAsync(_page, Password);
        Assert.Null((await GetAsync("/api/region"))["region"]); // no place, no region

        // Oslo's isn't open yet.
        var oslo = await LiveInAsync(Places.Oslo);
        Assert.Equal((false, 0), ((bool)oslo["isOpen"]!, oslo["parks"]!.AsArray().Count));
        Assert.Null(oslo["name"]);
        Assert.Null(oslo["nextWeekAt"]);

        // Sunday evening in Seattle is Monday in UTC, and still the old week.
        _clock.Now = new DateTimeOffset(2027, 3, 22, 6, 59, 0, TimeSpan.Zero);
        var seattle = await LiveInAsync(Places.Seattle);
        Assert.Equal((true, "Seattle", "2027-03-15"), ((bool)seattle["isOpen"]!, (string)seattle["name"]!, (string)seattle["weekStarted"]!));
        Assert.Equal(new DateTimeOffset(2027, 3, 22, 7, 0, 0, TimeSpan.Zero), (DateTimeOffset)seattle["nextWeekAt"]!);
        Assert.Contains(seattle["parks"]!.AsArray(), park => (string)park!["type"]! == "theme_park");
        ContractSamples.Check("region",
            ("open", "Region", "A region with its parks.", seattle),
            ("notOpen", "Region", "A region that hasn't been opened yet.", oslo));

        _clock.Now += TimeSpan.FromMinutes(1);
        Assert.Equal("2027-03-22", (string)(await GetAsync("/api/region"))["region"]!["weekStarted"]!);

        async Task<JsonNode> LiveInAsync((Hexagon Hexagon, Climate Climate) place)
        {
            await new PlaceStore(database.ConnectionString).AddClimateAsync(place.Hexagon, place.Climate, Token);
            await ReadAsync(await _page.PutAsJsonAsync("/api/place", new { hexagon = place.Hexagon.Code }, Token));
            return (await GetAsync("/api/region"))["region"]!;
        }
    }

    // M4 to M10 of Phase 4; X2 to X4 of ADR 0046. FindStore's own tests go further.
    [Fact]
    public async Task ASeedIsFoundInTheWildAndSown()
    {
        await SignInAsync(_page, Password);
        Assert.Null((await GetAsync("/api/region/wild"))["wild"]);
        Assert.Equal(HttpStatusCode.Conflict, (await _page.PostAsJsonAsync("/api/region/wild/1/take", new { week = "2027-03-08" }, Token)).StatusCode);

        await new PlaceStore(database.ConnectionString).AddClimateAsync(Places.Seattle.Place, Places.Seattle.Climate, Token);
        await ReadAsync(await _page.PutAsJsonAsync("/api/place", new { hexagon = Places.Seattle.Place.Code }, Token));
        var wild = (await GetAsync("/api/region/wild"))["wild"]!;
        Assert.Equal(("2027-03-08", 3), ((string)wild["weekStarted"]!, (int)wild["findsLeft"]!));
        var plants = wild["plants"]!.AsArray();
        var parks = (await GetAsync("/api/region"))["region"]!["parks"]!.AsArray().Select(park => (string)park!["id"]!).ToHashSet();
        Assert.Equal(parks, plants.Select(plant => (string?)plant!["park"]).OfType<string>().ToHashSet());

        // Nothing tells more than the eye sees.
        Assert.Equal(["broughtFrom", "dna", "isCross", "isFromPark", "isTaken", "kind", "looks", "number", "park", "state"], plants[0]!.AsObject().Select(field => field.Key).Order());

        var chosen = plants.First(plant => (string)plant!["state"]! == "flowers" && plant["park"] is not null)!;
        var take = $"/api/region/wild/{(int)chosen["number"]!}/take";
        Assert.Equal(HttpStatusCode.Conflict, (await _page.PostAsJsonAsync(take, new { week = "2027-03-01" }, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _page.PostAsJsonAsync("/api/region/wild/99/take", new { week = "2027-03-08" }, Token)).StatusCode);
        var drawer = await PostAsync(take, new { week = "2027-03-08" });
        Assert.Equal(drawer.ToJsonString(), (await GetAsync("/api/seeds/found")).ToJsonString());
        Assert.Equal(["found", "id", "isCross", "kind"], Assert.Single(drawer.AsArray())!.AsObject().Select(field => field.Key).Order());

        wild = (await GetAsync("/api/region/wild"))["wild"]!;
        Assert.Equal(2, (int)wild["findsLeft"]!);

        // The sample has one plant for each thing that they do, and the one that was taken.
        var few = wild["plants"]!.AsArray().Where(plant => (bool)plant!["isTaken"]!)
            .Concat(wild["plants"]!.AsArray().GroupBy(plant => (string)plant!["state"]!).Select(state => state.First(plant => !(bool)plant!["isTaken"]!)))
            .OrderBy(plant => (int)plant!["number"]!).Select(plant => plant!.DeepClone()).ToArray();
        wild["plants"] = new JsonArray(few);

        var find = (string)drawer[0]!["id"]!;
        Assert.Equal(HttpStatusCode.BadRequest, (await _page.PostAsJsonAsync("/api/garden", new { find, seed = "annual-01" }, Token)).StatusCode);
        var id = (string)(await PostAsync("/api/garden", new { find }))["plant"]!["id"]!;
        Assert.Equal(HttpStatusCode.Conflict, (await _page.PostAsJsonAsync("/api/garden", new { find }, Token)).StatusCode);
        Assert.Empty((await GetAsync("/api/seeds/found")).AsArray());

        // Its flowers are a surprise, as those of a seed from a pod.
        Assert.Null((await GetAsync($"/api/garden/{id}"))["plant"]!["looks"]!["plant"]!["flowerColour"]);
        var journal = await GetAsync($"/api/plants/{id}");
        Assert.Equal("Seattle", (string)journal["plant"]!["found"]!["region"]!);
        Assert.Null(journal["origin"]);
        ContractSamples.Check("wild",
            ("week", "Wild", "What grows wild this week. The real answer has 24 to 36 plants; here is one for each thing that they do, and one whose seed was taken.", wild),
            ("finds", "Find[]", "The seeds from the wild in the drawer, which is also the answer to taking one.", drawer),
            ("journal", "Journal", "The journal of a plant that was sown from a find, just after.", journal));
    }

    // M44 of Phase 4: from the middle of March on a bird brings a seed each week.
    [Fact]
    public async Task ABirdBringsASeedFromAnotherZone()
    {
        // A hexagon of its own, because the weather that is saved there stays for the other tests.
        var middle = Region.Of(Places.Seattle.Place).Middle;
        await SignInAsync(_page, Password);
        await SetPlaceAsync(_page, (Region.HexagonAt(middle.Latitude - 0.2, middle.Longitude), Places.Seattle.Climate));
        Assert.DoesNotContain((await GetAsync("/api/region/wild"))["wild"]!["plants"]!.AsArray(), plant => plant!["broughtFrom"] is not null);
        _clock.Now += TimeSpan.FromDays(7);
        var bird = Assert.Single((await GetAsync("/api/region/wild"))["wild"]!["plants"]!.AsArray(), plant => plant!["broughtFrom"] is not null)!;
        var from = (string)bird["broughtFrom"]!;
        var birds = await PostAsync($"/api/region/wild/{(int)bird["number"]!}/take", new { week = "2027-03-15" });
        Assert.Equal(("Seattle", from), ((string)birds[0]!["found"]!["region"]!, (string)birds[0]!["found"]!["broughtFrom"]!));
        var grown = (string)(await PostAsync("/api/garden", new { find = (string)birds[0]!["id"]! }))["plant"]!["id"]!;
        Assert.Equal(from, (string)(await GetAsync($"/api/plants/{grown}"))["plant"]!["found"]!["broughtFrom"]!);
        ContractSamples.Check("birds",
            ("plant", "WildPlant", "A wild plant whose seed a bird brought from another zone.", bird.DeepClone()),
            ("finds", "Find[]", "A seed of it in the drawer.", birds));
    }

    // M9 of Phase 4.
    [Fact]
    public async Task ASightingIsSeenToldOnceAndNoted()
    {
        await SignInAsync(_page, Password);
        await _page.PostAsJsonAsync("/api/push/devices", new { subscription = _pushService.Subscription }, Token);
        object[] rules = [new { channel = "web_push", category = "wild", kind = (string?)null, minLevel = "info", isEnabled = true }];
        Assert.Equal(HttpStatusCode.NoContent, (await _page.PutAsJsonAsync("/api/notices/settings", new { rules }, Token)).StatusCode);
        var watch = _program.Services.GetRequiredService<SightingWatch>();
        await watch.CheckAsync(Token);
        Assert.Null((await GetAsync("/api/region/sighting"))["sighting"]);
        Assert.Equal(HttpStatusCode.Conflict, (await _page.PutAsJsonAsync("/api/region/sighting/note", new { }, Token)).StatusCode);

        // Day by day through the spring, until it is there.
        await new PlaceStore(database.ConnectionString).AddClimateAsync(Places.Seattle.Place, Places.Seattle.Climate, Token);
        await ReadAsync(await _page.PutAsJsonAsync("/api/place", new { hexagon = Places.Seattle.Place.Code }, Token));
        JsonNode? seen = null;
        for (var day = 0; seen is null; day++)
        {
            Assert.True(day < 80);
            _clock.Now += TimeSpan.FromDays(1);
            await SignInAsync(_page, Password);
            await watch.CheckAsync(Token);
            seen = (await GetAsync("/api/region/sighting"))["sighting"];
        }

        Assert.Equal(("lantern_meadow", "Spring lantern", false, 12), ((string)seen["code"]!, (string)seen["kind"]!["name"]!, (bool)seen["isNoted"]!, seen["plants"]!.AsArray().Count));
        var (from, until) = ((DateTimeOffset)seen["startedAt"]!, (DateTimeOffset)seen["endsAt"]!);
        Assert.Equal(TimeSpan.FromDays(14), until - from);
        Assert.True(from <= _clock.Now && _clock.Now < from.AddDays(1)); // told on its first day

        // Told once, in the list, and never on a device, whatever the gardener chose.
        _clock.Now += TimeSpan.FromDays(3);
        await watch.CheckAsync(Token);
        var notice = Assert.Single((await GetAsync("/api/notices"))["notices"]!.AsArray())!;
        Assert.Equal(("sighting", "A meadow of Spring lantern"), ((string)notice["kind"]!, (string)notice["title"]!));
        Assert.StartsWith($"A whole meadow has come into flower at once. You can see it at {(string)seen["park"]!["name"]!} until ", (string)notice["body"]!, StringComparison.Ordinal);
        await Sender.SendDueAsync(Token);
        Assert.Empty(_pushService.Messages);

        // Noted without words, and then with some.
        Assert.Equal(HttpStatusCode.NoContent, (await _page.PutAsJsonAsync("/api/region/sighting/note", new { }, Token)).StatusCode);
        Assert.Null(Assert.Single((await GetAsync("/api/sightings")).AsArray())!["text"]);
        Assert.Equal(HttpStatusCode.NoContent, (await _page.PutAsJsonAsync("/api/region/sighting/note", new { text = "Yellow as far as I could see." }, Token)).StatusCode);
        var noted = await GetAsync("/api/sightings");
        var note = Assert.Single(noted.AsArray())!;
        Assert.Equal(("Seattle", "Yellow as far as I could see."), ((string)note["region"]!, (string)note["text"]!));
        seen = (await GetAsync("/api/region/sighting"))["sighting"]!;
        Assert.True((bool)seen["isNoted"]!);
        seen["plants"] = new JsonArray([.. seen["plants"]!.AsArray().Take(2).Select(plant => plant!.DeepClone())]);
        ContractSamples.Check("sighting",
            ("sighting", "Sighting", "Something to see for two weeks. The real answer has all 12 plants of the meadow.", seen),
            ("noted", "SightingNote[]", "The sightings in the gardener's journal.", noted));

        // It is over, and the note stays, until the gardener takes it out.
        _clock.Now = until;
        await SignInAsync(_page, Password);
        Assert.Null((await GetAsync("/api/region/sighting"))["sighting"]);
        var path = $"/api/sightings/{(string)note["id"]!}";
        Assert.Equal(HttpStatusCode.BadRequest, (await _page.PatchAsJsonAsync(path, new { text = new string('a', 1001) }, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _page.PatchAsJsonAsync(path, new { text = "" }, Token)).StatusCode);
        Assert.Null((await GetAsync("/api/sightings"))[0]!["text"]);
        Assert.Equal(HttpStatusCode.NoContent, (await _page.DeleteAsync(path, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _page.DeleteAsync(path, Token)).StatusCode);
        Assert.Empty((await GetAsync("/api/sightings")).AsArray());
    }

    // F1, F5, F6, F8 and F11 over HTTP. PlantStore's own tests go further.
    [Fact]
    public async Task AGardenHasTwelvePlaces()
    {
        await SignInAsync(_page, Password);
        for (var number = 1; number <= 4; number++)
        {
            await PostAsync("/api/garden", new { seed = number % 2 == 0 ? "annual-01" : "annual-02", name = $"Plant {number}" });
        }

        Assert.Equal(HttpStatusCode.Conflict, (await _page.PostAsJsonAsync("/api/garden", new { seed = "annual-01" }, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await _page.PostAsJsonAsync("/api/garden", new { seed = "annual-01", number = 5 }, Token)).StatusCode);

        _clock.Now += TimeSpan.FromDays(3);
        var request = Guid.NewGuid();
        Assert.Equal(4, (int)(await PostAsync("/api/garden/care", new { action = "water", requestId = request }))["plants"]!);
        Assert.Equal(4, (int)(await PostAsync("/api/garden/care", new { action = "water", requestId = request }))["plants"]!);
        Assert.Equal(0, (int)(await PostAsync("/api/garden/care", new { action = "water", requestId = Guid.NewGuid() }))["plants"]!);
        Assert.Equal(HttpStatusCode.BadRequest, (await _page.PostAsJsonAsync("/api/garden/care", new { action = "touch", requestId = request }, Token)).StatusCode);

        var garden = await GetAsync("/api/garden");
        Assert.False((bool)garden["hasPlace"]!);
        var plants = garden["plants"]!.AsArray();
        Assert.Equal([1, 2, 3, 4], plants.Select(plant => (int)plant!["number"]!));
        Assert.All(plants, plant => Assert.InRange((double)plant!["water"]!["level"]!, 0.98, 1));

        await MoveAsync(new { spot = "greenhouse", number = 3 });
        Assert.Equal(["Plant 3", "Plant 2", "Plant 1", "Plant 4"], (await GetAsync("/api/garden"))["plants"]!.AsArray().Select(plant => (string)plant!["name"]!));

        var taken = (string)(await LookAsync())!["id"]!;
        Assert.Equal(HttpStatusCode.NoContent, (await _page.DeleteAsync($"/api/garden/{taken}", Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _page.GetAsync($"/api/garden/{taken}", Token)).StatusCode);
        var journal = await GetAsync($"/api/plants/{taken}");
        Assert.Equal("taken_out", (string)journal["history"]![0]!["kind"]!);
        Assert.Equal((false, true), ((bool)journal["plant"]!["isInGarden"]!, journal["plant"]!["takenOutAt"] is not null));

        // The one taken out counts too: White button is only known from Plant 1 and Plant 3.
        var herbarium = (await GetAsync("/api/herbarium")).AsArray();
        Assert.Equal(["First annual", "White button"], herbarium.Where(mount => (string)mount!["group"]! == "kind").Select(mount => (string)mount!["name"]!).Order());
        Assert.DoesNotContain(herbarium, mount => (string)mount!["group"]! == "flower_colour"); // no flower has opened
    }

    // R25 to R30. In March, for a gardener without a place, spring is on.
    [Fact]
    public async Task ASeasonalSeedIsTakenKeptAndPlanted()
    {
        await SignInAsync(_page, Password);
        var watch = ActivatorUtilities.CreateInstance<ShelfWatch>(_program.Services);
        await watch.CheckAsync(Token);
        await watch.CheckAsync(Token);
        var notice = Assert.Single((await GetAsync("/api/notices"))["notices"]!.AsArray())!;
        Assert.Equal(("new_seed", "Spring lantern is on the seed shelf"), ((string)notice["kind"]!, (string)notice["title"]!));
        Assert.Null(notice["plantId"]);

        var spring = await SeedAsync("annual-04");
        Assert.Equal(("spring", "Horanthus vernalis", true, "2027-05-31", false, 0), Summary(spring));
        Assert.Equal("2027-06-01", (string)(await SeedAsync("annual-05"))["comesOn"]!);
        var common = await SeedAsync("annual-01");
        Assert.Null(common["season"]);
        Assert.True((bool)common["isOnShelf"]!);

        // Only from the drawer, only in its season, and only one.
        Assert.Equal(HttpStatusCode.Conflict, await StatusAsync("/api/garden", new { seed = "annual-04" }));
        Assert.Equal(HttpStatusCode.Conflict, await StatusAsync("/api/seeds/annual-05/take", new { }));
        Assert.Equal(HttpStatusCode.Conflict, await StatusAsync("/api/seeds/annual-01/take", new { }));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync("/api/seeds/annual-99/take", new { }));
        Assert.Equal(HttpStatusCode.OK, await StatusAsync("/api/seeds/annual-04/take", new { }));
        Assert.Equal(HttpStatusCode.OK, await StatusAsync("/api/seeds/annual-04/take", new { }));
        Assert.Equal(("spring", "Horanthus vernalis", true, "2027-05-31", true, 1), Summary(await SeedAsync("annual-04")));

        // It keeps, and is planted out of season.
        _clock.Now = Morning.AddMonths(7);
        await SignInAsync(_page, Password);
        spring = await SeedAsync("annual-04");
        Assert.Equal((false, "2028-03-01", 1), ((bool)spring["isOnShelf"]!, (string)spring["comesOn"]!, (int)spring["inDrawer"]!));
        var plant = (await PostAsync("/api/garden", new { seed = "annual-04" }))["plant"]!;
        Assert.Equal(("Spring lantern", "Horanthus vernalis"), ((string)plant["kind"]!["name"]!, (string)plant["kind"]!["latinName"]!));
        Assert.Equal(0, (int)(await SeedAsync("annual-04"))["inDrawer"]!);

        async Task<JsonNode> SeedAsync(string code) => (await GetAsync("/api/seeds")).AsArray().Single(seed => (string)seed!["code"]! == code)!;
        async Task<HttpStatusCode> StatusAsync(string path, object body) => (await _page.PostAsJsonAsync(path, body, Token)).StatusCode;
        static (string, string, bool, string, bool, int) Summary(JsonNode seed) => (
            (string)seed["season"]!, (string)seed["latinName"]!, (bool)seed["isOnShelf"]!, (string)seed["leavesAfter"]!, (bool)seed["isTaken"]!, (int)seed["inDrawer"]!);
    }

    // F30 to F33: planted as a sapling in spring, it goes to sleep in the cold that was there before it came.
    [Fact]
    public async Task ASaplingIsPlantedInSpringAndSleepsInTheCold()
    {
        await SignInAsync(_page, Password);
        var offer = (await GetAsync("/api/seeds")).AsArray().Single(seed => (string)seed!["code"]! == "shrub-01")!;
        Assert.Equal(("shrub-01", "Hibernanthus candidus", true, "2027-05-31"),
            ((string)offer["code"]!, (string)offer["latinName"]!, (bool)offer["isOnShelf"]!, (string)offer["sapling"]!["leavesAfter"]!));
        Assert.Equal(HttpStatusCode.BadRequest, await PlantAsync("annual-01"));

        var (seattle, climate) = Places.Seattle;
        await new PlaceStore(database.ConnectionString).AddClimateAsync(seattle, climate, Token);
        (_weather.IsDown, _weather.Temperature) = (false, 4);
        await _page.PutAsJsonAsync("/api/place", new { hexagon = seattle.Code }, Token);
        var plant = (await PostAsync("/api/garden", new { seed = "shrub-01", sapling = true }))["plant"]!;
        Assert.Equal(("vegetative", 1, false), ((string)plant["stage"]!, (int)plant["flowering"]!, (bool)plant["winter"]!["isAsleep"]!));
        Assert.Null(plant["winter"]!["sleepsOn"]); // in the greenhouse
        var journal = await GetAsync($"/api/plants/{(string)plant["id"]!}");
        Assert.Equal(["first_flower", "greatest_height"], journal["questions"]!.AsArray().Select(kind => (string)kind!));
        Assert.Equal("sapling", (string)journal["history"]!.AsArray()[^1]!["detail"]!["start"]!);

        await PostAsync($"/api/garden/{(string)plant["id"]!}/place", new { spot = "outdoors" });
        Assert.Contains("past_days=1", _weather.Asked[^1].Query); // ten days and more
        _clock.Now += TimeSpan.FromHours(2);
        plant = (await GetAsync($"/api/garden/{(string)plant["id"]!}"))["plant"]!;
        Assert.Equal(("dormant", true, 0), ((string)plant["condition"]!, (bool)plant["winter"]!["isAsleep"]!, plant["troubles"]!.AsArray().Count));
        Assert.StartsWith("2027-04", (string)plant["winter"]!["wakesOn"]!);
        Assert.False((bool)plant["water"]!["isNeededNow"]!);

        _clock.Now = Morning.AddMonths(4);
        await SignInAsync(_page, Password);
        Assert.Equal(HttpStatusCode.Conflict, await PlantAsync("shrub-01"));

        async Task<HttpStatusCode> PlantAsync(string seed) => (await _page.PostAsJsonAsync("/api/garden", new { seed, sapling = true }, Token)).StatusCode;
    }

    // F35: a life of years is sent in about as many pictures as an annual's, with every change of stage and sleep to the hour.
    [Fact]
    public void ALongLifeIsSentInFewerPictures()
    {
        var plantedAt = new DateTimeOffset(2027, 4, 1, 9, 0, 0, TimeSpan.Zero);
        var life = new PlantLife(TestShrub.Founder, 1, plantedAt, TestDatabase.Rules, TestDatabase.Rules, 9, PlantStart.Sapling);
        var care = Enumerable.Range(0, 3 * 73).Select(turn => new CareEvent(plantedAt.AddDays(turn * 5), turn % 4 == 0 ? CareAction.Feed : CareAction.Water)).ToList();
        var moments = life.Replay(plantedAt.AddYears(3), care, new ColdWinters()).Moments;
        var sent = PlantRequests.Thin(moments).ToList();

        Assert.InRange(sent.Count, 1000, 2200);
        Assert.Equal((moments[0], moments[^1]), (sent[0], sent[^1]));
        Assert.Equal(moments.TakeLast(240), sent.TakeLast(240));
        Assert.Equal(Changes(moments), Changes(sent));
        Assert.True(Changes(sent).Count > 10);
        Assert.Equal(moments.Take(1500), PlantRequests.Thin([.. moments.Take(1500)])); // an annual's length

        static List<DateTimeOffset> Changes(IReadOnlyList<PlantMoment> all) => [.. all.Zip(all.Skip(1))
            .Where(pair => pair.First.Stage != pair.Second.Stage || pair.First.Looks.Bush!.IsAsleep != pair.Second.Looks.Bush!.IsAsleep).Select(pair => pair.Second.At)];
    }

    private sealed class ColdWinters : IEnvironment
    {
        private readonly FixedEnvironment _greenhouse = new();

        public EnvironmentSnapshot Sample(DateTimeOffset worldTime) =>
            _greenhouse.Sample(worldTime) with { TenDayTemperature = worldTime.Month is > 3 and < 11 ? 15 : 2 };
    }

    // R19 and R21: asked for when needed and then every 6 hours, and the plant lives on when there is no answer.
    [Fact]
    public async Task TheWeatherOutdoorsIsReal()
    {
        await SignInAsync(_page, Password);
        var watch = _program.Services.GetRequiredService<WeatherWatch>();
        var (phoenix, climate) = Places.Phoenix;
        await new PlaceStore(database.ConnectionString).AddClimateAsync(phoenix, climate, Token);
        _weather.IsDown = false;
        await _page.PutAsJsonAsync("/api/place", new { hexagon = phoenix.Code }, Token);
        var plant = (await PostAsync("/api/garden", new { seed = "annual-01" }))["plant"]!;
        Assert.Null(plant["weather"]);
        var world = (await GetAsync("/api/garden"))["environment"]!; // with nothing outdoors yet
        Assert.Equal((phoenix.Code, 8.4, true), ((string)world["hexagon"]!, (double)world["outdoors"]!["weather"]!["temperature"]!, (bool)world["outdoors"]!["weather"]!["isReal"]!));
        Assert.Equal((false, true), ((bool)world["outdoors"]!["isDaylight"]!, (bool)world["greenhouse"]!["isDaylight"]!)); // 1:20 in Phoenix, 8:20 in UTC
        Assert.Equal(180, (double)world["greenhouse"]!["ceilingCm"]!);
        Assert.Equal(_clock.Now, (DateTimeOffset)world["worldTime"]!);

        // Only for the eye (ADR 0042).
        var sky = world["outdoors"]!["sky"]!;
        Assert.Equal((0.7, 0.65, 3.2, 225, 7.5, 24140), ((double)sky["cloudCover"]!, (double)sky["cloudCoverHigh"]!, (double)sky["windMetresPerSecond"]!, (double)sky["windFromDegrees"]!, (double)sky["gustMetresPerSecond"]!, (double)sky["visibilityMetres"]!));
        Assert.Equal("America/Phoenix", (string)world["outdoors"]!["timeZone"]!);

        plant = (await MoveAsync(new { spot = "outdoors" }))["plant"]!;
        Assert.Equal((8.4, 0, true), ((double)plant["weather"]!["temperature"]!, (double)plant["weather"]!["rainMillimetres"]!, (bool)plant["weather"]!["isReal"]!));
        Assert.Single(_weather.Asked);

        _clock.Now += TimeSpan.FromHours(5);
        Assert.True(await watch.RefreshAsync(Token));
        Assert.Single(_weather.Asked);
        Assert.Equal(1, _weather.AskedForTimeZones); // once for good

        // Down from here on: asked again every 10 minutes at most, and the last forecast goes on counting.
        (_weather.IsDown, _weather.Temperature) = (true, 12);
        _clock.Now += TimeSpan.FromHours(2);
        Assert.False(await watch.RefreshAsync(Token));
        _clock.Now += TimeSpan.FromMinutes(5);
        Assert.False(await watch.RefreshAsync(Token));
        Assert.Equal(2, _weather.Asked.Count);
        Assert.Equal(8.4, (double)(await LookAsync())!["weather"]!["temperature"]!);

        _weather.IsDown = false;
        _clock.Now += TimeSpan.FromMinutes(5);
        Assert.True(await watch.RefreshAsync(Token));
        Assert.Equal(12, (double)(await LookAsync())!["weather"]!["temperature"]!);
    }

    [Fact]
    public async Task WithoutTheWeatherServiceTheSkyIsUnknown()
    {
        await SignInAsync(_page, Password);
        var watch = _program.Services.GetRequiredService<WeatherWatch>();
        var (oslo, climate) = Places.Oslo;
        await new PlaceStore(database.ConnectionString).AddClimateAsync(oslo, climate, Token);
        await _page.PutAsJsonAsync("/api/place", new { hexagon = oslo.Code }, Token);
        var outdoors = await OutdoorsAsync();
        Assert.False((bool)outdoors["weather"]!["isReal"]!);
        Assert.True(outdoors.ContainsKey("sky") && outdoors.ContainsKey("timeZone"));
        Assert.Equal((null, null), (outdoors["sky"], outdoors["timeZone"]));

        // An odd time zone holds up nothing, and is asked for again after an hour.
        (_weather.IsDown, _weather.TimeZone) = (false, "Not a zone");
        _clock.Now += TimeSpan.FromMinutes(10);
        Assert.True(await watch.RefreshAsync(Token));
        outdoors = await OutdoorsAsync();
        Assert.NotNull(outdoors["sky"]);
        Assert.Null(outdoors["timeZone"]);

        _weather.TimeZone = "Europe/Oslo";
        _clock.Now += TimeSpan.FromMinutes(59);
        Assert.True(await watch.RefreshAsync(Token));
        Assert.Null((await OutdoorsAsync())["timeZone"]);
        _clock.Now += TimeSpan.FromMinutes(1);
        Assert.True(await watch.RefreshAsync(Token));
        Assert.Equal("Europe/Oslo", (string)(await OutdoorsAsync())["timeZone"]!);

        async Task<JsonObject> OutdoorsAsync() => (await GetAsync("/api/garden"))["environment"]!["outdoors"]!.AsObject();
    }

    [Fact]
    public async Task ADeadPlantStaysUntilItIsCleared()
    {
        await SignInAsync(_page, Password);
        var first = (await PostAsync("/api/garden", new { seed = "annual-01" }))["plant"]!["id"]!.GetValue<Guid>();
        _clock.Now += TimeSpan.FromDays(1);
        await CareAsync(new { action = "prune_damage", requestId = Guid.NewGuid() });
        _clock.Now += TimeSpan.FromDays(20);

        var plant = (await LookAsync())!;
        Assert.Equal(("dead", "neglect"), ((string)plant["condition"]!, (string)plant["causeOfDeath"]!));
        Assert.Empty(Troubles(plant));
        Assert.Null(plant["water"]!["neededAt"]);
        Assert.Equal("plant_is_dead", (string)(await CareAsync(new { action = "water", requestId = Guid.NewGuid() }))["outcome"]!);

        Assert.Empty((await GetAsync("/api/plants")).AsArray());
        Assert.Equal(HttpStatusCode.Conflict, (await _page.PostAsJsonAsync("/api/garden", new { seed = "annual-01", number = 1 }, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _page.DeleteAsync($"/api/garden/{first}", Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _page.DeleteAsync($"/api/garden/{first}", Token)).StatusCode);
        Assert.Equal(1, (int)(await PostAsync("/api/garden", new { seed = "annual-01", number = 1 }))["plant"]!["number"]!);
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
        var plant = (await PostAsync("/api/garden", new { seed = "annual-01", name = "  Zoë 🌱 " }))["plant"]!;
        Assert.Equal("Zoë 🌱", (string)plant["name"]!);

        var path = $"/api/plants/{(string)plant["id"]!}";
        Assert.Equal(HttpStatusCode.NoContent, await RenameAsync(path, "Rosa"));
        Assert.Equal("Rosa", (string)(await GetAsync(path))["plant"]!["name"]!);
        Assert.Equal(HttpStatusCode.BadRequest, await RenameAsync(path, new string('a', 41)));
        Assert.Equal(HttpStatusCode.BadRequest, await RenameAsync(path, "two\nlines"));
        Assert.Equal("Rosa", (string)(await LookAsync())!["name"]!);
        Assert.Equal(HttpStatusCode.NoContent, await RenameAsync(path, " "));
        Assert.Null((await LookAsync())!["name"]);

        // Somebody else's plant can't be named.
        await BecomeSomebodyElseAsync();
        Assert.Equal(HttpStatusCode.NotFound, await RenameAsync(path, "Mine"));

        async Task<HttpStatusCode> RenameAsync(string plantPath, string name) =>
            (await _page.PutAsJsonAsync($"{plantPath}/name", new { name }, Token)).StatusCode;
    }

    [Fact]
    public async Task TheGardenerKeepsNotes()
    {
        await SignInAsync(_page, Password);
        var plant = $"/api/plants/{(string)(await PostAsync("/api/garden", new { seed = "annual-01" }))["plant"]!["id"]!}";
        var (first, second) = ($"{plant}/notes/{Guid.NewGuid()}", $"{plant}/notes/{Guid.NewGuid()}");
        Assert.Empty(await ReadAsync());

        Assert.Equal(HttpStatusCode.NoContent, await SendAsync(HttpMethod.Put, first, " Sown by the window.\r\nLet's see 🌱 "));
        var writtenAt = _clock.Now;
        _clock.Now += TimeSpan.FromMinutes(5);
        Assert.Equal(HttpStatusCode.NoContent, await SendAsync(HttpMethod.Put, first, "Sown by the window.")); // the first answer got lost
        Assert.Equal([("Sown by the window.", writtenAt, null)], await ReadAsync());

        // Also after it has died.
        _clock.Now += TimeSpan.FromDays(20);
        Assert.Equal(HttpStatusCode.NoContent, await SendAsync(HttpMethod.Put, second, "I forgot it.\nNext time!"));
        Assert.Equal(HttpStatusCode.NoContent, await SendAsync(HttpMethod.Patch, first, "Sown in the shade."));
        Assert.Equal([("I forgot it.\nNext time!", _clock.Now, null), ("Sown in the shade.", writtenAt, _clock.Now)], await ReadAsync());

        foreach (var wrong in new[] { "", " \n ", new string('a', 1001), "bell\a" })
        {
            Assert.Equal(HttpStatusCode.BadRequest, await SendAsync(HttpMethod.Put, $"{plant}/notes/{Guid.NewGuid()}", wrong));
            Assert.Equal(HttpStatusCode.BadRequest, await SendAsync(HttpMethod.Patch, first, wrong));
        }

        Assert.Equal(HttpStatusCode.NoContent, await SendAsync(HttpMethod.Patch, second, new string('a', 1000)));
        Assert.Equal(HttpStatusCode.NoContent, await SendAsync(HttpMethod.Delete, second, "-"));
        Assert.Equal(HttpStatusCode.NotFound, await SendAsync(HttpMethod.Delete, second, "-"));
        Assert.Equal(HttpStatusCode.NotFound, await SendAsync(HttpMethod.Patch, second, "Gone"));

        // Nobody else can read, change or add to them.
        await BecomeSomebodyElseAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await _page.GetAsync(plant, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, await SendAsync(HttpMethod.Put, first, "Mine"));
        Assert.Equal(HttpStatusCode.NotFound, await SendAsync(HttpMethod.Put, $"{plant}/notes/{Guid.NewGuid()}", "Mine"));
        Assert.Equal(HttpStatusCode.NotFound, await SendAsync(HttpMethod.Patch, first, "Mine"));
        Assert.Equal(HttpStatusCode.NotFound, await SendAsync(HttpMethod.Delete, first, "-"));
        await SignInAsync(_page, Password);
        Assert.Equal("Sown in the shade.", Assert.Single(await ReadAsync()).Text);

        async Task<HttpStatusCode> SendAsync(HttpMethod method, string path, string text) =>
            (await _page.SendAsync(new HttpRequestMessage(method, path) { Content = JsonContent.Create(new { text }) }, Token)).StatusCode;

        async Task<List<(string Text, DateTimeOffset WrittenAt, DateTimeOffset? EditedAt)>> ReadAsync() =>
            [.. (await GetAsync(plant))["notes"]!.AsArray().Select(note =>
                ((string)note!["text"]!, (DateTimeOffset)note["writtenAt"]!, (DateTimeOffset?)note["editedAt"]))];
    }

    [Fact]
    public async Task TheGardenerGuessesUntilTheFirstBuds()
    {
        await SignInAsync(_page, Password);
        var first = await PlantAsync("Clover");
        var day = DateOnly.FromDateTime(_clock.Now.UtcDateTime);

        var help = await GetAsync($"{first}/guess-help");
        Assert.InRange((double)help["lifeDays"]!, 15, 35);
        Assert.Equal((55, 75), ((int)help["growsToCm"]!["from"]!, (int)help["growsToCm"]!["to"]!));
        Assert.False(help.AsObject().ContainsKey("heightCm")); // the exact one (request 0012)
        Assert.Empty(help["earlier"]!.AsArray());

        foreach (var wrong in new object[]
        {
            new { kind = "first_flower" }, new { kind = "first_flower", number = 3 }, new { kind = "first_flower", date = day.AddDays(-2) },
            new { kind = "greatest_height", number = 0 }, new { kind = "days_lived", number = 1000 }, new { kind = "days_lived", date = day }, new { kind = "colour", number = 1 },
        })
        {
            Assert.Equal(HttpStatusCode.BadRequest, await GuessAsync(first, wrong));
        }

        Assert.Equal(HttpStatusCode.NoContent, await GuessAsync(first, new { kind = "days_lived", number = 24 }));
        Assert.Equal(HttpStatusCode.NoContent, await GuessAsync(first, new { kind = "first_flower", date = day.AddDays(16) }));
        Assert.Equal(HttpStatusCode.NoContent, await GuessAsync(first, new { kind = "first_flower", date = day.AddDays(16) })); // the first answer got lost
        Assert.Equal(HttpStatusCode.Conflict, await GuessAsync(first, new { kind = "first_flower", date = day.AddDays(17) }));
        var guesses = (await GetAsync(first))["guesses"]!.AsArray();
        Assert.Equal(["first_flower", "days_lived"], guesses.Select(guess => (string)guess!["kind"]!));
        Assert.Equal((day.AddDays(16).ToString("O"), 24), ((string)guesses[0]!["date"]!, (int)guesses[1]!["number"]!));

        // Left alone, it dies. Nobody has looked since, but the guess finds out.
        _clock.Now += TimeSpan.FromDays(20);
        Assert.Equal(HttpStatusCode.Conflict, await GuessAsync(first, new { kind = "greatest_height", number = 50 }));

        Assert.Equal(HttpStatusCode.NoContent, (await _page.DeleteAsync(first.Replace("plants", "garden", StringComparison.Ordinal), Token)).StatusCode);
        var second = await PlantAsync(null);
        var earlier = Assert.Single((await GetAsync($"{second}/guess-help"))["earlier"]!.AsArray())!;
        Assert.Equal(("Clover", null), ((string)earlier["name"]!, earlier["firstFlowerAt"]));
        Assert.True((double)earlier["greatestHeightCm"]! > 0);

        // Well kept, it can be guessed about until its buds form, about two weeks on.
        var closedAfter = 0;
        for (var hour = 0; closedAfter == 0 && hour < 24 * 20; hour += 12)
        {
            _clock.Now += TimeSpan.FromHours(12);
            var plant = (await LookAsync())!;
            foreach (var (meter, action) in new[] { ("water", "water"), ("food", "feed") })
            {
                if ((double)plant[meter]!["level"]! < 0.5)
                {
                    await CareAsync(new { action, requestId = Guid.NewGuid() });
                }
            }

            var hasBuds = (await GetAsync(second))["history"]!.AsArray().Any(line => (string?)line!["detail"]!["code"] == "buds_forming");
            Assert.Equal(hasBuds ? HttpStatusCode.Conflict : HttpStatusCode.NoContent, await GuessAsync(second, new { kind = hasBuds ? "days_lived" : "greatest_height", number = 70 }));
            closedAfter = hasBuds ? hour : 0;
        }

        Assert.InRange(closedAfter, 24 * 8, 24 * 19);

        // Nobody else can see or make them.
        await BecomeSomebodyElseAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await _page.GetAsync($"{second}/guess-help", Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, await GuessAsync(second, new { kind = "days_lived", number = 24 }));

        async Task<string> PlantAsync(string? name) =>
            $"/api/plants/{(string)(await PostAsync("/api/garden", new { seed = "annual-01", name }))["plant"]!["id"]!}";

        async Task<HttpStatusCode> GuessAsync(string plant, object guess) => (await _page.PostAsJsonAsync($"{plant}/guesses", guess, Token)).StatusCode;
    }

    [Fact]
    public async Task WhatIsHiddenIsNotSent()
    {
        await database.AddFounderAsync("api-touch", TestGenetics.FounderWith("TCH=T"));
        await SignInAsync(_page, Password);
        Assert.DoesNotContain("Hidden", (await GetAsync("/api/seeds")).ToJsonString()); // in the founder's description
        await _program.Services.GetRequiredService<PlantStore>().PlantFounderAsync( // not on the shelf, so not to be had from the page
            _gardener, "api-touch", 0, cancellationToken: Token);
        _clock.Now += TimeSpan.FromDays(1.5);

        var text = (await GetAsync("/api/garden")).ToJsonString();
        Assert.Contains("\"closingSpeed\":null", text);
        Assert.Contains("\"TCH\":null,\"TCHS\":null", text);
        Assert.All(["\"T\"", "HGT", "LONG", "CYC", "KIN", "SUN1", "stress\"", "genome", "random", "average", "next_event", "sport"], word => Assert.DoesNotContain(word, text));
        var herbarium = (await GetAsync("/api/herbarium")).ToJsonString();
        Assert.Contains("api-touch", herbarium);
        Assert.All(["TCH", "hidden_trait"], word => Assert.DoesNotContain(word, herbarium));

        // Found by touching it, and named from then on.
        await CareAsync(new { action = "touch", requestId = Guid.NewGuid() });
        _clock.Now += TimeSpan.FromHours(1);
        var plant = (await LookAsync())!;
        Assert.Equal("Touch-closing leaves", (string)Assert.Single(plant["discoveries"]!.AsArray())!["name"]!);
        var history = (await GetAsync($"/api/plants/{(string)plant["id"]!}"))["history"]!.AsArray();
        Assert.Contains(history, line => (string?)line!["detail"]!["trait_name"] == "Touch-closing leaves");
    }

    // docs/spec/phase-3.md, F14 to F24 and C7.
    [Fact]
    public async Task AnUnknownPlantGrowsFromABredSeed()
    {
        await SignInAsync(_page, Password);
        var amber = await PlantAsync("annual-03", "Bert", 1);
        await LiveUntilAsync(amber, plant => (string)plant["stage"]! == "vegetative");
        var white = await PlantAsync("annual-02", null, 101);
        Assert.Equal(HttpStatusCode.Conflict, await PollinateAsync(white, amber));
        await LiveUntilAsync(white, plant => (bool)plant["openFlowers"]!["plant"]!);
        await LiveUntilAsync(amber, plant => (bool)plant["openFlowers"]!["plant"]!);
        var pollen = new { from = amber, requestId = Guid.NewGuid() };
        var made = (await PostAsync($"/api/garden/{white}/pollen", pollen))["newCross"]!;
        Assert.Equal((string)made["id"]!, (string)(await PostAsync($"/api/garden/{white}/pollen", pollen))["newCross"]!["id"]!); // the first answer got lost
        Assert.Null((await PostAsync($"/api/garden/{white}/pollen", new { from = amber, requestId = Guid.NewGuid() }))["newCross"]);
        Assert.Equal(HttpStatusCode.NotFound, await PollinateAsync(white, Guid.NewGuid().ToString()));

        var plant = (await GetAsync($"/api/garden/{white}"))["plant"]!;
        var pod = plant["pods"]!.AsArray()[0]!;
        Assert.Equal((string)made["name"]!, (string)pod["seedsAre"]!);
        Assert.Equal(("Bert", false, "by_hand"), ((string)pod["pollen"]!["name"]!, (bool)pod["isOwnPollen"]!, (string)pod["way"]!));
        Assert.False((bool)plant["rejectsOwnPollen"]!);
        var seeds = $"/api/garden/{white}/pods/{(string)pod["id"]!}/seeds";
        Assert.Equal(HttpStatusCode.Conflict, await KeepAsync(1));
        await LiveUntilAsync(white, plant => plant["pods"]!.AsArray().Any(pod => (bool)pod!["isRipe"]!));
        Assert.Equal(HttpStatusCode.BadRequest, await KeepAsync());
        Assert.Equal(HttpStatusCode.BadRequest, await KeepAsync(4));
        Assert.Equal(HttpStatusCode.OK, await KeepAsync(2));

        var drawer = Assert.Single((await GetAsync("/api/seeds/bred")).AsArray())!;
        var kind = drawer["origin"]!["kind"]!;
        Assert.Equal((string)made["name"]!, (string)kind["name"]!);
        Assert.Null(kind["latinName"]);
        Assert.Equal(["White button", "Tall amber"], kind["cross"]!["parents"]!.AsArray().Select(parent => (string)parent!));
        Assert.All(["looks", "packet", "genome", "colour", "random"], word => Assert.DoesNotContain(word, drawer.ToJsonString(), StringComparison.OrdinalIgnoreCase));

        // Its name can be changed at any time.
        Assert.Equal(HttpStatusCode.NoContent, await NameAsync((string)made["id"]!, " Evening Lantern "));
        Assert.Equal("Evening Lantern", (string)(await GetAsync("/api/seeds/bred"))[0]!["origin"]!["kind"]!["name"]!);
        Assert.Equal(HttpStatusCode.Conflict, await NameAsync((string)made["id"]!, "Tall amber"));
        Assert.Equal(HttpStatusCode.BadRequest, await NameAsync((string)made["id"]!, new string('a', 41)));
        Assert.Equal(HttpStatusCode.NotFound, await NameAsync(Guid.NewGuid().ToString(), "Nobody"));
        Assert.Equal(HttpStatusCode.NoContent, await NameAsync((string)made["id"]!, ""));
        Assert.Equal((string)made["name"]!, (string)(await GetAsync("/api/seeds/bred"))[0]!["origin"]!["kind"]!["name"]!);

        // Until it has buds, what its flowers will be is told nowhere, and can be guessed.
        var child = (string)(await PostAsync("/api/garden", new { pod = (string)pod["id"]! }))["plant"]!["id"]!;
        Assert.Equal(HttpStatusCode.Conflict, (await _page.PostAsJsonAsync("/api/garden", new { pod = (string)pod["id"]! }, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _page.PostAsJsonAsync("/api/garden", new { pod = (string)pod["id"]!, seed = "annual-01" }, Token)).StatusCode);
        await LiveUntilAsync(child, plant => (string)plant["stage"]! == "vegetative");
        foreach (var path in new[] { $"/api/garden/{child}", $"/api/plants/{child}/replay" })
        {
            var text = (await GetAsync(path)).ToJsonString();
            Assert.Contains("\"flowerColour\":null", text);
            Assert.All(["\"white\"", "\"yellow\"", "\"red\"", "\"single\"", "\"double\""], word => Assert.DoesNotContain(word, text));
        }

        var unseen = (await GetAsync($"/api/garden/{child}"))["plant"]!["dna"]!["genes"]!.AsObject();
        Assert.All(["FLN", "FLZ", "PTN", "FLC", "FLD", "IRI", "IRII", "MNB"], gene => Assert.True(unseen.ContainsKey(gene) && unseen[gene] is null));
        Assert.NotNull(unseen["LEN"]);

        // Its family shows its parents in flower, and that it hasn't flowered itself. One plant makes no line.
        var family = await GetAsync($"/api/plants/{child}/family");
        Assert.Equal([amber, white, child], family["plants"]!.AsArray().Select(relative => (string)relative!["plant"]!["id"]!));
        Assert.NotNull(family["plants"]![0]!["looks"]);
        Assert.Null(family["plants"]![2]!["looks"]);
        Assert.Equal((white, "Bert"), ((string)family["plants"]![2]!["parents"]!["seed"]!["id"]!, (string)family["plants"]![2]!["parents"]!["pollen"]!["name"]!));
        Assert.All(["genome", "random", "SLF"], word => Assert.DoesNotContain(word, family.ToJsonString()));
        Assert.Equal(HttpStatusCode.NotFound, (await _page.GetAsync(new Uri($"/api/plants/{Guid.NewGuid()}/family", UriKind.Relative), Token)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, await NameLineAsync(child, "Too Soon"));
        Assert.Equal(HttpStatusCode.BadRequest, await NameLineAsync(child, " "));
        Assert.Equal(HttpStatusCode.NotFound, await NameLineAsync(Guid.NewGuid().ToString(), "Nobody"));
        Assert.Equal(HttpStatusCode.NotFound, (await _page.PutAsJsonAsync($"/api/varieties/{Guid.NewGuid()}/name", new { name = "Nothing" }, Token)).StatusCode);

        var journal = await GetAsync($"/api/plants/{child}");
        Assert.Equal((1, "Bert"), ((int)journal["origin"]!["generation"]!, (string)journal["origin"]!["pollenParent"]!["name"]!));
        Assert.Null((await GetAsync($"/api/plants/{white}"))["origin"]);
        Assert.Null((await GetAsync($"/api/plants/{child}/guess-help"))["heightCm"]);
        Assert.Equal(HttpStatusCode.NoContent, await GuessAsync(child, new { kind = "flower_colour", colour = "white" }));
        Assert.Equal(HttpStatusCode.Conflict, await GuessAsync(child, new { kind = "flower_colour", colour = "red" }));
        Assert.Equal(HttpStatusCode.BadRequest, await GuessAsync(child, new { kind = "flower_colour", number = 3 }));
        Assert.Equal(HttpStatusCode.Conflict, await GuessAsync(amber, new { kind = "flower_colour", colour = "red" }));
        await LiveUntilAsync(child, plant => (double)plant["looks"]!["flowers"]!["buds"]! > 0);
        var budded = (await GetAsync($"/api/garden/{child}"))["plant"]!;
        Assert.Equal((string)budded["looks"]!["plant"]!["flowerColour"]!, (string)budded["dna"]!["genes"]!["FLC"]!);

        // As if insects had made it: once it is in flower the gardener can identify it, and only then name it.
        await database.RowsAsync("UPDATE dbo.bred_cross SET identified_at = NULL WHERE public_id = @id;", ("@id", Guid.Parse((string)made["id"]!)));
        Assert.Equal(HttpStatusCode.Conflict, await IdentifyAsync(child));
        Assert.Equal(HttpStatusCode.NotFound, await NameAsync((string)made["id"]!, "Too Soon"));
        await LiveUntilAsync(child, plant => (bool)plant["openFlowers"]!["plant"]!);
        Assert.False((bool)(await GetAsync($"/api/garden/{child}"))["plant"]!["kind"]!["cross"]!["isIdentified"]!);
        Assert.Null((await GetAsync($"/api/garden/{child}"))["plant"]!["kind"]!["cross"]!["parents"]![1]);
        Assert.Null((await GetAsync($"/api/plants/{child}"))["origin"]!["pollenParent"]);
        Assert.Equal(HttpStatusCode.NotFound, await IdentifyAsync(Guid.NewGuid().ToString()));
        var identified = await PostAsync($"/api/garden/{child}/identify", new { });
        Assert.Equal((string)made["id"]!, (string)identified["newCross"]!["id"]!);
        Assert.True((bool)identified["plant"]!["kind"]!["cross"]!["isIdentified"]!);
        Assert.Null((await PostAsync($"/api/garden/{child}/identify", new { }))["newCross"]);
        Assert.Equal(HttpStatusCode.NoContent, await NameAsync((string)made["id"]!, "Bee's Choice"));

        async Task<HttpStatusCode> NameLineAsync(string plant, string name) =>
            (await _page.PostAsJsonAsync($"/api/plants/{plant}/variety", new { name }, Token)).StatusCode;

        async Task<HttpStatusCode> IdentifyAsync(string plant) =>
            (await _page.PostAsync(new Uri($"/api/garden/{plant}/identify", UriKind.Relative), null, Token)).StatusCode;

        // With a chance of their own that is always the same, so that both bloom at once and White has two open flowers.
        async Task<string> PlantAsync(string founder, string? name, long chance)
        {
            var before = (await GetAsync("/api/garden"))["plants"]!.AsArray().Select(plant => (string)plant!["id"]!).ToHashSet();
            await _program.Services.GetRequiredService<PlantStore>().PlantFounderAsync(
                _gardener, founder, chance, name, cancellationToken: Token);
            return (await GetAsync("/api/garden"))["plants"]!.AsArray().Select(plant => (string)plant!["id"]!).Single(id => !before.Contains(id));
        }

        async Task<HttpStatusCode> PollinateAsync(string to, string from) =>
            (await _page.PostAsJsonAsync($"/api/garden/{to}/pollen", new { from, requestId = Guid.NewGuid() }, Token)).StatusCode;

        async Task<HttpStatusCode> NameAsync(string cross, string name) =>
            (await _page.PutAsJsonAsync($"/api/crosses/{cross}/name", new { name }, Token)).StatusCode;

        async Task<HttpStatusCode> KeepAsync(params int[] numbers) => (await _page.PostAsJsonAsync(seeds, new { seeds = numbers }, Token)).StatusCode;

        async Task<HttpStatusCode> GuessAsync(string plant, object guess) =>
            (await _page.PostAsJsonAsync($"/api/plants/{plant}/guesses", guess, Token)).StatusCode;

        async Task LiveUntilAsync(string id, Func<JsonNode, bool> isThere)
        {
            for (var step = 0; !isThere((await GetAsync($"/api/garden/{id}"))["plant"]!); step++)
            {
                Assert.True(step < 90);
                await PostAsync("/api/garden/care", new { action = "water", requestId = Guid.NewGuid() });
                await PostAsync("/api/garden/care", new { action = "feed", requestId = Guid.NewGuid() });
                _clock.Now += TimeSpan.FromHours(8);
            }
        }
    }

    [Fact]
    public async Task ThePlantTellsWhatItNeedsWithoutBeingLookedAt()
    {
        await SignInAsync(_page, Password);
        await PostAsync("/api/garden", new { seed = "annual-01", name = "Rosa" });
        _clock.Now += TimeSpan.FromDays(3);
        Assert.Equal(0, (int)(await GetAsync("/api/notices"))["unread"]!);

        await _program.Services.GetRequiredService<PlantWatch>().CheckAsync(Token);

        var list = await GetAsync("/api/notices");
        var notices = list["notices"]!.AsArray();
        Assert.Equal(notices.Count, (int)list["unread"]!);
        Assert.Contains(notices, notice => (string)notice!["title"]! == "Rosa has sprouted" && (string)notice["level"]! == "notable");
        var thirsty = Assert.Single(notices, notice => (string)notice!["kind"]! == "needs_water")!;
        Assert.Equal(("Rosa needs water", "important", false), ((string)thirsty["title"]!, (string)thirsty["level"]!, (bool)thirsty["isRead"]!));

        // Seen up to the second newest, and that one taken off the list.
        var second = (string)notices[1]!["id"]!;
        Assert.Equal(HttpStatusCode.NoContent, (await _page.PostAsJsonAsync("/api/notices/read", new { newestSeen = second }, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _page.DeleteAsync($"/api/notices/{second}", Token)).StatusCode);
        list = await GetAsync("/api/notices");
        Assert.Equal((1, notices.Count - 1), ((int)list["unread"]!, list["notices"]!.AsArray().Count));
        Assert.DoesNotContain(list["notices"]!.AsArray(), notice => (string)notice!["id"]! == second);

        // Somebody else's can't be touched.
        await BecomeSomebodyElseAsync();
        Assert.Empty((await GetAsync("/api/notices"))["notices"]!.AsArray());
        Assert.Equal(HttpStatusCode.NotFound, (await _page.PostAsJsonAsync("/api/notices/read", new { newestSeen = second }, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _page.DeleteAsync($"/api/notices/{second}", Token)).StatusCode);
    }

    [Fact]
    public async Task TheGardenerChoosesWhatToHear()
    {
        await SignInAsync(_page, Password);
        var settings = await GetAsync("/api/notices/settings");
        Assert.Empty(settings["rules"]!.AsArray());
        Assert.Equal(["in_app", "web_push"], settings["options"]!["channels"]!.AsArray().Select(channel => (string)channel!["code"]!)); // email isn't built

        object[] rules =
        [
            new { channel = "in_app", category = (string?)null, kind = (string?)null, minLevel = "important", isEnabled = true },
            new { channel = "in_app", category = (string?)null, kind = "stage_changed", minLevel = "info", isEnabled = true },
        ];
        Assert.Equal(HttpStatusCode.NoContent, await SaveAsync(rules));
        Assert.Equal(2, (await GetAsync("/api/notices/settings"))["rules"]!.AsArray().Count);

        await PostAsync("/api/garden", new { seed = "annual-01" });
        _clock.Now += TimeSpan.FromDays(20);
        await LookAsync();
        var kinds = (await GetAsync("/api/notices"))["notices"]!.AsArray().Select(notice => (string)notice!["kind"]!).ToHashSet();
        Assert.Superset(new HashSet<string> { "stage_changed", "needs_water", "wilting", "dying", "died" }, kinds);
        Assert.DoesNotContain("stressed", kinds);

        Assert.Equal(HttpStatusCode.NoContent, await SaveAsync());
        Assert.Empty((await GetAsync("/api/notices/settings"))["rules"]!.AsArray());

        async Task<HttpStatusCode> SaveAsync(params object[] chosen) =>
            (await _page.PutAsJsonAsync("/api/notices/settings", new { rules = chosen }, Token)).StatusCode;
    }

    [Theory]
    [InlineData("""{"channel":"email","minLevel":"info","isEnabled":true,"category":null,"kind":null}""")] // not built yet
    [InlineData("""{"channel":"in_app","minLevel":"loud","isEnabled":true,"category":null,"kind":null}""")]
    [InlineData("""{"channel":"in_app","minLevel":"info","isEnabled":true,"category":"care","kind":"died"}""")]
    [InlineData("""{"channel":"in_app","minLevel":"info","isEnabled":true,"category":null,"kind":"no_such"}""")]
    [InlineData("""{"channel":"in_app","minLevel":"info","category":null,"kind":null}""")]
    [InlineData("""{"channel":"in_app","minLevel":"info","isEnabled":true,"category":null,"kind":null},{"channel":"in_app","minLevel":"urgent","isEnabled":true,"category":null,"kind":null}""")]
    public async Task ARuleThatMakesNoSenseIsRefused(string rules)
    {
        await SignInAsync(_page, Password);
        var answer = await _page.PutAsync(
            "/api/notices/settings", new StringContent($$"""{"rules":[{{rules}}]}""", System.Text.Encoding.UTF8, "application/json"), Token);
        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
    }

    [Theory]
    [InlineData("""{"action":"water"}""")]
    [InlineData("""{"requestId":"7b1a3c1e-0000-4000-8000-000000000000"}""")]
    [InlineData("""{"action":"sing","requestId":"7b1a3c1e-0000-4000-8000-000000000000"}""")]
    [InlineData("""{"action":0,"requestId":"7b1a3c1e-0000-4000-8000-000000000000"}""")]
    public async Task AnIncompleteRequestIsRefused(string body)
    {
        await SignInAsync(_page, Password);
        var answer = await _page.PostAsync($"/api/garden/{Guid.NewGuid()}/care", new StringContent(body, System.Text.Encoding.UTF8, "application/json"), Token);
        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
    }

    [Fact]
    public async Task WhatDoesNotExistIsSaidPlainly()
    {
        await SignInAsync(_page, Password);
        Assert.Equal(HttpStatusCode.NotFound, (await _page.GetAsync($"/api/plants/{Guid.NewGuid()}", Token)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _page.PostAsJsonAsync("/api/garden", new { seed = "no-such" }, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await _page.PostAsJsonAsync($"/api/garden/{Guid.NewGuid()}/care", new { action = "water", requestId = Guid.NewGuid() }, Token)).StatusCode);
    }

    [Fact]
    public async Task APhoneIsTold()
    {
        await SignInAsync(_page, Password);
        Assert.Equal(PushKeys.PublicKey, (string)(await GetAsync("/api/push"))["publicKey"]!);
        var device = (long)(await PostAsync("/api/push/devices", new { subscription = _pushService.Subscription, label = " Pixel " }))["id"]!;
        await PostAsync("/api/garden", new { seed = "annual-01", name = "Zoë" });
        await NextNoticeAsync();

        await Sender.SendDueAsync(Token);
        await Sender.SendDueAsync(Token);

        var (request, text) = Assert.Single(_pushService.Messages); // once, however often it looks
        var notice = JsonNode.Parse(text)!;
        Assert.Equal(("Zoë needs water", "important"), ((string)notice["title"]!, (string)notice["level"]!));
        Assert.Equal((string)(await GetAsync("/api/notices"))["notices"]![0]!["id"]!, (string)notice["id"]!);
        Assert.Equal(_pushService.Endpoint, request.RequestUri!.ToString());
        Assert.Equal(("86400", "high", "aes128gcm"), (request.Headers.GetValues("TTL").Single(), request.Headers.GetValues("Urgency").Single(), request.Content!.Headers.ContentEncoding.Single()));
        Assert.Contains($"k={PushKeys.PublicKey}", request.Headers.Authorization!.ToString());

        var shown = Assert.Single((await GetAsync("/api/push"))["devices"]!.AsArray())!;
        Assert.Equal((device, "Pixel", _clock.Now), ((long)shown["id"]!, (string)shown["label"]!, (DateTimeOffset)shown["lastSentAt"]!));
        Assert.DoesNotContain("push.example", (await GetAsync("/api/push")).ToJsonString());

        // The next message is signed with the same token (Apple allows a new one once an hour), and none come after removal.
        _clock.Now += TimeSpan.FromHours(6);
        await CareAsync(new { action = "water", requestId = Guid.NewGuid() });
        await NextNoticeAsync();
        await Sender.SendDueAsync(Token);
        Assert.Equal(2, _pushService.Messages.Count);
        Assert.Single(_pushService.Messages.Select(message => message.Request.Headers.Authorization!.ToString()).Distinct());
        Assert.Equal(HttpStatusCode.NoContent, (await _page.DeleteAsync($"/api/push/devices/{device}", Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _page.DeleteAsync($"/api/push/devices/{device}", Token)).StatusCode);
        await CareAsync(new { action = "water", requestId = Guid.NewGuid() });
        await NextNoticeAsync();
        await Sender.SendDueAsync(Token);
        Assert.Equal(2, _pushService.Messages.Count);
    }

    [Fact]
    public async Task ALifeCanBeShownAgain()
    {
        await SignInAsync(_page, Password);
        var plant = (await PostAsync("/api/garden", new { seed = "annual-01" }))["plant"]!;
        _clock.Now += TimeSpan.FromDays(3);
        await CareAsync(new { action = "water", requestId = Guid.NewGuid() });

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/plants/{(string)plant["id"]!}/replay");
        request.Headers.AcceptEncoding.ParseAdd("gzip");
        var answer = await _page.SendAsync(request, Token);
        Assert.Equal(["gzip"], answer.Content.Headers.ContentEncoding);
        await using var content = new GZipStream(await answer.Content.ReadAsStreamAsync(Token), CompressionMode.Decompress);
        var replay = (await JsonNode.ParseAsync(content, cancellationToken: Token))!;

        var moments = replay["moments"]!.AsArray();
        Assert.True((bool)replay["isExact"]!);
        Assert.Empty(replay["pods"]!.AsArray());
        Assert.Equal((DateTimeOffset)plant["plantedAt"]!, (DateTimeOffset)moments[0]!["at"]!);
        Assert.Equal(("seed", 0.0), ((string)moments[0]!["stage"]!, (double)moments[0]!["looks"]!["heightCm"]!));
        Assert.Equal(["at", "flowering", "looks", "stage"], moments[^1]!.AsObject().Select(item => item.Key).Order());
        Assert.True((double)moments[^1]!["looks"]!["heightCm"]! > 0);
        Assert.All(moments, moment => Assert.True((bool)moment!["looks"]!["isDaylight"]!));

        Assert.Equal(HttpStatusCode.NotFound, (await _page.GetAsync($"/api/plants/{Guid.NewGuid()}/replay", Token)).StatusCode);
    }

    [Fact]
    public async Task TheGardenerHearsThatBackupsHaveStopped()
    {
        var folder = Directory.CreateTempSubdirectory("arboretum-backups");
        try
        {
            await SignInAsync(_page, Password);
            await PostAsync("/api/push/devices", new { subscription = _pushService.Subscription });
            await using var host = Start(PasswordHash).WithWebHostBuilder(host => host.UseSetting("Host:BackupsFolder", folder.FullName));
            var watch = host.Services.GetRequiredService<BackupWatch>();
            var file = Path.Combine(folder.FullName, "last-good");

            await File.WriteAllTextAsync(file, "", Token);
            BackUp();
            await LookAfterAsync(TimeSpan.FromHours(26));
            Assert.Empty(await ReadNoticesAsync());

            // Once, however often it looks, and again after 7 days.
            await LookAfterAsync(TimeSpan.FromHours(1));
            await Sender.SendDueAsync(Token);
            await LookAfterAsync(TimeSpan.FromDays(6));
            Assert.Equal(["The last good one was 1 day ago. Look at the backup container's log on the host."], await ReadNoticesAsync());
            Assert.Equal("Backups have stopped", (string)JsonNode.Parse(Assert.Single(_pushService.Messages).Text)!["title"]!);
            await LookAfterAsync(TimeSpan.FromDays(1));
            Assert.Equal(2, (await ReadNoticesAsync()).Count);

            // A good backup calls off what wasn't sent yet, and the next failure is told anew.
            BackUp();
            await LookAfterAsync(TimeSpan.Zero);
            await Sender.SendDueAsync(Token);
            Assert.Single(_pushService.Messages);
            File.Delete(file);
            await LookAfterAsync(TimeSpan.FromDays(8));
            var told = await ReadNoticesAsync();
            Assert.StartsWith("There has never been a good one.", told[0]);

            // Not to someone who doesn't want to hear about the arboretum.
            object[] rules = [new { channel = "in_app", category = "arboretum", kind = (string?)null, minLevel = "info", isEnabled = false },
                new { channel = "web_push", category = "arboretum", kind = (string?)null, minLevel = "info", isEnabled = false }];
            Assert.Equal(HttpStatusCode.NoContent, (await _page.PutAsJsonAsync("/api/notices/settings", new { rules }, Token)).StatusCode);
            await LookAfterAsync(TimeSpan.FromDays(8));
            Assert.Equal(told, await ReadNoticesAsync());

            void BackUp() => File.SetLastWriteTimeUtc(file, _clock.Now.UtcDateTime);

            async Task LookAfterAsync(TimeSpan time)
            {
                _clock.Now += time;
                await watch.CheckAsync(Token);
            }
        }
        finally
        {
            folder.Delete(recursive: true);
        }

        async Task<List<string>> ReadNoticesAsync() =>
            [.. (await GetAsync("/api/notices"))["notices"]!.AsArray().Select(notice => (string)notice!["body"]!)];
    }

    [Fact]
    public async Task ANoticeIsSentAsSoonAsItIsWritten()
    {
        await SignInAsync(_page, Password);
        await PostAsync("/api/push/devices", new { subscription = _pushService.Subscription });
        await PostAsync("/api/garden", new { seed = "annual-01" });
        await Sender.StartAsync(Token);
        try
        {
            // Its first look in the database is over, and the next is a minute away.
            await Task.Delay(TimeSpan.FromSeconds(1), Token);
            await NextNoticeAsync();
            for (var i = 0; i < 100 && _pushService.Messages.IsEmpty; i++)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(100), Token);
            }

            Assert.Single(_pushService.Messages);
        }
        finally
        {
            await Sender.StopAsync(Token);
        }
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, 5, "failed", 1)] // tried again until it is given up
    [InlineData(HttpStatusCode.Forbidden, 5, "failed", 1)]
    [InlineData(HttpStatusCode.BadRequest, 1, "failed", 1)]
    [InlineData(HttpStatusCode.Gone, 1, "failed", 0)] // the device unsubscribed
    [InlineData(HttpStatusCode.NotFound, 1, "failed", 0)]
    public async Task APushServiceCanRefuse(HttpStatusCode answer, int attempts, string status, int devicesLeft)
    {
        await SignInAsync(_page, Password);
        await PostAsync("/api/push/devices", new { subscription = _pushService.Subscription });
        await PostAsync("/api/garden", new { seed = "annual-01" });
        await NextNoticeAsync();

        _pushService.Answer = answer;
        for (var i = 0; i < 8; i++)
        {
            await Sender.SendDueAsync(Token);
            _clock.Now += TimeSpan.FromHours(2);
        }

        Assert.Equal(attempts, _pushService.Messages.Count);
        Assert.Equal(devicesLeft, (await GetAsync("/api/push"))["devices"]!.AsArray().Count);
        var row = Assert.Single(await database.RowsAsync("""
            SELECT d.status_code, CAST(d.attempt_count AS int), d.last_error
            FROM dbo.notice_delivery AS d JOIN dbo.notice AS n ON n.notice_id = d.notice_id WHERE n.gardener_id = @gardener;
            """, ("@gardener", _gardener)));
        Assert.Equal([status, attempts, $$"""{{(int)answer}} {"reason":"Test"}"""], row);
    }

    [Theory]
    [InlineData("http://push.example/a", null, null)]
    [InlineData("https://localhost/a", null, null)]
    [InlineData("https://192.168.1.1/a", null, null)]
    [InlineData("https://push.example:8443/a", null, null)]
    [InlineData(null, "short", null)]
    [InlineData(null, null, "not base64!")]
    public async Task OnlyARealSubscriptionIsAdded(string? endpoint, string? p256dh, string? auth)
    {
        await SignInAsync(_page, Password);
        var good = JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(_pushService.Subscription))!;
        var subscription = new
        {
            endpoint = endpoint ?? (string)good["endpoint"]!,
            keys = new { p256dh = p256dh ?? (string)good["keys"]!["p256dh"]!, auth = auth ?? (string)good["keys"]!["auth"]! },
        };
        Assert.Equal(HttpStatusCode.BadRequest, (await _page.PostAsJsonAsync("/api/push/devices", new { subscription }, Token)).StatusCode);
    }

    [Fact]
    public async Task WithoutKeysThereIsNoPush()
    {
        await using var program = Start(PasswordHash, hasPush: false);
        var page = Open(program);
        await SignInAsync(page, Password);
        Assert.Null((await ReadAsync(await page.GetAsync("/api/push", Token)))["publicKey"]);
        Assert.Equal(HttpStatusCode.Conflict, (await page.PostAsJsonAsync("/api/push/devices", new { subscription = _pushService.Subscription }, Token)).StatusCode);
        var channels = (await ReadAsync(await page.GetAsync("/api/notices/settings", Token)))["options"]!["channels"]!.AsArray();
        Assert.Equal("in_app", (string)Assert.Single(channels)!["code"]!);
    }

    // ADR 0038: what the front-end team can count on. Everything here is planted with a fixed seed, so it is the same in every run.
    [Fact]
    public async Task TheContractsSamplesAreWhatTheApiAnswers()
    {
        await SignInAsync(_page, Password);
        var (seattle, climate) = Places.Seattle;
        await new PlaceStore(database.ConnectionString).AddClimateAsync(seattle, climate, Token);
        (_weather.IsDown, _weather.Temperature, _weather.Rain) = (false, 4, 0.2);
        await _page.PutAsJsonAsync("/api/place", new { hexagon = seattle.Code }, Token);

        // The amber one flowers five days later than the others.
        var cared = new List<string>();
        var amber = await PlantAsync("annual-03", 2, "Bert");
        cared.Add(amber);
        for (var day = -5; day < 0; day++)
        {
            await PassADayAsync();
        }

        var white = await PlantAsync("annual-02", 1);
        var branched = await PlantAsync("annual-01", BranchedSeed);
        var neglected = await PlantAsync("annual-01", 4);
        cared.AddRange([white, branched]);
        var young = await GetAsync("/api/garden");
        for (var day = 0; day < 9; day++)
        {
            await PassADayAsync();
        }

        var replay = await GetAsync($"/api/plants/{white}/replay");
        for (var day = 9; day < 18; day++)
        {
            await PassADayAsync();
        }

        await _program.Services.GetRequiredService<WeatherWatch>().PrepareAsync(_gardener, Token);
        await PlantAsync("shrub-01", 5, spot: Spot.Outdoors, start: PlantStart.Sapling);
        await PlantAsync("annual-04", 6, spot: Spot.Outdoors);
        _clock.Now += TimeSpan.FromHours(2);
        var cross = (await PostAsync($"/api/garden/{white}/pollen", new { from = amber, requestId = Guid.NewGuid() }))["newCross"]!;
        await _page.PutAsJsonAsync($"/api/crosses/{(string)cross["id"]!}/name", new { name = "Evening Lantern" }, Token);
        var inFlower = await GetAsync("/api/garden");
        for (var day = 18; day < 23; day++)
        {
            await PassADayAsync();
        }

        await PostAsync($"/api/garden/{branched}/care", new { action = "prune_sport", requestId = Guid.NewGuid() });
        var late = await GetAsync("/api/garden");
        var pod = late["plants"]!.AsArray().Single(plant => (string)plant!["id"]! == white)!["pods"]![0]!;
        await PostAsync($"/api/garden/{white}/pods/{(string)pod["id"]!}/seeds", new { seeds = new[] { 1, 3 } });
        var child = (string)(await PostAsync("/api/garden", new { pod = (string)pod["id"]!, spot = "outdoors" }))["plant"]!["id"]!;
        await _page.PutAsJsonAsync($"/api/plants/{white}/notes/{Guid.NewGuid()}", new { text = "Three seeds in the first pod." }, Token);

        ContractSamples.Check("garden",
            ("sown", "Garden", "A plant of five days and three seeds just sown, all in the greenhouse.", young),
            ("inFlower", "Garden", "In flower, one with pollen on it and one with a mutated branch; one dead; outdoors a shrub asleep and a seed out of season.", inFlower),
            ("late", "Garden", "Five days on: a ripe pod, and the branch cut off.", late));
        ContractSamples.Check("journal",
            ("journal", "Journal", "A plant from the shelf that bore a pod.", await GetAsync($"/api/plants/{white}")),
            ("journalOfDead", "Journal", "A plant that died of neglect.", await GetAsync($"/api/plants/{neglected}")),
            ("journalOfBred", "Journal", "A plant from a bred seed.", await GetAsync($"/api/plants/{child}")),
            ("family", "Family", "The family of the bred plant.", await GetAsync($"/api/plants/{child}/family")),
            ("herbarium", "Specimen[]", "What was found.", await GetAsync("/api/herbarium")));
        var moments = replay["moments"]!.AsArray();
        ContractSamples.Check("replay",
            ("moments", "Moment[]", "Every 24th moment of a replay of nine days.", new JsonArray([.. moments.Where((_, hour) => hour % 24 == 0).Select(moment => moment!.DeepClone())])));
        ContractSamples.Check("seeds",
            ("shelf", "Seed[]", "The seed shelf in spring.", await GetAsync("/api/seeds")),
            ("drawer", "BredSeeds[]", "Seeds that the gardener bred.", await GetAsync("/api/seeds/bred")));
        // One with a trait that was found and with spent flowers cut, in place of the dead one.
        await database.AddFounderAsync("sample-traits", TestGenetics.FounderWith("LUM=L", "THN=T"));
        await _page.DeleteAsync($"/api/garden/{neglected}", Token);
        var special = await PlantAsync("sample-traits", 7);
        cared.Add(special);
        for (var day = 23; day < 45; day++)
        {
            await PassADayAsync();
        }

        // The youngest flower gets pollen, and then the withered ones are cut.
        var open = (await GetAsync($"/api/garden/{special}"))["plant"]!;
        var youngest = (int)open["openFlowers"]!["forPollen"]!.AsArray()[^1]!["number"]!;
        var fertilised = (await PostAsync($"/api/garden/{special}/pollen", new { from = special, flower = youngest, flowering = (int)open["flowering"]!, requestId = Guid.NewGuid() }))["plant"]!;
        Assert.Equal((false, youngest), ((bool)fertilised["pods"]![0]!["flower"]!["isOnBranch"]!, (int)fertilised["pods"]![0]!["flower"]!["number"]!));
        Assert.DoesNotContain(fertilised["openFlowers"]!["forPollen"]!.AsArray(), flower => (int)flower!["number"]! == youngest);
        Assert.Equal("That flower bears a pod already.", await RefusalAsync(youngest));
        Assert.Equal("That flower can't get pollen any more.", await RefusalAsync(99));
        await PostAsync($"/api/garden/{special}/care", new { action = "prune_spent_flowers", requestId = Guid.NewGuid() });
        ContractSamples.Check("plant",
            ("discovered", "Plant", "In flower with spent ones cut and a pod on one flower, and a hidden trait that was found.", (await GetAsync($"/api/garden/{special}"))["plant"]!));
        ContractSamples.Check("place", ("place", "Place", "A place on the map.", (await GetAsync("/api/place"))["place"]!));

        async Task<string> PlantAsync(string founder, long seed, string? name = null, Spot spot = Spot.Greenhouse, PlantStart start = PlantStart.Seed)
        {
            var before = (await GetAsync("/api/garden"))["plants"]!.AsArray().Select(plant => (string)plant!["id"]!).ToHashSet();
            await _program.Services.GetRequiredService<PlantStore>().PlantFounderAsync(
                _gardener, founder, seed, name, spot, start: start, cancellationToken: Token);
            return (await GetAsync("/api/garden"))["plants"]!.AsArray().Select(plant => (string)plant!["id"]!).Single(id => !before.Contains(id));
        }

        async Task<string> RefusalAsync(int flower)
        {
            var answer = await _page.PostAsJsonAsync($"/api/garden/{special}/pollen", new { from = special, flower, requestId = Guid.NewGuid() }, Token);
            Assert.Equal(HttpStatusCode.Conflict, answer.StatusCode);
            return (string)JsonNode.Parse(await answer.Content.ReadAsStringAsync(Token))!["detail"]!;
        }

        async Task PassADayAsync()
        {
            _clock.Now += TimeSpan.FromDays(1);
            await _program.Services.GetRequiredService<WeatherWatch>().RefreshAsync(Token); // as it does every minute
            foreach (var plant in cared)
            {
                await PostAsync($"/api/garden/{plant}/care", new { action = _clock.Now.Day % 7 == 0 ? "feed" : "water", requestId = Guid.NewGuid() });
            }
        }
    }

    // Request 0015: seeds on the ground, a switch for each place, and a plant that came up by itself.
    [Fact]
    public async Task TheContractsSamplesShowSeedsOnTheGround()
    {
        await SignInAsync(_page, Password);
        var (singapore, climate) = Places.Singapore;
        await new PlaceStore(database.ConnectionString).AddClimateAsync(singapore, climate, Token);
        (_weather.IsDown, _weather.Temperature, _weather.Rain) = (false, 26, 0.1);
        Assert.Equal(HttpStatusCode.Conflict, (await SwitchAsync(1, true)).StatusCode); // no place on the map yet
        await _page.PutAsJsonAsync("/api/place", new { hexagon = singapore.Code }, Token);
        Assert.Empty((await GetAsync("/api/garden/ground")).AsArray());
        var gardener = _gardener;
        await database.RowsAsync("UPDATE dbo.garden SET random_seed = 5 WHERE gardener_id = @id;", ("@id", gardener)); // for the same chances every time
        await PassADayAsync();
        var id = (await _program.Services.GetRequiredService<PlantStore>().PlantFounderAsync(
            gardener, "annual-01", 1, spot: Spot.Outdoors, number: 2, cancellationToken: Token)).PublicId!.Value;
        while ((await GetAsync($"/api/garden/{id}"))["plant"]!["diedAt"] is null)
        {
            await PostAsync("/api/garden/care", new { action = "water", requestId = Guid.NewGuid() });
            await PostAsync("/api/garden/care", new { action = "feed", requestId = Guid.NewGuid() });
            await PassADayAsync();
        }

        Assert.Equal(HttpStatusCode.NoContent, (await SwitchAsync(3, false)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SwitchAsync(9, false)).StatusCode);
        var ground = await GetAsync("/api/garden/ground");
        while (ground.AsArray().Count == 0)
        {
            await PassADayAsync();
            ground = await GetAsync("/api/garden/ground");
        }

        Assert.Equal(HttpStatusCode.NotFound, (await _page.GetAsync(new Uri($"/api/garden/{id}", UriKind.Relative), Token)).StatusCode);
        Assert.True((bool)(await GetAsync("/api/plants")).AsArray().Single()!["hasRotted"]!);
        var pod = (string)ground[0]!["origin"]!["pod"]!;
        var left = await PostAsync($"/api/garden/ground/{pod}/seeds", new { seeds = new[] { 2 } });
        Assert.Equal([1, 3], left[0]!["seeds"]!.AsArray().Select(number => (int)number!));
        Assert.Equal(HttpStatusCode.BadRequest, (await _page.PostAsJsonAsync($"/api/garden/ground/{pod}/seeds", new { seeds = new[] { 4 } }, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _page.PostAsJsonAsync($"/api/garden/ground/{Guid.NewGuid()}/seeds", new { seeds = new[] { 1 } }, Token)).StatusCode);

        var garden = await GetAsync("/api/garden");
        while (garden["plants"]!.AsArray().Count == 0)
        {
            await PassADayAsync();
            garden = await GetAsync("/api/garden");
        }

        var seedling = garden["plants"]![0]!;
        Assert.True((bool)seedling["isSelfSown"]!);
        Assert.Equal([3], garden["soil"]!.AsArray().Where(place => !(bool)place!["seedsComeUp"]!).Select(place => (int)place!["number"]!));
        ContractSamples.Check("ground",
            ("ground", "FallenSeeds[]", "The seeds of a plant that rotted away, before one was picked up.", ground),
            ("selfSown", "Garden", "A plant that came up by itself. Seeds may not come up in place 3.", garden),
            ("journalOfSelfSown", "Journal", "Its journal.", await GetAsync($"/api/plants/{(string)seedling["id"]!}")),
            ("past", "PastPlant[]", "The plant that rotted away.", await GetAsync("/api/plants")));

        async Task PassADayAsync()
        {
            _clock.Now += TimeSpan.FromDays(1);
            await _program.Services.GetRequiredService<WeatherWatch>().RefreshAsync(Token);
        }

        Task<HttpResponseMessage> SwitchAsync(int number, bool seedsComeUp) => _page.PutAsJsonAsync($"/api/garden/soil/{number}", new { seedsComeUp }, Token);
    }

    // Request 0016: a plant that warns its neighbours, in both journals, and the notice of it.
    [Fact]
    public async Task TheContractsSamplesShowAWarning()
    {
        await database.AddFounderAsync("sample-warns", TestGenetics.FounderWith("WRN=W"));
        await SignInAsync(_page, Password);
        var (oslo, climate) = Places.Oslo;
        await new PlaceStore(database.ConnectionString).AddClimateAsync(oslo, climate, Token);
        (_weather.IsDown, _weather.Temperature, _weather.Rain) = (false, 20, 0);
        await _page.PutAsJsonAsync("/api/place", new { hexagon = oslo.Code }, Token);
        var (warner, dry) = (await PlantAsync("sample-warns", 1, "Ada"), await PlantAsync("annual-01", 2, "Bo"));
        JsonNode journal;
        do
        {
            await _page.PostAsJsonAsync($"/api/garden/{warner}/care", new { action = "water", requestId = Guid.NewGuid() }, Token);
            _clock.Now += TimeSpan.FromDays(1);
            await _program.Services.GetRequiredService<WeatherWatch>().RefreshAsync(Token);
            await GetAsync("/api/garden");
            journal = await GetAsync($"/api/plants/{dry}");
        }
        while (!journal["history"]!.AsArray().Any(line => (string)line!["kind"]! == "neighbour_warned"));

        ContractSamples.Check("neighbours",
            ("journalOfWarner", "Journal", "Ada has the trait. It was found when Bo beside it was stressed as a day began.", await GetAsync($"/api/plants/{warner}")),
            ("journalOfStressed", "Journal", "Bo got no water. Ada warned its neighbours of that.", journal));

        async Task<Guid> PlantAsync(string founder, int number, string name)
        {
            var id = (await _program.Services.GetRequiredService<PlantStore>().PlantFounderAsync(
                _gardener, founder, 1, spot: Spot.Outdoors, number: number, cancellationToken: Token)).PublicId!.Value;
            Assert.True((await _page.PutAsJsonAsync($"/api/plants/{id}/name", new { name }, Token)).IsSuccessStatusCode);
            return id;
        }
    }

    // Request 0009: the front end checks its greenhouse against the first tree.
    [Fact]
    public async Task TheContractsSamplesShowTheTreeUnderGlass()
    {
        await SignInAsync(_page, Password);
        var id = (await _program.Services.GetRequiredService<PlantStore>().PlantFounderAsync(
            _gardener, "goldenbough-01", 9, cancellationToken: Token)).PublicId!.Value;

        var outgrowing = await LiveUntilAsync(plant => (double)plant["looks"]!["heightCm"]! >= 150);
        var inFlower = await LiveUntilAsync(plant => (double)plant["looks"]!["flowers"]!["opened"]! >= 40);
        Assert.Equal(180, (double)inFlower["looks"]!["heightCm"]!, 0.1);
        ContractSamples.Check("tree",
            ("outgrowing", "Plant", "The first tree as it gets the notice that it outgrows the greenhouse.", outgrowing),
            ("underTheCeiling", "Plant", "The same tree in its first flower, held at the ceiling. This is as tall as anything gets there.", inFlower));

        async Task<JsonNode> LiveUntilAsync(Func<JsonNode, bool> isThere)
        {
            for (var day = 0; day < 300; day++)
            {
                await PostAsync("/api/garden/care", new { action = "water", requestId = Guid.NewGuid() });
                await PostAsync("/api/garden/care", new { action = "feed", requestId = Guid.NewGuid() });
                _clock.Now += TimeSpan.FromDays(1);
                var plant = (await GetAsync($"/api/garden/{id}"))["plant"]!;
                if (isThere(plant))
                {
                    return plant;
                }
            }

            throw new InvalidOperationException("It never got there.");
        }
    }

    // Request 0006: which flowers were left at any moment, also of a plant that is gone.
    [Fact]
    public async Task AReplayTellsWhichFlowersBorePods()
    {
        await SignInAsync(_page, Password);
        await database.AddFounderAsync("sample-twice", TestShrub.AnnualWith("CYC=2"));
        var id = (await _program.Services.GetRequiredService<PlantStore>().PlantFounderAsync(
            _gardener, "sample-twice", 8, cancellationToken: Token)).PublicId!.Value;

        // In each flowering the first and the third flower get pollen, and once some have withered they are cut.
        var cuts = new Dictionary<int, DateTimeOffset>();
        var plant = await PlantAsync();
        while (plant["diedAt"] is null)
        {
            _clock.Now += TimeSpan.FromHours(4);
            plant = await PlantAsync();
            var flowering = (int)plant["flowering"]!;
            foreach (var number in plant["openFlowers"]!["forPollen"]!.AsArray().Select(flower => (int)flower!["number"]!).Where(number => number is 0 or 2).ToList())
            {
                await PostAsync($"/api/garden/{id}/pollen", new { from = id, flower = number, flowering, requestId = Guid.NewGuid() });
            }

            if ((double)plant["looks"]!["flowers"]!["spent"]! >= 4 && !cuts.ContainsKey(flowering))
            {
                await PostAsync($"/api/garden/{id}/care", new { action = "prune_spent_flowers", requestId = Guid.NewGuid() });
                cuts.Add(flowering, _clock.Now);
            }

            foreach (var (meter, action) in new[] { ("water", "water"), ("food", "feed") })
            {
                if ((bool?)plant[meter]?["isNeededNow"] == true)
                {
                    await PostAsync($"/api/garden/{id}/care", new { action, requestId = Guid.NewGuid() });
                }
            }
        }

        Assert.Equal([1, 2], cuts.Keys.Order());
        await _page.DeleteAsync($"/api/garden/{id}", Token);
        var replay = await GetAsync($"/api/plants/{id}/replay");
        Assert.True((bool)replay["isExact"]!);
        var pods = replay["pods"]!.AsArray();
        Assert.All([1, 2], flowering => Assert.Subset(
            pods.Where(pod => (int)pod!["flowering"]! == flowering).Select(pod => (int)pod!["flower"]!["number"]!).ToHashSet(), new HashSet<int> { 0, 2 }));

        // Around both cuts, and in between every other day.
        var moments = replay["moments"]!.AsArray();
        Assert.Equal([1, 2], moments.Select(moment => (int)moment!["flowering"]!).Distinct());
        var shown = moments.Where((moment, hour) =>
            (string)moment!["stage"]! is "flowering" or "seeding" && hour % 48 == 0
            || cuts.Values.Any(cut => (DateTimeOffset)moment["at"]! - cut is var after && after > TimeSpan.FromHours(-1) && after <= TimeSpan.FromHours(1)));
        var pruned = shown.Select(moment => (double)moment!["looks"]!["flowers"]!["pruned"]!).ToList();
        Assert.Contains(pruned, heads => heads >= 1);
        ContractSamples.Check("replay-pods",
            ("twoFlowerings", "ReplayedLife", "A plant that is gone, with some of its moments: two flowerings, each with pods on heads 0 and 2 and a cut that left them.",
                new JsonObject { ["moments"] = new JsonArray([.. shown.Select(moment => moment!.DeepClone())]), ["pods"] = pods.DeepClone(), ["isExact"] = true }));

        async Task<JsonNode> PlantAsync() => (await GetAsync($"/api/garden/{id}"))["plant"]!;
    }

    // A gardener of this test's own, who signs in with only the password. There is one keeper at a time, so those of earlier tests become guests.
    private async Task<long> BecomeKeeperAsync()
    {
        var gardener = await database.AddGardenerAsync();
        await database.RowsAsync("""
            UPDATE dbo.account SET is_keeper = 0, name = COALESCE(name, CONCAT(N'Keeper ', gardener_id)) WHERE is_keeper = 1;
            INSERT dbo.account (gardener_id, password_hash, is_keeper, joined_at) VALUES (@gardener, @hash, 1, '2027-01-01T00:00:00Z');
            """, ("@gardener", gardener), ("@hash", PasswordHash));
        return gardener;
    }

    // Adds a guest, as if they had joined with a link.
    private async Task<string> AddGuestAsync()
    {
        var gardener = await database.AddGardenerAsync();
        await database.RowsAsync(
            "INSERT dbo.account (gardener_id, name, password_hash, joined_at) VALUES (@gardener, CONCAT(N'Guest ', @gardener), @hash, '2027-01-01T00:00:00Z');",
            ("@gardener", gardener), ("@hash", PasswordHash));
        return $"Guest {gardener}";
    }

    private async Task BecomeSomebodyElseAsync() => Assert.Equal(HttpStatusCode.NoContent, (await SignInAsync(_page, Password, await AddGuestAsync())).StatusCode);

    // One of the few seeds of annual-01 that grow a mutated branch early in life.
    private const long BranchedSeed = 264;

    private PushSender Sender => _program.Services.GetRequiredService<PushSender>();

    // The first plant in the garden, or null.
    private async Task<JsonNode?> LookAsync() => (await GetAsync("/api/garden"))["plants"]!.AsArray().FirstOrDefault();

    private async Task<JsonNode> CareAsync(object body) => await PostAsync($"/api/garden/{(string)(await LookAsync())!["id"]!}/care", body);

    private async Task<JsonNode> MoveAsync(object body) => await PostAsync($"/api/garden/{(string)(await LookAsync())!["id"]!}/place", body);

    // Moves on to the hour the plant next needs water.
    private async Task NextNoticeAsync()
    {
        var before = (int)(await GetAsync("/api/notices"))["unread"]!;
        for (var hours = 0; hours < 24 * 7; hours++)
        {
            _clock.Now += TimeSpan.FromHours(1);
            await LookAsync();
            var list = await GetAsync("/api/notices");
            if ((int)list["unread"]! > before && list["notices"]!.AsArray().Take((int)list["unread"]! - before).Any(notice => (string)notice!["kind"]! == "needs_water"))
            {
                return;
            }
        }

        Assert.Fail("The plant never got thirsty.");
    }

    private static readonly Uri Address = new("https://localhost");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static IEnumerable<string> Troubles(JsonNode plant) => plant["troubles"]!.AsArray().Select(trouble => (string)trouble!);

    private static HttpClient Open(WebApplicationFactory<Program> program) =>
        program.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = Address });

    private static Task<HttpResponseMessage> SignInAsync(HttpClient page, string password, string? name = null) =>
        page.PostAsJsonAsync("/api/session", new { password, name }, Token);

    private WebApplicationFactory<Program> Start(string passwordHash, bool hasPush = true)
    {
        var connectionString = database.ConnectionString;
        return new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Production");
            host.UseSetting("ConnectionStrings:VirtualArboretum", connectionString);
            host.UseSetting("Gardener:PasswordHash", passwordHash);
            host.UseSetting("Plants:TimeZone", "Etc/UTC");
            if (hasPush)
            {
                host.UseSetting("Push:PublicKey", PushKeys.PublicKey);
                host.UseSetting("Push:PrivateKey", PushKeys.PrivateKey);
                host.UseSetting("Push:Contact", "https://arboretum.example");
            }

            host.ConfigureTestServices(services =>
            {
                services.AddSingleton<TimeProvider>(_clock);
                services.AddSingleton(_ => new PowerClimate(new NoService()));
                services.AddSingleton(_ => new OpenMeteo(_weather));

                // Every test shares the database, so a test looks for due plants and sends notices only when it means to.
                foreach (var job in services.Where(service => service.ServiceType == typeof(IHostedService)
                    && service.ImplementationFactory?.Method.Module == typeof(Program).Module).ToList())
                {
                    services.Remove(job);
                }

                if (hasPush)
                {
                    services.AddSingleton(provider => PushSettings.Read(provider.GetRequiredService<IConfiguration>())!.CreateClient(_pushService));
                }
            });
        });
    }

    private sealed class NoService : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("There is no service in the tests.");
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
