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

        // Always the same one, for the contract's sample. The others of its zone begin with it (ADR 0051, 4B), and until then nobody else hears of it.
        var zone = _program.Services.GetRequiredService<OpenRegions>().InZoneOf(region.Region);
        Assert.Equal(7, zone.Count);
        await new PlaceStore(database.ConnectionString).AddClimateAsync(middle, Places.Seattle.Climate, Token);
        var plants = _program.Services.GetRequiredService<PlantStore>();
        await plants.BeginParkAsync(region, 7, Token);
        await _program.Services.GetRequiredService<ParkWatch>().CheckAsync(Token);
        var (visitor, visitorId) = await VisitorAsync();
        var path = $"/api/parks/{region.Region.Code}";
        Assert.Contains(region.Region.Code, (await GetAsync("/api/parks")).ToJsonString());
        Assert.DoesNotContain(region.Region.Code, (await ReadAsync(await visitor.GetAsync("/api/parks", Token))).ToJsonString());
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(path, Token)).StatusCode);
        foreach (var other in zone.Where(other => other != region))
        {
            await new PlaceStore(database.ConnectionString).AddClimateAsync(PlantStore.MiddleOf(other.Region), Places.Seattle.Climate, Token);
            await plants.BeginParkAsync(other, 7, Token);
        }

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
            await ReadAsync(await visitor.GetAsync("/api/parks", Token)); // stays signed in
            park = (await GetAsync("/api/park"))["park"]!;
            foreach (var bed in park["beds"]!.AsArray().Where(bed => (string)bed!["state"]! != "moist").Select(bed => (int)bed!["number"]!))
            {
                park = await ReadAsync(await WaterAsync(_page, bed));
                Assert.Equal("moist", (string)park["beds"]![bed - 1]!["state"]!);
            }
        }

        // Somebody from elsewhere sees the same, and can take nothing.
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

        // Another park of the zone is watered by who is there today. Nobody learns who that was before the week is over.
        var next = zone.First(other => other != region).Region;
        Assert.Equal(HttpStatusCode.Conflict, (await WaterThereAsync(_page, next.Code, 3)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await _page.PutAsJsonAsync("/api/here", new { region = "8329a1fffffffff" }, Token)).StatusCode); // Los Angeles
        Assert.Equal(HttpStatusCode.Conflict, (await visitor.PutAsJsonAsync("/api/here", new { region = next.Code }, Token)).StatusCode); // has no place
        var here = (await ReadAsync(await _page.PutAsJsonAsync("/api/here", new { region = next.Code }, Token))).AsArray();
        Assert.Equal([next.Code], here.Where(entry => entry!["hereUntil"] is not null).Select(entry => (string)entry!["region"]!));
        Assert.Equal(7, here.Count(entry => (bool)entry!["isInZone"]!));
        var there = await GetAsync($"/api/parks/{next.Code}");
        Assert.Equal((false, true, true, 7), ((bool)there["isOwn"]!, (bool)there["isInZone"]!, (bool)there["canWater"]!, (int)there["regionsInZone"]!));
        List<int> Dry() => [.. there["beds"]!.AsArray().Where(bed => (string)bed!["state"]! != "moist").Select(bed => (int)bed!["number"]!)];
        while (Dry() is [])
        {
            Assert.True(_clock.Now < Morning.AddDays(150), "No bed got dry.");
            _clock.Now += TimeSpan.FromDays(1);
            there = await GetAsync($"/api/parks/{next.Code}");
            Assert.False((bool)there["canWater"]!); // that was yesterday
            await ReadAsync(await _page.PutAsJsonAsync("/api/here", new { region = next.Code }, Token));
        }

        var dry = Dry();
        Assert.Equal("moist", (string)(await ReadAsync(await WaterThereAsync(_page, next.Code, dry[0])))["beds"]![dry[0] - 1]!["state"]!);
        Assert.Null(there["showsName"]);
        Assert.Equal(HttpStatusCode.NoContent, (await _page.PutAsJsonAsync("/api/park/name", new { shows = true }, Token)).StatusCode);
        Assert.DoesNotContain((await GetAsync($"{path}/journal")).AsArray(), entry => (string)entry!["what"]! == "care" && (string)entry["week"]! == $"{region.WeekAt(_clock.Now):yyyy-MM-dd}");
        _clock.Now += TimeSpan.FromDays(7);
        there = await GetAsync($"/api/parks/{next.Code}");
        Assert.Equal((false, true), ((bool)there["canWater"]!, (bool)there["showsName"]!));
        Assert.Equal(HttpStatusCode.Conflict, (await WaterThereAsync(_page, next.Code, 3)).StatusCode);

        // The same for all but the names, which only the zone reads.
        await database.RowsAsync("UPDATE dbo.account SET name = N'Ada' WHERE gardener_id = @id;", ("@id", _gardener));
        var (journal, elsewhere) = ((await GetAsync($"{path}/journal")).AsArray(), (await ReadAsync(await visitor.GetAsync($"{path}/journal", Token))).AsArray());
        await database.RowsAsync("UPDATE dbo.account SET name = NULL, shows_name_in_park = NULL WHERE gardener_id = @id;", ("@id", _gardener));
        Assert.Equal(journal.Select(entry => (string)entry!["at"]!), elsewhere.Select(entry => (string)entry!["at"]!));
        var care = journal.First(entry => (string)entry!["what"]! == "care")!;
        Assert.Equal(("Ada", 0), ((string)Assert.Single(care["names"]!.AsArray())!, (int)care["others"]!));
        Assert.DoesNotContain("Ada", elsewhere.ToJsonString());
        Assert.Equal(1, (int)elsewhere.First(entry => (string)entry!["what"]! == "care")!["others"]!);

        // Its children grow in the wild, for the gardeners of its region.
        var children = (await GetAsync("/api/region/wild"))["wild"]!["plants"]!.AsArray().Where(plant => (bool)plant!["isFromPark"]!).ToList();
        Assert.InRange(children.Count, 1, 4);
        var example = Assert.IsType<JsonObject>(children[0]!.DeepClone());
        if ((bool)example["isCross"]!)
        {
            example["kind"]!["name"] = "Quiet Harbour"; // made up by chance
        }

        ContractSamples.Check("park",
            ("journal", "ParkJournalEntry[]", "A line of each sort from the park's journal, as somebody from its zone reads it.", new JsonArray(
                [.. journal.Where(entry => !(bool)entry!["isCross"]!).DistinctBy(entry => (string)entry!["what"]!).Select(entry => entry!.DeepClone())])),
            ("there", "LivingPark", "Another park of the gardener's zone, where they aren't today, with only three of its plants.", Short(there)),
            ("child", "WildPlant", "A wild plant whose seed came from there.", example),
            ("parks", "ParkEntry[]", "Every living park there is.", new JsonArray(list.AsArray().Single(entry => (string)entry!["region"]! == region.Region.Code)!.DeepClone())),
            ("park", "CurrentPark", "The park of the gardener's region, with only three of its plants.", new JsonObject { ["park"] = Short(after) }),
            ("elsewhere", "LivingPark", "The same park, seen by somebody from another region.", Short(seen)),
            ("fromPark", "Gifts", "A seed from there in the drawer.", gifts[0]!.DeepClone()));

        // One that bears the pod, and two others.
        JsonNode Short(JsonNode park)
        {
            var copy = park.DeepClone();
            var all = copy["plants"]!.AsArray().ToList();
            var bearer = all.FirstOrDefault(plant => plant!["pods"]!.AsArray().Any(each => (string)each!["id"]! == (string)pod["id"]!)) ?? all[0];
            copy["plants"] = new JsonArray([.. all.Where(plant => plant == bearer).Concat(all.Where(plant => plant != bearer && plant!["pods"]!.AsArray().Count == 0).Take(2)).Select(plant => plant!.DeepClone())]);
            return copy;
        }

        static List<JsonNode> Ripe(JsonNode park) => [.. park["plants"]!.AsArray().SelectMany(plant => plant!["pods"]!.AsArray()).Where(pod => (bool)pod!["isRipe"]!).Select(pod => pod!)];

        static Task<HttpResponseMessage> WaterAsync(HttpClient page, int bed) => page.PostAsJsonAsync($"/api/park/beds/{bed}/water", new { requestId = Guid.NewGuid() }, Token);

        static Task<HttpResponseMessage> WaterThereAsync(HttpClient page, string region, int bed) =>
            page.PostAsJsonAsync($"/api/parks/{region}/beds/{bed}/water", new { requestId = Guid.NewGuid() }, Token);

        static Task<HttpResponseMessage> TakeAsync(HttpClient page, Guid pod, Guid? request = null) =>
            page.PostAsJsonAsync($"/api/park/pods/{pod}/take", new { requestId = request ?? Guid.NewGuid() }, Token);
    }
}
