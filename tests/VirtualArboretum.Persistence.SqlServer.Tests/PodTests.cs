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
                TestGenetics.Kind("annual-02"), TestGenetics.Kind("annual-03"), TestShrub.Catalogue, Pods.SeedOf(randomSeed, number)).CanonicalText),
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

        // One pod for each flower, so it takes a few that are open.
        Assert.Equal(PollinationOutcome.Pollinated, await PollinateAsync(gardener, plant, plant));
        await LiveUntilOpenAsync(gardener, plant, 6);
        var outcomes = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => PollinateAsync(gardener, plant, plant)));
        Assert.Equal(3, outcomes.Count(outcome => outcome == PollinationOutcome.Pollinated));
        Assert.Equal(2, outcomes.Count(outcome => outcome == PollinationOutcome.PodsAreFull));

        await LiveUntilAsync(LifeStage.Seeding, gardener, plant);
        var pods = await PodsAsync(gardener, plant);
        Assert.Equal([1, 2, 3, 4], pods.Select(pod => pod.Number));
        Assert.Equal(4, pods.Select(pod => pod.Site).Distinct().Count());

        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => KeepAsync(gardener, plant, pods[0].Id, 1)));
        Assert.Equal("First annual", Assert.Single(await Seeds.ListBredAsync(gardener, Token)).Origin.Kind.Name);
        var sown = await Task.WhenAll(Enumerable.Range(0, 3).Select(seed => Store().PlantBredAsync(gardener, pods[0].Id, seed, cancellationToken: Token)));
        Assert.Single(sown, result => result.Outcome == PlantingOutcome.Planted);
        Assert.Equal(2, sown.Count(result => result.Outcome == PlantingOutcome.NotInDrawer));
    }

    // ADR 0041: the flower that was chosen gets the pollen, and a cut leaves it.
    [Fact]
    public async Task ATapIsForOneFlower()
    {
        var gardener = await database.AddGardenerAsync();
        var plant = await PlantAsync(gardener, "annual-01");
        await LiveUntilAsync(LifeStage.Flowering, gardener, plant);
        await LiveUntilOpenAsync(gardener, plant, 4);
        var before = (await Store().CatchUpAsync(plant, Token))!;
        var free = before.FlowersForPollen(onBranch: false, []);
        Assert.True(free.Count >= 2);

        Assert.Equal(PollinationOutcome.NoOpenFlower, await ChooseAsync(50)); // still a bud, or none at all
        Assert.Equal(PollinationOutcome.NoOpenFlower, await ChooseAsync(free[0], flowering: 2));
        Assert.Equal(PollinationOutcome.Pollinated, await ChooseAsync(free[1], flowering: 1));
        Assert.Equal(PollinationOutcome.FlowerHasPod, await ChooseAsync(free[1]));
        Assert.Equal(PollinationOutcome.Pollinated, await PollinateAsync(gardener, plant, plant)); // none chosen: the oldest
        Assert.Equal([free[1], free[0]], (await PodsAsync(gardener, plant)).Select(pod => pod.Site.Head));

        // Later both wither, and are left when the others are cut.
        await LiveUntilAsync(gardener, plant, visit => visit.Looks.Flowers.Spent > free[1] + 2.5);
        var spent = (await Store().CatchUpAsync(plant, Token))!.Looks.Flowers;
        var cut = (await Store().RecordCareAsync(plant, CareAction.PruneSpentFlowers, Guid.NewGuid(), Token))!.Visit.Looks.Flowers;
        Assert.Equal((int)Math.Round(spent.Spent) - 2, cut.Pruned);
        var pods = PodSite.HeadsOf((await PodsAsync(gardener, plant)).Select(pod => pod.Site), onBranch: false);
        Assert.Subset(FlowerHeads.Open(cut, pods).ToHashSet(), pods);
        Assert.Equal(PollinationOutcome.Pollinated, await PollinateAsync(gardener, plant, plant));
        Assert.DoesNotContain((await PodsAsync(gardener, plant))[2].Site.Head!.Value, Enumerable.Range(0, (int)Math.Round(spent.Spent)));

        // Worked out again, the same flowers were cut.
        await LiveUntilAsync(LifeStage.Seeding, gardener, plant);
        await Store().RecordCareAsync(plant, CareAction.PruneSpentFlowers, Guid.NewGuid(), Token);
        await LiveUntilAsync(LifeStage.Senescent, gardener, plant);
        Assert.True((await Store().ReplayAsync(plant, Token))!.IsExact);

        Task<PollinationOutcome> ChooseAsync(int head, int? flowering = null) =>
            Store().PollinateAsync(gardener, new FlowerChoice(plant, Head: head, Flowering: flowering), new FlowerChoice(plant), Guid.NewGuid(), Token);
    }

    // T4, and a cut in the very hour in which the flowers end.
    [Fact]
    public async Task ItsOwnPodIsOnTheYoungestFlowerAndCutsAgreeWithIt()
    {
        var gardener = await database.AddGardenerAsync();
        var plant = await PlantAsync(gardener, "annual-01");
        await LiveUntilAsync(LifeStage.Flowering, gardener, plant);
        for (var hour = 0; (await PodsAsync(gardener, plant)).Count == 0; hour++)
        {
            Assert.True(hour < 600);
            _clock.Now += TimeSpan.FromHours(1);
            if (hour % 12 == 0)
            {
                await WaterAndFeedAsync(gardener);
            }

            // Cuts put the end off only so far. The last one is in the hour in which the flowers would end.
            var spent = (await Store().CatchUpAsync(plant, Token))!.Seen.State.Pruning.SpentFlowers;
            var isLastHour = (int)(await database.ScalarAsync(
                "SELECT COUNT(*) FROM dbo.plant WHERE public_id = @plant AND stage = 'flowering' AND next_event_kind = 'stage_changed' AND next_event_at <= @soon;",
                ("@plant", plant), ("@soon", _clock.Now.AddHours(1))))! == 1;
            if (spent >= 0.25 || (isLastHour && spent >= 0.05))
            {
                await Store().RecordCareAsync(plant, CareAction.PruneSpentFlowers, Guid.NewGuid(), Token);
            }
        }

        Assert.Equal(1, await database.ScalarAsync("""
            SELECT COUNT(*) FROM dbo.pollination AS o JOIN dbo.plant AS p ON p.plant_id = o.plant_id
            JOIN dbo.care_event AS c ON c.plant_id = p.plant_id AND c.action = 'prune' AND DATETRUNC(HOUR, c.occurred_at) = o.pollinated_at
            WHERE p.public_id = @plant;
            """, ("@plant", plant)));

        var visit = (await Store().CatchUpAsync(plant, Token))!;
        var own = Assert.Single(await PodsAsync(gardener, plant));
        Assert.Equal((PollinationWay.ByItself, FlowerHeads.Open(visit.Looks.Flowers, [own.Site.Head!.Value])[^1]), (own.Way, own.Site.Head.Value));
        _clock.Now += TimeSpan.FromHours(30);
        await Store().RecordCareAsync(plant, CareAction.PruneSpentFlowers, Guid.NewGuid(), Token);
        _clock.Now += TimeSpan.FromHours(30);
        await Store().CatchUpAsync(plant, Token);
        Assert.True((await Store().ReplayAsync(plant, Token))!.IsExact);
    }

    // B9.
    [Fact]
    public async Task APlantCanRejectItsOwnPollen()
    {
        var strands = Inheritance.Cross(TestGenetics.Founder, TestGenetics.Founder, TestShrub.Catalogue, 5).CanonicalText;
        await database.AddFounderAsync("pod-rejects", Genome.Parse(strands.Replace("SLF=A", "SLF=r", StringComparison.Ordinal), TestShrub.Catalogue));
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
        Assert.True(pod.Site.IsOnBranch && pod.IsPollenFromBranch);
        await LiveUntilAsync(LifeStage.Seeding, gardener, plant);
        await KeepAsync(gardener, plant, pod.Id, 1);

        var row = Assert.Single(await database.RowsAsync("""
            SELECT g.sequence, own.sequence, o.random_seed FROM dbo.bred_seed AS b JOIN dbo.genome AS g ON g.genome_id = b.genome_id
            JOIN dbo.pollination AS o ON o.pollination_id = b.pollination_id
            JOIN dbo.plant_sport AS s ON s.plant_id = o.plant_id JOIN dbo.genome AS own ON own.genome_id = s.genome_id
            WHERE o.public_id = @pod;
            """, ("@pod", pod.Id)));
        var mutated = Genome.Parse((string)row[1], TestGenetics.Catalogue);
        Assert.Equal(Inheritance.Cross(mutated, mutated, TestShrub.Catalogue, Pods.SeedOf((long)row[2], 1)).CanonicalText, row[0]);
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

    private Task LiveUntilOpenAsync(long gardener, Guid plant, int flowers) => LiveUntilAsync(gardener, plant, visit => visit.Looks.Flowers.Opened >= flowers);

    private async Task LiveUntilAsync(long gardener, Guid plant, Func<PlantVisit, bool> isThere)
    {
        for (var step = 0; !isThere((await Store().CatchUpAsync(plant, Token))!); step++)
        {
            Assert.True(step < 90);
            _clock.Now += TimeSpan.FromHours(8);
            await WaterAndFeedAsync(gardener);
        }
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
