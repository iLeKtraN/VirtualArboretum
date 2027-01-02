using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api.Tests;

/// <summary>Giving seeds and letting them go, as the page does it (docs/spec/phase-4.md, M23 to M27 and M29b; ADR 0048).</summary>
public sealed partial class ApiTests
{
    // Z6.
    [Fact]
    public async Task SeedsAreGivenAndSownElsewhere()
    {
        // Nobody can be given seeds before they chose so, and without a name nobody would know from whom.
        await SignInAsync(_page, Password);
        var (ben, benId) = await VisitorAsync();
        Assert.Null((await GetAsync("/api/gifts/taking"))["isOn"]);
        Assert.DoesNotContain(benId, await PeopleAsync());
        Assert.Equal(HttpStatusCode.NoContent, await TakeAsync(ben, true));
        Assert.Contains(benId, await PeopleAsync());
        var (pod, white, cross) = await BreedAsync();
        Assert.Equal(HttpStatusCode.Conflict, await TakeAsync(_page, true));
        Assert.Equal(HttpStatusCode.Conflict, await GiveAsync(new { to = benId, pod, requestId = Guid.NewGuid() }));
        await RenameAsync(_page, $"Ada {_gardener}");
        await _page.PutAsJsonAsync($"/api/crosses/{cross}/name", new { name = "Harbour Light" }, Token);
        Assert.Equal(HttpStatusCode.NoContent, await TakeAsync(_page, false));
        Assert.False((bool)(await GetAsync("/api/gifts/taking"))["isOn"]!);

        foreach (var wrong in new object[]
        {
            new { to = benId, requestId = Guid.NewGuid() }, new { to = benId, pod, seed = "annual-01", requestId = Guid.NewGuid() },
            new { to = benId, pod, count = 4, requestId = Guid.NewGuid() }, new { to = benId, pod, count = 0, requestId = Guid.NewGuid() },
            new { to = benId, seed = "nothing", requestId = Guid.NewGuid() },
        })
        {
            Assert.Equal(HttpStatusCode.BadRequest, await GiveAsync(wrong));
        }

        Assert.Equal(HttpStatusCode.NotFound, await GiveAsync(new { to = Guid.NewGuid(), pod, requestId = Guid.NewGuid() }));
        Assert.Equal(HttpStatusCode.NoContent, await GiveAsync(new { to = benId, pod, count = 2, requestId = Guid.NewGuid() }));
        Assert.Equal(HttpStatusCode.Conflict, await GiveAsync(new { to = benId, pod, count = 2, requestId = Guid.NewGuid() }));
        Assert.Equal(1, (int)(await GetAsync("/api/seeds/bred"))[0]!["inDrawer"]!);
        Assert.Equal([1, 2], (await GetAsync($"/api/garden/{white}"))["plant"]!["pods"]!.AsArray().Single(each => (Guid)each!["id"]! == pod)!["given"]!.AsArray().Select(seed => (int)seed!));

        // The last one is let go. Sent again it changes nothing.
        for (var i = 0; i < 2; i++)
        {
            Assert.Equal(HttpStatusCode.NoContent, (await _page.PostAsJsonAsync("/api/seeds/let-go", new { pod }, Token)).StatusCode);
        }

        Assert.Empty((await GetAsync("/api/seeds/bred")).AsArray());
        Assert.Equal(HttpStatusCode.BadRequest, (await _page.PostAsJsonAsync("/api/seeds/let-go", new { pod, keep = -1 }, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _page.PostAsJsonAsync("/api/seeds/let-go", new { pod = Guid.NewGuid() }, Token)).StatusCode);

        // In the other garden.
        var drawer = await ReadAsync(await ben.GetAsync("/api/gifts", Token));
        var gift = Assert.Single(drawer.AsArray())!["gift"]!;
        Assert.Equal((2, "Harbour Light", "bred"), ((int)drawer[0]!["inDrawer"]!, (string)gift["kind"]!["name"]!, (string)gift["source"]!));
        Assert.NotNull(gift["seedParent"]!["looks"]!["flowers"]);
        Assert.Contains((await ReadAsync(await ben.GetAsync("/api/notices", Token)))["notices"]!.AsArray(), notice => (string)notice!["kind"]! == "seed_given");
        var planted = await ReadAsync(await ben.PostAsJsonAsync("/api/garden", new { gift = (Guid)gift["id"]!, name = "From Ada" }, Token));
        var plant = (Guid)planted["plant"]!["id"]!;
        await database.RowsAsync( // what it inherits is left to chance, and the sample should stay the same
            "UPDATE dbo.plant SET genome_id = (SELECT genome_id FROM dbo.founder WHERE code = 'annual-02'), random_seed = 1 WHERE public_id = @plant;", ("@plant", plant));
        var journal = await ReadAsync(await ben.GetAsync($"/api/plants/{plant}", Token));
        Assert.Equal((Guid)gift["id"]!, (Guid)journal["gift"]!["id"]!);
        Assert.True((bool)journal["plant"]!["isGift"]!);
        var family = await ReadAsync(await ben.GetAsync($"/api/plants/{plant}/family", Token));
        Assert.Equal((Guid)gift["id"]!, (Guid)Assert.Single(family["plants"]!.AsArray())!["gift"]!["id"]!);
        Assert.Equal(HttpStatusCode.Conflict, (await ben.PutAsJsonAsync($"/api/crosses/{(Guid)gift["kind"]!["cross"]!["id"]!}/name", new { name = "Mine" }, Token)).StatusCode);

        // Z5: a parent on a label can't be opened, and the giver's own plant is as closed as ever.
        Assert.Equal(HttpStatusCode.NotFound, (await ben.GetAsync($"/api/plants/{white}", Token)).StatusCode);

        // A visitor is told who named the cross, and not that it was a gift (G12).
        await ben.PutAsJsonAsync("/api/garden/open", new { isOpen = true }, Token);
        var visited = Assert.Single((await VisitAsync(_page, benId))["plants"]!.AsArray())!;
        Assert.Equal($"Ada {_gardener}", (string)visited["crossNamedBy"]!);
        Assert.DoesNotContain("gift", visited.ToJsonString(), StringComparison.OrdinalIgnoreCase);

        ContractSamples.Check("gifts",
            ("gifts", "Gifts[]", "Two seeds that a friend bred, in the drawer.", Anonymous(drawer)),
            ("people", "SeedTaker[]", "Who can be given seeds.", new JsonArray(Anonymous((await GetAsync("/api/gifts/people")).AsArray().Single(each => (Guid)each!["id"]! == benId)!.DeepClone()))),
            ("taking", "Taking", "Whether others can give one seeds.", await GetAsync("/api/gifts/taking")),
            ("journal", "Journal", "The journal of a plant from a gift, just after it was sown.", Anonymous(journal)),
            ("family", "Family", "Its family, which ends at the label.", Anonymous(family)),
            ("visited", "VisitedPlant", "The same plant as a visitor sees it.", Anonymous(visited)));

        static JsonNode Anonymous(JsonNode answer) => JsonNode.Parse(NumberedName().Replace(answer.ToJsonString(), "$1"))!;

        async Task<IEnumerable<Guid>> PeopleAsync() => (await GetAsync("/api/gifts/people")).AsArray().Select(each => (Guid)each!["id"]!);

        async Task<HttpStatusCode> GiveAsync(object body) => (await _page.PostAsJsonAsync("/api/gifts", body, Token)).StatusCode;

        static async Task<HttpStatusCode> TakeAsync(HttpClient page, bool isOn) => (await page.PutAsJsonAsync("/api/gifts/taking", new { isOn }, Token)).StatusCode;
    }

    // M33 of Phase 4. As if an insect had brought the pollen from a wild plant of a kind that the gardener has never met.
    [Fact]
    public async Task PollenFromOutsideIsToldOnceItsKindHasBeenMet()
    {
        await SignInAsync(_page, Password);
        var (pod, white, cross) = await BreedAsync();
        await _page.PutAsJsonAsync($"/api/crosses/{cross}/name", new { name = "Evening Lantern" }, Token); // in place of a made-up one
        await database.RowsAsync("""
            DECLARE @pollination bigint = (SELECT pollination_id FROM dbo.pollination WHERE public_id = @pod);
            INSERT dbo.outside_pollen (pollination_id, kind_code, genome, catalogue_version, region_code, region_name, week_start, plant_number)
            SELECT @pollination, 'annual-03', g.sequence, g.catalogue_version, '8328d5fffffffff', N'Seattle', '2027-03-08', 7
            FROM dbo.founder AS f JOIN dbo.genome AS g ON g.genome_id = f.genome_id WHERE f.code = 'annual-03';
            UPDATE dbo.plant SET genome_id = (SELECT genome_id FROM dbo.founder WHERE code = 'annual-02') WHERE gardener_id = @id;
            BEGIN TRANSACTION;
            DISABLE TRIGGER dbo.trg_pollination_immutable ON dbo.pollination;
            UPDATE dbo.pollination SET way_code = 'by_insects', pollen_plant_id = NULL WHERE pollination_id = @pollination;
            ENABLE TRIGGER dbo.trg_pollination_immutable ON dbo.pollination;
            COMMIT;
            UPDATE dbo.bred_cross SET identified_at = NULL WHERE gardener_id = @id;
            """, ("@pod", pod), ("@id", _gardener));
        var hidden = (await PodAsync())!;
        Assert.Equal("""{"kind":null,"region":null,"cross":null,"isFromPark":false,"name":null}""", hidden["outside"]!.ToJsonString());
        Assert.Null(hidden["pollen"]);

        var child = (Guid)(await PostAsync("/api/garden", new { pod }))["plant"]!["id"]!;
        await database.RowsAsync( // what it inherits is left to chance, and the sample should stay the same
            "UPDATE dbo.plant SET genome_id = (SELECT genome_id FROM dbo.founder WHERE code = 'annual-02'), random_seed = 1 WHERE public_id = @plant;", ("@plant", child));
        for (var step = 0; !(bool)(await GetAsync($"/api/garden/{child}"))["plant"]!["openFlowers"]!["plant"]!; step++)
        {
            Assert.True(step < 90);
            _clock.Now += TimeSpan.FromHours(12);
            await PostAsync("/api/garden/care", new { action = "water", requestId = Guid.NewGuid() });
            await PostAsync("/api/garden/care", new { action = "feed", requestId = Guid.NewGuid() });
        }

        var refused = await PostAsync($"/api/garden/{child}/identify", new { });
        Assert.Equal((null, true), (refused["newCross"], (bool)refused["isKindUnknown"]!));
        var before = (await GetAsync($"/api/plants/{child}"))["origin"]!;
        Assert.Equal("""{"kind":null,"region":null,"cross":null,"isFromPark":false,"name":null}""", before["outside"]!.ToJsonString());

        Assert.Equal(HttpStatusCode.BadRequest, (await _page.PostAsJsonAsync("/api/kinds/seen", new { }, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _page.PostAsJsonAsync("/api/kinds/seen", new { kinds = new[] { "annual-03" } }, Token)).StatusCode);
        var identified = await PostAsync($"/api/garden/{child}/identify", new { });
        Assert.Equal(("Tall amber", false), ((string)identified["plant"]!["kind"]!["cross"]!["parents"]![1]!, (bool)identified["isKindUnknown"]!));
        var known = (await PodAsync())!;
        Assert.Equal("""{"kind":{"code":"annual-03","name":"Tall amber"},"region":"Seattle","cross":null,"isFromPark":false,"name":"Tall amber"}""", known["outside"]!.ToJsonString());
        ContractSamples.Check("outside",
            ("podBefore", "Pod", "A pod whose pollen an insect brought from a wild plant, before its cross is identified.", hidden),
            ("podAfter", "Pod", "The same pod afterwards.", known),
            ("refused", "Identified", "Identifying it is refused, because the gardener has never met that kind.", refused),
            ("identified", "Identified", "Once they have, it is identified.", identified),
            ("journal", "Journal", "The journal of the plant from such a seed.", await GetAsync($"/api/plants/{child}")),
            ("bearer", "Journal", "The journal of the plant that bore the pod.", await GetAsync($"/api/plants/{white}")),
            ("family", "Family", "The family of the plant from such a seed.", await GetAsync($"/api/plants/{child}/family")));

        async Task<JsonNode?> PodAsync() => (await GetAsync($"/api/garden/{white}"))["plant"]!["pods"]!.AsArray().Single(each => (Guid)each!["id"]! == pod)!.DeepClone();
    }

    [GeneratedRegex(@"\b(Ada|Guest) \d+")]
    private static partial Regex NumberedName();

    // White with amber's pollen, and all three seeds of the pod in the drawer.
    private async Task<(Guid Pod, Guid White, Guid Cross)> BreedAsync()
    {
        var plants = _program.Services.GetRequiredService<PlantStore>();
        var amber = (await plants.PlantFounderAsync(_gardener, "annual-03", 1, cancellationToken: Token)).PublicId!.Value;
        await LiveUntilAsync(garden => (string)Find(garden, amber)["stage"]! == "vegetative");
        var white = (await plants.PlantFounderAsync(_gardener, "annual-02", 1, name: "Old White", cancellationToken: Token)).PublicId!.Value;
        await LiveUntilAsync(garden => new[] { white, amber }.All(id => (bool)Find(garden, id)["openFlowers"]!["plant"]!));
        var pollinated = await PostAsync($"/api/garden/{white}/pollen", new { from = amber, requestId = Guid.NewGuid() });
        var pod = (Guid)pollinated["plant"]!["pods"]!.AsArray()[^1]!["id"]!;
        await LiveUntilAsync(garden => (bool)Find(garden, white)["pods"]!.AsArray().Single(each => (Guid)each!["id"]! == pod)!["isRipe"]!);
        await PostAsync($"/api/garden/{white}/pods/{pod}/seeds", new { seeds = new[] { 1, 2, 3 } });
        return (pod, white, (Guid)pollinated["newCross"]!["id"]!);

        static JsonNode Find(JsonNode garden, Guid plant) => garden["plants"]!.AsArray().Single(each => (Guid)each!["id"]! == plant)!;

        async Task LiveUntilAsync(Func<JsonNode, bool> isSo)
        {
            while (!isSo(await GetAsync("/api/garden")))
            {
                Assert.True(_clock.Now < Morning.AddDays(60));
                _clock.Now += TimeSpan.FromHours(12);
                await PostAsync("/api/garden/care", new { action = "water", requestId = Guid.NewGuid() });
                await PostAsync("/api/garden/care", new { action = "feed", requestId = Guid.NewGuid() });
            }
        }
    }
}
