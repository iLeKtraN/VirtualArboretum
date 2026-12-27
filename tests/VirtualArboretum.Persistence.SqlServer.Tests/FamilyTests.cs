using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Tests.Genetics;
using VirtualArboretum.Tests.Shared;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>Family trees and varieties (docs/spec/phase-3.md, F25 to F28), with a real SQL Server.</summary>
public class FamilyTests(TestDatabase database)
{
    private readonly TestClock _clock = new(new DateTimeOffset(2027, 5, 10, 8, 20, 0, TimeSpan.Zero));

    // F26 to F28, from the first seed to a named one.
    [Fact]
    public async Task ALineThatComesTrueIsNamedAndItsSeedsCarryTheName()
    {
        await database.AddFounderAsync("line-lamp", PureWith("LUM=L"));
        var gardener = await database.AddGardenerAsync();
        var start = (await Store().PlantFounderAsync(gardener, "line-lamp", 1, cancellationToken: Token)).PublicId!.Value;
        Assert.Null((await Families.ReadAsync(gardener, start, Token))!.Line);
        await LiveUntilAsync(gardener, LifeStage.Flowering, start);
        await PollinateItselfAsync(gardener, start, 2);
        var seeds = await HarvestAsync(gardener, start);

        // Four in the greenhouse at a time.
        List<Guid> first = [.. await GrowAsync(gardener, seeds[..4]), .. await GrowAsync(gardener, seeds[4..5])];
        var line = (await Families.ReadAsync(gardener, first[0], Token))!.Line;
        Assert.Equal((LineState.Growing, 5, 0, null), (line!.State, line.First, line.Second, line.Like));
        Assert.Empty(line.Waiting);
        Assert.Equal(VarietyOutcome.NotReady, await Families.NameLineAsync(gardener, first[0], "Too Early", Token));
        var next = _harvest.Values.SelectMany(pods => pods).ToList();
        List<Guid> second = [.. await GrowAsync(gardener, next[..4]), .. await GrowAsync(gardener, next[4..5])];

        // One of them looks different: the line isn't true. It is only pretended, by lending it other genes for a moment.
        Assert.Equal(LineState.Ready, (await Families.ReadAsync(gardener, second[0], Token))!.Line!.State);
        await LendGenesAsync(second[1], "annual-02", async () =>
            Assert.Equal(LineState.NotAlike, (await Families.ReadAsync(gardener, second[0], Token))!.Line!.State));

        var other = await database.AddGardenerAsync();
        Assert.Equal(VarietyOutcome.NoSuchPlant, await Families.NameLineAsync(other, second[0], "Mine", Token));
        Assert.Equal(LineState.Ready, (await Families.ReadAsync(gardener, start, Token))!.Line!.State);
        Assert.All(
            await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => Families.NameLineAsync(gardener, second[0], "Lantern", Token))),
            outcome => Assert.True(outcome is VarietyOutcome.Named or VarietyOutcome.NameIsTaken));

        // It started from one that looks the same, so that carries the name too.
        foreach (var plant in (Guid[])[start, .. first, .. second])
        {
            Assert.Equal("line-lamp 'Lantern'", (await Garden.FindPlantAsync(gardener, plant, Token))!.Kind.Name);
        }

        Assert.Null((await Families.ReadAsync(gardener, second[0], Token))!.Line);
        Assert.Equal(
            """{"flower_colour":"red","petal_form":"single","leaf_form":"cupped","has_glands":false,"traits":["LUM"]}""",
            await database.ScalarAsync("SELECT looks FROM dbo.variety WHERE gardener_id = @gardener;", ("@gardener", gardener)));

        // Seeds from before the naming carry it as well, until a seedling turns out to look different.
        Assert.All(await Seeds.ListBredAsync(gardener, Token), bred => Assert.Equal("Lantern", bred.Origin.Kind.Variety!.Name));
        var (true1, false1) = (await SowAsync(gardener, next[5]), await SowAsync(gardener, next[6]));
        Assert.Equal("Lantern", (await Garden.FindPlantAsync(gardener, false1, Token))!.Kind.Variety!.Name);
        await database.RowsAsync(
            "UPDATE dbo.plant SET genome_id = (SELECT genome_id FROM dbo.founder WHERE code = 'annual-02') WHERE public_id = @plant;", ("@plant", false1));
        await LiveUntilAsync(gardener, LifeStage.Seeding, true1, false1);
        Assert.NotNull((await Garden.FindPlantAsync(gardener, true1, Token))!.Kind.Variety);
        Assert.Null((await Garden.FindPlantAsync(gardener, false1, Token))!.Kind.Variety);
        Assert.Equal("line-lamp 'Lantern'", Assert.Single((await Garden.ListPodsAsync(gardener, true1, Token))[true1]).Seeds.Name);
        Assert.Null(Assert.Single((await Garden.ListPodsAsync(gardener, false1, Token))[false1]).Seeds.Variety);

        // Its name can be changed, but no other gardener can.
        var variety = (await Garden.FindPlantAsync(gardener, start, Token))!.Kind.Variety!;
        Assert.Equal(VarietyOutcome.NoSuchVariety, await Families.RenameAsync(other, variety.Id, "Mine", Token));
        Assert.Equal(VarietyOutcome.Named, await Families.RenameAsync(gardener, variety.Id, "Lamplight", Token));
        Assert.Equal("Lamplight", (await Garden.FindOriginAsync(true1, Token))!.Kind.Variety!.Name);

        // Three generations each way, each in flower.
        var family = (await Families.ReadAsync(gardener, start, Token))!;
        Assert.Equal(13, family.Plants.Count);
        Assert.All(family.Plants, relative => Assert.True(relative.InFlower!.Looks.Flowers.Opened >= 1));
        Assert.All(family.Plants.Where(relative => relative.Plant.PublicId != false1), relative => Assert.Equal(["LUM"], relative.Traits));
        Assert.Null(family.Plants[0].Parents);
        Assert.Equal((start, start, false), (family.Plants[1].Parents!.Seed.Id, family.Plants[1].Parents!.Pollen!.Id, family.Plants[1].Parents!.IsPollenUnknown));
        Assert.Contains(true1, (await Families.ReadAsync(gardener, true1, Token))!.Plants.Select(relative => relative.Plant.PublicId));
        Assert.Null(await Families.ReadAsync(other, start, Token));
    }

    // F26: the kinds from the shelf come true too, and have a name. A trait that only some have shown is told, but changes nothing (ADR 0036, 6b).
    [Fact]
    public async Task ALineThatLooksLikeAKindIsNoVariety()
    {
        await database.AddFounderAsync("line-plain", PureWith("TCH=T"));
        var gardener = await database.AddGardenerAsync();
        var start = (await Store().PlantFounderAsync(gardener, "line-plain", 1, cancellationToken: Token)).PublicId!.Value;
        await LiveUntilAsync(gardener, LifeStage.Flowering, start);
        await PollinateItselfAsync(gardener, start, 2);
        var seeds = await HarvestAsync(gardener, start);
        await GrowAsync(gardener, seeds[..4], touched: 2);
        await GrowAsync(gardener, seeds[4..5]);
        var next = _harvest.Values.SelectMany(pods => pods).ToList();
        List<Guid> second = [.. await GrowAsync(gardener, next[..4], touched: 1), .. await GrowAsync(gardener, next[4..5])];

        var line = (await Families.ReadAsync(gardener, second[4], Token))!.Line!;
        Assert.Equal([new TraitCount("TCH", 3)], line.Waiting);
        Assert.Equal((LineState.LooksLikeAnother, 5, 5), (line.State, line.First, line.Second));
        Assert.NotNull(line.Like);
        Assert.Equal(VarietyOutcome.NotReady, await Families.NameLineAsync(gardener, second[4], "Copy", Token));
    }

    // F25 and ADR 0036, B19.
    [Fact]
    public async Task AFamilyKeepsAnUnknownParentToItself()
    {
        var gardener = await database.AddGardenerAsync();
        var amber = (await Store().PlantFounderAsync(gardener, "annual-03", 1, cancellationToken: Token)).PublicId!.Value;
        await LiveUntilAsync(gardener, LifeStage.Vegetative, amber);
        var white = (await Store().PlantFounderAsync(gardener, "annual-02", 1, cancellationToken: Token)).PublicId!.Value;
        await LiveUntilAsync(gardener, LifeStage.Flowering, white, amber);
        await Store().PollinateAsync(gardener, new FlowerChoice(white), new FlowerChoice(amber), Guid.NewGuid(), Token);
        var child = await SowAsync(gardener, (await HarvestAsync(gardener, white, clear: false))[0]);

        Assert.Equal([amber, white, child], (await TreeAsync(child)).Select(relative => relative.Plant.PublicId));
        Assert.Equal([amber, child], (await TreeAsync(amber)).Select(relative => relative.Plant.PublicId));
        Assert.Null((await TreeAsync(child))[^1].InFlower);
        Assert.NotNull((await TreeAsync(child))[0].InFlower);

        await database.RowsAsync("UPDATE dbo.bred_cross SET identified_at = NULL WHERE gardener_id = @gardener;", ("@gardener", gardener));
        Assert.Equal([amber], (await TreeAsync(amber)).Select(relative => relative.Plant.PublicId));
        var tree = await TreeAsync(child);
        Assert.Equal([white, child], tree.Select(relative => relative.Plant.PublicId));
        Assert.Equal((white, null, true), (tree[1].Parents!.Seed.Id, tree[1].Parents!.Pollen, tree[1].Parents!.IsPollenUnknown));
        Assert.Null((await Families.ReadAsync(gardener, child, Token))!.Line);

        async Task<IReadOnlyList<Relative>> TreeAsync(Guid plant) => (await Families.ReadAsync(gardener, plant, Token))!.Plants;
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    // The pods of the last plants grown, one entry for each seed.
    private readonly Dictionary<Guid, List<Guid>> _harvest = [];

    private GardenStore Garden => new(database.ConnectionString);

    private SeedStore Seeds => new(database.ConnectionString, TestDatabase.World, SeedStoreTests.Shelf, _clock);

    private Families Families => new(
        database.ConnectionString, Garden, new Herbarium(database.ConnectionString, Garden, Store(), TestDatabase.World), TestDatabase.World, _clock);

    private PlantStore Store() => new(database.ConnectionString, TestDatabase.World, _clock);

    // The first founder has other forms and colours hidden in it. This one hasn't.
    private static Genome PureWith(params string[] changes)
    {
        var strand = TestGenetics.Change(TestGenetics.FounderStrands[0], changes);
        return Genome.FromStrands(strand, strand, TestGenetics.Catalogue);
    }

    // A seedling with the genes of its seed parent, so that no mutation gets in the way of what is tested.
    private async Task<Guid> SowAsync(long gardener, Guid pod)
    {
        var plant = (await Store().PlantBredAsync(gardener, pod, 1, cancellationToken: Token)).PublicId!.Value;
        await database.RowsAsync("""
            UPDATE dbo.plant
            SET genome_id = (SELECT p.genome_id FROM dbo.pollination AS o JOIN dbo.plant AS p ON p.plant_id = o.plant_id WHERE o.public_id = @pod)
            WHERE public_id = @plant;
            """, ("@plant", plant), ("@pod", pod));
        return plant;
    }

    private async Task PollinateItselfAsync(long gardener, Guid plant, int times)
    {
        for (var i = 0; i < times; i++)
        {
            Assert.Equal(
                PollinationOutcome.Pollinated, await Store().PollinateAsync(gardener, new FlowerChoice(plant), new FlowerChoice(plant), Guid.NewGuid(), Token));
        }
    }

    // Until they have pods, whose seeds are kept. Then their places are free again.
    private async Task<List<Guid>> GrowAsync(long gardener, IEnumerable<Guid> pods, int touched = 0)
    {
        var plants = new List<Guid>();
        foreach (var pod in pods)
        {
            plants.Add(await SowAsync(gardener, pod));
        }

        if (touched > 0)
        {
            await LiveUntilAsync(gardener, LifeStage.Vegetative, [.. plants]);
            foreach (var plant in plants[..touched])
            {
                await Store().RecordCareAsync(plant, CareAction.Touch, Guid.NewGuid(), Token);
            }
        }

        await LiveUntilAsync(gardener, LifeStage.Seeding, [.. plants]);
        foreach (var plant in plants)
        {
            _harvest[plant] = await HarvestAsync(gardener, plant);
        }

        return plants;
    }

    private async Task<List<Guid>> HarvestAsync(long gardener, Guid plant, bool clear = true)
    {
        await LiveUntilAsync(gardener, LifeStage.Seeding, plant);
        var pods = (await Garden.ListPodsAsync(gardener, plant, Token))[plant].ToList();
        foreach (var pod in pods)
        {
            Assert.Equal(KeepingOutcome.Kept, await Store().KeepSeedsAsync(gardener, plant, pod.Id, [1, 2, 3], Token));
        }

        if (clear)
        {
            await Store().ClearAsync(plant, Token);
        }

        return [.. pods.SelectMany(pod => Enumerable.Repeat(pod.Id, 3))];
    }

    private async Task LendGenesAsync(Guid plant, string founder, Func<Task> work)
    {
        var own = (long)(await database.ScalarAsync("SELECT genome_id FROM dbo.plant WHERE public_id = @plant;", ("@plant", plant)))!;
        await database.RowsAsync($"UPDATE dbo.plant SET genome_id = (SELECT genome_id FROM dbo.founder WHERE code = '{founder}') WHERE public_id = @plant;", ("@plant", plant));
        await work();
        await database.RowsAsync("UPDATE dbo.plant SET genome_id = @own WHERE public_id = @plant;", ("@plant", plant), ("@own", own));
    }

    // Well kept, until all of them are that far.
    private async Task LiveUntilAsync(long gardener, LifeStage stage, params Guid[] plants)
    {
        for (var step = 0; step < 90; step++)
        {
            await Store().CareForAllAsync(gardener, CareAction.Water, Guid.NewGuid(), Token);
            await Store().CareForAllAsync(gardener, CareAction.Feed, Guid.NewGuid(), Token);
            var isThere = true;
            foreach (var plant in plants)
            {
                isThere &= (await Store().CatchUpAsync(plant, Token))!.Plant.Stage >= stage;
            }

            if (isThere)
            {
                return;
            }

            _clock.Now += TimeSpan.FromHours(12);
        }

        Assert.Fail($"They didn't get to {stage}.");
    }
}
