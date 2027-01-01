using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Environment.World.Tests;
using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api.Tests;

/// <summary>The living parks (docs/spec/phase-4.md, M37 to M39; ADR 0050).</summary>
public sealed partial class ApiTests
{
    [Fact]
    public async Task ARegionsParkIsForAllToSeeAndForItsGardenersToTend()
    {
        // Nothing of it has to do with where in the region anybody lives.
        Assert.True(Region.TryParse("8328f0fffffffff", out var portland));
        var region = _program.Services.GetRequiredService<OpenRegions>().Find(portland)!;
        var middle = PlantStore.MiddleOf(region.Region);
        var home = Region.HexagonAt(region.Region.Middle.Latitude + 0.2, region.Region.Middle.Longitude);
        Assert.NotEqual(middle, home);
        Assert.Equal(region.Region, Region.Of(home));

        await SignInAsync(_page, Password);
        Assert.Null((await GetAsync("/api/park"))["park"]); // without a place
        Assert.Equal(HttpStatusCode.Conflict, (await WaterAsync(_page, 1)).StatusCode);
        await SetPlaceAsync(_page, (home, Places.Seattle.Climate));
        Assert.Equal(HttpStatusCode.FailedDependency, (await _page.GetAsync("/api/park", Token)).StatusCode); // nobody knows the climate there yet
        Assert.DoesNotContain(region.Region.Code, (await GetAsync("/api/parks")).ToJsonString());

        // Always the same one, for the contract's sample.
        await new PlaceStore(database.ConnectionString).AddClimateAsync(middle, Places.Seattle.Climate, Token);
        var plants = _program.Services.GetRequiredService<PlantStore>();
        await plants.BeginParkAsync(region, 7, Token);
        await _program.Services.GetRequiredService<ParkWatch>().CheckAsync(Token);
        var park = (await GetAsync("/api/park"))["park"]!;
        Assert.Equal((region.Region.Code, region.Name, true, 3), ((string)park["region"]!, (string)park["name"]!, (bool)park["isOwn"]!, (int)park["findsLeft"]!));
        Assert.Equal((4, 25), (park["beds"]!.AsArray().Count, park["plants"]!.AsArray().Count));
        Assert.All(park["beds"]!.AsArray(), bed => Assert.Equal(("moist", 8), ((string)bed!["state"]!, bed["soil"]!.AsArray().Count)));
        Assert.Equal(HttpStatusCode.Conflict, (await WaterAsync(_page, 1)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await WaterAsync(_page, 5)).StatusCode);

        // Whatever is dry is watered.
        while (Ripe(park).Count == 0)
        {
            Assert.True(_clock.Now < Morning.AddDays(120), "No pod got ripe.");
            _clock.Now += TimeSpan.FromDays(3);
            park = (await GetAsync("/api/park"))["park"]!;
            foreach (var bed in park["beds"]!.AsArray().Where(bed => (string)bed!["state"]! != "moist").Select(bed => (int)bed!["number"]!))
            {
                park = await ReadAsync(await WaterAsync(_page, bed));
                Assert.Equal("moist", (string)park["beds"]![bed - 1]!["state"]!);
            }
        }

        // Somebody from elsewhere sees the same, and can take nothing.
        var (visitor, visitorId) = await VisitorAsync();
        var (list, seen) = (await ReadAsync(await visitor.GetAsync("/api/parks", Token)), await ReadAsync(await visitor.GetAsync($"/api/parks/{region.Region.Code}", Token)));
        Assert.Contains(list.AsArray(), entry => (string)entry!["region"]! == region.Region.Code && !(bool)entry["isOwn"]!);
        Assert.Equal((false, true), ((bool)seen["isOwn"]!, seen["findsLeft"] is null));
        Assert.Equal(park["plants"]!.AsArray().Select(plant => (string)plant!["id"]!), seen["plants"]!.AsArray().Select(plant => (string)plant!["id"]!));
        Assert.All(Ripe(seen), pod => Assert.Equal(0, (int)pod["seedsToTake"]!));
        var pod = Ripe(park)[0];
        Assert.Equal(HttpStatusCode.Conflict, (await TakeAsync(visitor, (Guid)pod["id"]!)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync("/api/parks/8328d5000000000", Token)).StatusCode);
        foreach (var text in new[] { park, seen, list }.Select(answer => answer.ToJsonString()))
        {
            Assert.All([home.Code, middle.Code, $"{await PublicIdAsync(_gardener)}", "begun", "gardener"], secret => Assert.DoesNotContain(secret, text));
        }

        // A seed for the drawer, and its label.
        Assert.Equal(2, (int)pod["seedsToTake"]!);
        var request = Guid.NewGuid();
        var after = await ReadAsync(await TakeAsync(_page, (Guid)pod["id"]!, request));
        Assert.Equal((2, 1), ((int)after["findsLeft"]!, (int)Ripe(after).Single(each => (string)each["id"]! == (string)pod["id"]!)["seedsToTake"]!));
        Assert.Equal(2, (int)(await ReadAsync(await TakeAsync(_page, (Guid)pod["id"]!, request)))["findsLeft"]!); // sent again
        await ReadAsync(await TakeAsync(_page, (Guid)pod["id"]!));
        Assert.Equal("The last seed of a pod stays in the park.", (string)JsonNode.Parse(await (await TakeAsync(_page, (Guid)pod["id"]!)).Content.ReadAsStringAsync(Token))!["detail"]!);
        var gifts = (await GetAsync("/api/gifts")).AsArray();
        Assert.Equal(2, gifts.Count);
        Assert.All(gifts, gift => Assert.Equal((region.Name, null, null), ((string)gift!["gift"]!["livingPark"]!, (string?)gift["gift"]!["from"], (string?)gift["gift"]!["by"])));

        ContractSamples.Check("park",
            ("parks", "ParkEntry[]", "Every living park there is.", new JsonArray(list.AsArray().Single(entry => (string)entry!["region"]! == region.Region.Code)!.DeepClone())),
            ("park", "CurrentPark", "The park of the gardener's region, with only three of its plants.", new JsonObject { ["park"] = Short(after) }),
            ("elsewhere", "LivingPark", "The same park, seen by somebody from another region.", Short(seen)),
            ("fromPark", "Gifts", "A seed from there in the drawer.", gifts[0]!.DeepClone()));

        // One that bears the pod, and two others.
        JsonNode Short(JsonNode park)
        {
            var copy = park.DeepClone();
            var all = copy["plants"]!.AsArray().ToList();
            var bearer = all.First(plant => plant!["pods"]!.AsArray().Any(each => (string)each!["id"]! == (string)pod["id"]!));
            copy["plants"] = new JsonArray([.. all.Where(plant => plant == bearer).Concat(all.Where(plant => plant != bearer && plant!["pods"]!.AsArray().Count == 0).Take(2)).Select(plant => plant!.DeepClone())]);
            return copy;
        }

        static List<JsonNode> Ripe(JsonNode park) => [.. park["plants"]!.AsArray().SelectMany(plant => plant!["pods"]!.AsArray()).Where(pod => (bool)pod!["isRipe"]!).Select(pod => pod!)];

        static Task<HttpResponseMessage> WaterAsync(HttpClient page, int bed) => page.PostAsJsonAsync($"/api/park/beds/{bed}/water", new { requestId = Guid.NewGuid() }, Token);

        static Task<HttpResponseMessage> TakeAsync(HttpClient page, Guid pod, Guid? request = null) =>
            page.PostAsJsonAsync($"/api/park/pods/{pod}/take", new { requestId = request ?? Guid.NewGuid() }, Token);
    }
}
