using Microsoft.Data.SqlClient;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Tests.Genetics;
using VirtualArboretum.Tests.Shared;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>Pollen, pods, bred seeds and their names (docs/spec/phase-3.md, F14 to F24), with a real SQL Server.</summary>
public class PodTests(TestDatabase database)
{
    private readonly TestClock _clock = new(new DateTimeOffset(2027, 5, 10, 8, 20, 0, TimeSpan.Zero));

    // F14, F17, F20, F21, F24 and C8.
    [Fact]
    public async Task TwoKindsAreCrossedAndTheirSeedIsSown()
    {
        var gardener = await database.AddGardenerAsync();
        var amber = await PlantAsync(gardener, "annual-03", "Bert"); // slower, so it gets a head start
        await LiveUntilAsync(LifeStage.Vegetative, gardener, amber);
        var white = await PlantAsync(gardener, "annual-02");
        Assert.Equal(PollinationOutcome.NoOpenFlower, await PollinateAsync(gardener, white, amber));
        await LiveUntilAsync(LifeStage.Flowering, gardener, white, amber);

        var request = Guid.NewGuid();
        Assert.Equal(PollinationOutcome.Pollinated, await PollinateAsync(gardener, white, amber, request));
        Assert.Equal(PollinationOutcome.Pollinated, await PollinateAsync(gardener, white, amber, request)); // the first answer got lost
        var pod = Assert.Single(await PodsAsync(gardener, white));
        Assert.Equal((1, amber, "Bert", PollinationWay.ByHand), (pod.Number, pod.Pollen!.Id, pod.Pollen.Name, pod.Way));
        Assert.Empty(await PodsAsync(gardener, amber));
        Assert.Contains("\"side\":\"received\",\"other\":\"Bert\"", Assert.Single(await PollenInJournalAsync(gardener, white)));
        Assert.Contains("\"side\":\"gave\",\"other\":\"White button\"", Assert.Single(await PollenInJournalAsync(gardener, amber)));

        Assert.Equal(KeepingOutcome.NotRipe, await KeepAsync(gardener, white, pod.Id, 1));
        await LiveUntilAsync(LifeStage.Seeding, gardener, white);
        Assert.Equal(PollinationOutcome.NoOpenFlower, await PollinateAsync(gardener, white, amber));
        Assert.Equal(PollinationOutcome.NoPollen, await PollinateAsync(gardener, amber, white));

        // Nobody looks for a month, and both die. The seeds are still there.
        _clock.Now += TimeSpan.FromDays(30);
        Assert.False((await Store().CatchUpAsync(white, Token))!.Plant.IsAlive);
        Assert.Equal(KeepingOutcome.Kept, await KeepAsync(gardener, white, pod.Id, 1, 3));
        Assert.Equal(KeepingOutcome.Kept, await KeepAsync(gardener, white, pod.Id, 3));
        Assert.Equal([1, 3], Assert.Single(await PodsAsync(gardener, white)).Kept);

        var kept = Assert.Single(await Seeds.ListBredAsync(gardener, Token));
        Assert.Equal((2, 1), (kept.InDrawer, kept.Origin.Kind.Generation));
        var cross = (await Crossings.FindNewAsync(white, request, Token))!;
        Assert.Equal(cross, kept.Origin.Kind.Cross);
        Assert.Equal(("White button", "Tall amber"), (cross.SeedParent, cross.PollenParent));
        Assert.Equal((new PlantLabel(white, "White button"), new PlantLabel(amber, "Bert")), (kept.Origin.SeedParent, kept.Origin.PollenParent));

        // The genes are those that the hidden number settled when the pollen came.
        var randomSeed = (long)(await database.ScalarAsync("SELECT random_seed FROM dbo.pollination WHERE public_id = @pod;", ("@pod", pod.Id)))!;
        var genomes = await database.RowsAsync("""
            SELECT g.sequence FROM dbo.bred_seed AS b JOIN dbo.genome AS g ON g.genome_id = b.genome_id
            JOIN dbo.pollination AS o ON o.pollination_id = b.pollination_id WHERE o.public_id = @pod ORDER BY b.seed_number;
            """, ("@pod", pod.Id));
        Assert.Equal(
            new[] { 1, 3 }.Select(number => Inheritance.Cross(
                TestGenetics.Kind("annual-02"), TestGenetics.Kind("annual-03"), TestGenetics.BreedingCatalogue, Pods.SeedOf(randomSeed, number)).CanonicalText),
            genomes.Select(row => (string)row[0]));

        // Sowing uses one up. The parents are remembered after they are cleared.
        var child = (await Store().PlantBredAsync(gardener, pod.Id, 1, cancellationToken: Token)).PublicId!.Value;
        await Store().ClearAsync(white, Token);
        Assert.Equal(1, Assert.Single(await Seeds.ListBredAsync(gardener, Token)).InDrawer);
        Assert.Equal(cross, (await Garden.FindPlantAsync(gardener, child, Token))!.Kind.Cross);
        Assert.Equal(white, (await Garden.FindOriginAsync(child, Token))!.SeedParent.Id);
        Assert.Null(await Garden.FindOriginAsync(amber, Token));
        Assert.Equal(KeepingOutcome.NoSuchPod, await KeepAsync(gardener, white, pod.Id, 2));

        // Its own offspring is the same cross, whatever it looks like.
        await LiveUntilAsync(LifeStage.Seeding, gardener, child);
        var own = Assert.Single(await PodsAsync(gardener, child));
        Assert.Equal((child, PollinationWay.ByItself), (own.Pollen!.Id, own.Way));
        await KeepAsync(gardener, child, own.Id, 2);
        var second = (await Seeds.ListBredAsync(gardener, Token))[0].Origin.Kind;
        Assert.Equal((2, cross), (second.Generation, second.Cross));
        Assert.True((await Store().ReplayAsync(child, Token))!.IsExact);

        // Nobody else gets at any of it.
        var other = await database.AddGardenerAsync();
        Assert.Empty(await Seeds.ListBredAsync(other, Token));
        Assert.Equal(KeepingOutcome.NoSuchPod, await KeepAsync(other, child, own.Id, 1));
        Assert.Equal(PollinationOutcome.NoSuchPlant, await PollinateAsync(other, child, child));
        Assert.Equal(PlantingOutcome.NotInDrawer, (await Store().PlantBredAsync(other, own.Id, 1, cancellationToken: Token)).Outcome);
    }

    // F24.
    [Fact]
    public async Task ACrossIsNamedOnceForItsParents()
    {
        var gardener = await database.AddGardenerAsync();
        var amber = await PlantAsync(gardener, "annual-03");
        await LiveUntilAsync(LifeStage.Vegetative, gardener, amber);
        var white = await PlantAsync(gardener, "annual-02");
        await LiveUntilAsync(LifeStage.Flowering, gardener, white, amber);

        // Both ways at the same time, and still only one of the two is new.
        var (there, back) = (Guid.NewGuid(), Guid.NewGuid());
        Assert.All(
            await Task.WhenAll(PollinateAsync(gardener, white, amber, there), PollinateAsync(gardener, amber, white, back)),
            outcome => Assert.Equal(PollinationOutcome.Pollinated, outcome));
        var isNew = new[] { await Crossings.FindNewAsync(white, there, Token), await Crossings.FindNewAsync(amber, back, Token) };
        var cross = Assert.Single(isNew, found => found is not null)!;
        Assert.Equal(cross.Id, Assert.Single(await PodsAsync(gardener, white)).Seeds.Cross!.Id);
        Assert.Equal(cross.Id, Assert.Single(await PodsAsync(gardener, amber)).Seeds.Cross!.Id);

        Assert.Equal(NamingOutcome.Named, await Crossings.RenameAsync(gardener, cross.Id, "Harvest Song", Token));
        Assert.Equal("Harvest Song", Assert.Single(await PodsAsync(gardener, white)).Seeds.Name);

        // Crossed with one of its parents it is another cross, which names it as it is called now.
        await LiveUntilAsync(LifeStage.Seeding, gardener, white, amber);
        await KeepAsync(gardener, white, Assert.Single(await PodsAsync(gardener, white)).Id, 1);
        var child = (await Store().PlantBredAsync(gardener, Assert.Single(await PodsAsync(gardener, white)).Id, 1, cancellationToken: Token)).PublicId!.Value;
        var parent = await PlantAsync(gardener, "annual-02");
        for (var step = 0; !(await Store().CatchUpAsync(child, Token))!.HasOpenFlower || !(await Store().CatchUpAsync(parent, Token))!.HasOpenFlower; step++)
        {
            Assert.True(step < 90);
            _clock.Now += TimeSpan.FromHours(8);
            await WaterAndFeedAsync(gardener);
        }

        var request = Guid.NewGuid();
        Assert.Equal(PollinationOutcome.Pollinated, await PollinateAsync(gardener, child, parent, request));
        var next = (await Crossings.FindNewAsync(child, request, Token))!;
        Assert.NotEqual(cross.Id, next.Id);
        Assert.Equal(("Harvest Song", "White button"), (next.SeedParent, next.PollenParent));
        Assert.Equal(NamingOutcome.NameIsTaken, await Crossings.RenameAsync(gardener, next.Id, "harvest song", Token));
        Assert.Equal(NamingOutcome.NameIsTaken, await Crossings.RenameAsync(gardener, next.Id, cross.Name, Token)); // it could get that back
        Assert.Equal(NamingOutcome.Named, await Crossings.RenameAsync(gardener, cross.Id, null, Token));
        Assert.Equal(cross.Name, (await Garden.FindPlantAsync(gardener, child, Token))!.Kind.Name);

        var other = await database.AddGardenerAsync();
        Assert.Equal(NamingOutcome.NoSuchCross, await Crossings.RenameAsync(other, cross.Id, "Mine", Token));
    }

    [Fact]
    public void MadeUpNamesDontRepeat()
    {
        var names = Crosses.NamesFrom(500).Take((2 * Crosses.Pairs) + 1).ToList();
        Assert.Equal(names.Count, names.Distinct().Count());
        Assert.All(names, name => Assert.InRange(name.Length, 5, 40));
    }

    // F16, and what comes true.
    [Fact]
    public async Task APlantBearsFourPodsAtMostAndItsOwnSeedKeepsItsKind()
    {
        var gardener = await database.AddGardenerAsync();
        var plant = await PlantAsync(gardener, "annual-01");
        await LiveUntilAsync(LifeStage.Flowering, gardener, plant);
        var outcomes = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => PollinateAsync(gardener, plant, plant)));
        Assert.Equal(4, outcomes.Count(outcome => outcome == PollinationOutcome.Pollinated));
        Assert.Equal(2, outcomes.Count(outcome => outcome == PollinationOutcome.PodsAreFull));

        await LiveUntilAsync(LifeStage.Seeding, gardener, plant);
        var pods = await PodsAsync(gardener, plant);
        Assert.Equal([1, 2, 3, 4], pods.Select(pod => pod.Number));

        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => KeepAsync(gardener, plant, pods[0].Id, 1)));
        Assert.Equal("First annual", Assert.Single(await Seeds.ListBredAsync(gardener, Token)).Origin.Kind.Name);
        var sown = await Task.WhenAll(Enumerable.Range(0, 3).Select(seed => Store().PlantBredAsync(gardener, pods[0].Id, seed, cancellationToken: Token)));
        Assert.Single(sown, result => result.Outcome == PlantingOutcome.Planted);
        Assert.Equal(2, sown.Count(result => result.Outcome == PlantingOutcome.NotInDrawer));
    }

    // B9.
    [Fact]
    public async Task APlantCanRejectItsOwnPollen()
    {
        var strands = Inheritance.Cross(TestGenetics.Founder, TestGenetics.Founder, TestGenetics.BreedingCatalogue, 5).CanonicalText;
        await database.AddFounderAsync("pod-rejects", Genome.Parse(strands.Replace("SLF=A", "SLF=r", StringComparison.Ordinal), TestGenetics.BreedingCatalogue));
        var gardener = await database.AddGardenerAsync();
        var (tried, left) = (await PlantAsync(gardener, "pod-rejects"), await PlantAsync(gardener, "pod-rejects"));
        await LiveUntilAsync(LifeStage.Flowering, gardener, tried, left);

        Assert.Equal(PollinationOutcome.OwnPollenRejected, await PollinateAsync(gardener, tried, tried));
        Assert.Null(Assert.Single(await PodsAsync(gardener, tried)).Number);
        Assert.Equal(PollinationOutcome.Pollinated, await PollinateAsync(gardener, tried, left));
        await LiveUntilAsync(LifeStage.Seeding, gardener, tried, left);
        Assert.Equal([null, 1], (await PodsAsync(gardener, tried)).Select(pod => pod.Number));
        Assert.Null(Assert.Single(await PodsAsync(gardener, left)).Number);
        Assert.Contains("rejected", (await PollenInJournalAsync(gardener, left))[0]);
    }

    // F18.
    [Fact]
    public async Task ABranchPassesOnItsOwnGenes()
    {
        var gardener = await database.AddGardenerAsync();
        var plant = await PlantAsync(gardener, "annual-01", randomSeed: PlantStoreTests.SeedsWithSport.Value[0]);
        await LiveUntilAsync(LifeStage.Flowering, gardener, plant);
        for (var hour = 0; hour < 72 && !(await Store().CatchUpAsync(plant, Token))!.HasOpenFlowerOnBranch; hour++)
        {
            _clock.Now += TimeSpan.FromHours(1);
        }

        var branch = new FlowerChoice(plant, IsOnBranch: true);
        Assert.Equal(PollinationOutcome.Pollinated, await Store().PollinateAsync(gardener, branch, branch, Guid.NewGuid(), Token));
        var pod = Assert.Single(await PodsAsync(gardener, plant));
        Assert.True(pod.IsOnBranch && pod.IsPollenFromBranch);
        await LiveUntilAsync(LifeStage.Seeding, gardener, plant);
        await KeepAsync(gardener, plant, pod.Id, 1);

        var row = Assert.Single(await database.RowsAsync("""
            SELECT g.sequence, own.sequence, o.random_seed FROM dbo.bred_seed AS b JOIN dbo.genome AS g ON g.genome_id = b.genome_id
            JOIN dbo.pollination AS o ON o.pollination_id = b.pollination_id
            JOIN dbo.plant_sport AS s ON s.plant_id = o.plant_id JOIN dbo.genome AS own ON own.genome_id = s.genome_id
            WHERE o.public_id = @pod;
            """, ("@pod", pod.Id)));
        var mutated = Genome.Parse((string)row[1], TestGenetics.Catalogue);
        Assert.Equal(Inheritance.Cross(mutated, mutated, TestGenetics.BreedingCatalogue, Pods.SeedOf((long)row[2], 1)).CanonicalText, row[0]);
    }

    // F23.
    [Fact]
    public async Task APlantFromBeforeThereWerePodsLeavesOneInTheDrawer()
    {
        var gardener = await database.AddGardenerAsync();
        var plant = await PlantAsync(gardener, "annual-01");
        await LiveUntilAsync(LifeStage.Seeding, gardener, plant);
        await database.RowsAsync("""
            -- Its pod goes to someone else's plant. Deleting it would look through every plant, which other tests hold.
            DECLARE @id bigint, @gardener bigint, @other bigint;
            SELECT @id = plant_id, @gardener = gardener_id FROM dbo.plant WITH (FORCESEEK) WHERE public_id = @plant;
            SELECT @other = plant_id FROM dbo.plant WITH (FORCESEEK) WHERE public_id = @someone_elses;
            DELETE dbo.garden WHERE gardener_id = @gardener;
            BEGIN TRANSACTION;
            DISABLE TRIGGER dbo.trg_pollination_immutable ON dbo.pollination;
            UPDATE dbo.pollination SET plant_id = @other, pollen_plant_id = @other WHERE plant_id = @id;
            ENABLE TRIGGER dbo.trg_pollination_immutable ON dbo.pollination;
            COMMIT;
            """, ("@plant", plant), ("@someone_elses", await PlantAsync(await database.AddGardenerAsync(), "annual-01")));

        await Store().GiveEarlierPlantsTheirPodAsync(Token);
        await Store().GiveEarlierPlantsTheirPodAsync(Token);
        Assert.Equal([1, 2, 3], Assert.Single(await PodsAsync(gardener, plant)).Kept);
        Assert.Equal(3, Assert.Single(await Seeds.ListBredAsync(gardener, Token)).InDrawer);
        Assert.Equal(51060, (await Assert.ThrowsAsync<SqlException>(() => database.RowsAsync("DELETE dbo.pollination;"))).Number);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private GardenStore Garden => new(database.ConnectionString);

    private SeedStore Seeds => new(database.ConnectionString, TestDatabase.World, SeedStoreTests.Shelf, _clock);

    private CrossStore Crossings => new(database.ConnectionString);

    private PlantStore Store() => new(database.ConnectionString, TestDatabase.World, _clock);

    private async Task<Guid> PlantAsync(long gardener, string founder, string? name = null, long randomSeed = 0) =>
        (await Store().PlantFounderAsync(gardener, founder, randomSeed, name, cancellationToken: Token)).PublicId!.Value;

    private Task<PollinationOutcome> PollinateAsync(long gardener, Guid to, Guid from, Guid? request = null) =>
        Store().PollinateAsync(gardener, new FlowerChoice(to), new FlowerChoice(from), request ?? Guid.NewGuid(), Token);

    private Task<KeepingOutcome> KeepAsync(long gardener, Guid plant, Guid pod, params int[] numbers) =>
        Store().KeepSeedsAsync(gardener, plant, pod, numbers, Token);

    private async Task<List<PlantPod>> PodsAsync(long gardener, Guid plant) => [.. (await Garden.ListPodsAsync(gardener, plant, Token))[plant]];

    private async Task<List<string>> PollenInJournalAsync(long gardener, Guid plant) =>
        [.. (await Garden.ReadHistoryAsync(gardener, plant, Token))!.Where(entry => entry.Event?.Kind == HistoryEntry.Pollinated).Select(entry => entry.Event!.Detail!)];

    private async Task WaterAndFeedAsync(long gardener)
    {
        await Store().CareForAllAsync(gardener, CareAction.Water, Guid.NewGuid(), Token);
        await Store().CareForAllAsync(gardener, CareAction.Feed, Guid.NewGuid(), Token);
    }

    // Well kept, until all of them are that far.
    private async Task LiveUntilAsync(LifeStage stage, long gardener, params Guid[] plants)
    {
        for (var step = 0; step < 90; step++)
        {
            await WaterAndFeedAsync(gardener);
            var isThere = true;
            foreach (var plant in plants)
            {
                isThere &= (await Store().CatchUpAsync(plant, Token))!.Plant.Stage >= stage;
            }

            if (isThere)
            {
                return;
            }

            _clock.Now += TimeSpan.FromHours(8);
        }

        Assert.Fail($"They didn't get to {stage}.");
    }
}
