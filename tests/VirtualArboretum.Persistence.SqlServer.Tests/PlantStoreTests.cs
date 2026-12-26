using System.Text.Json.Nodes;
using VirtualArboretum.Environment.Fixed;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.State;
using VirtualArboretum.Plant.Core.Tests.Genetics;
using VirtualArboretum.Tests.Shared;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>
/// Plants kept in a real SQL Server. Most tests end in <see cref="AssertMatchesOneWalkAsync"/>: whatever happened,
/// living the care log again in one go must give exactly what is stored.
/// </summary>
public class PlantStoreTests(TestDatabase database)
{
    private static readonly DateTimeOffset Morning = new(2027, 3, 14, 8, 20, 0, TimeSpan.Zero);
    private static readonly FixedEnvironment Environment = new();

    // Watered every other day, these grow a sport. Found once, by living them.
    private static readonly Lazy<long[]> SeedsWithSport = new(() =>
        [.. Enumerable.Range(1, 2000).Select(seed => (long)seed).Where(seed => LiveWell(seed).NewSport is not null).Take(4)]);

    private readonly TestClock _clock = new(Morning);

    [Fact]
    public async Task APlantedSeedStartsAtTheNextHour()
    {
        var plant = await PlantAsync(seed: 7);

        var row = Assert.Single(await database.RowsAsync("""
            SELECT planted_at, state_as_of, stage, is_alive, random_seed, rules_version, compression_factor, next_event_kind
            FROM dbo.plant WHERE public_id = @id;
            """, ("@id", plant)));
        var start = new DateTimeOffset(2027, 3, 14, 9, 0, 0, TimeSpan.Zero);
        Assert.Equal([start, start, "seed", true, 7L, "R2 C1", 9.0, "stage_changed"], row);
        await AssertMatchesOneWalkAsync(plant);
    }

    [Fact]
    public async Task AReplayUnderOtherRulesSaysSo()
    {
        var plant = await PlantAsync(seed: 7);
        _clock.Now += TimeSpan.FromDays(3);
        await Store().CatchUpAsync(plant, Token);

        var rules = TestDatabase.Rules;
        var thirstier = rules with { Needs = rules.Needs with { Drying = rules.Needs.Drying with { Base = rules.Needs.Drying.Base * 1.4 } } };
        var world = new PlantWorld([TestGenetics.Catalogue], [thirstier], compressionFactor: 9, Environment);
        Assert.False((await new PlantStore(database.ConnectionString, world, _clock).ReplayAsync(plant, Token))!.IsExact);
        Assert.Null(await Store().ReplayAsync(Guid.NewGuid(), Token));
    }

    [Fact]
    public async Task AFounderThatDoesNotExistIsRefused()
    {
        var gardener = await database.AddGardenerAsync();
        Assert.Equal(new PlantingResult(PlantingOutcome.UnknownFounder, null), await Store().PlantFounderAsync(gardener, "no-such", 1, cancellationToken: Token));
    }

    [Fact]
    public async Task ANewSeedWaitsUntilThePlantHasDied()
    {
        var gardener = await database.AddGardenerAsync();
        var first = await Store().PlantFounderAsync(gardener, "annual-01", 1, cancellationToken: Token);
        _clock.Now += TimeSpan.FromDays(3);
        Assert.Equal(PlantingOutcome.PlantIsAlive, (await Store().PlantFounderAsync(gardener, "annual-01", 2, cancellationToken: Token)).Outcome);

        // It dies unseen, and planting is what finds out.
        _clock.Now += TimeSpan.FromDays(20);
        var second = await Store().PlantFounderAsync(gardener, "annual-01", 2, cancellationToken: Token);
        Assert.Equal(PlantingOutcome.Planted, second.Outcome);
        await AssertMatchesOneWalkAsync(first.PublicId!.Value);

        var garden = new GardenStore(database.ConnectionString);
        Assert.Equal(second.PublicId, await garden.FindCurrentPlantAsync(gardener, Token));
        var past = Assert.Single(await garden.ListPastPlantsAsync(gardener, Token));
        Assert.Equal((first.PublicId!.Value, "neglect"), (past.PublicId, past.CauseOfDeath));
        Assert.InRange(past.DiedAt!.Value, Morning.AddDays(6), Morning.AddDays(9));
    }

    [Fact]
    public async Task SeedsPlantedAtTheSameMomentGiveOnePlant()
    {
        var gardener = await database.AddGardenerAsync();
        var results = await Task.WhenAll(Enumerable.Range(0, 6).Select(seed => Store().PlantFounderAsync(gardener, "annual-01", seed, cancellationToken: Token)));
        Assert.Single(results, result => result.Outcome == PlantingOutcome.Planted);
    }

    [Fact]
    public async Task HistoryTellsEventsAndCareInOrder()
    {
        var gardener = await database.AddGardenerAsync();
        var plant = (await Store().PlantFounderAsync(gardener, "annual-01", 0, cancellationToken: Token)).PublicId!.Value;
        _clock.Now += TimeSpan.FromDays(1);
        await CareAsync(plant, CareAction.PruneDamage);
        _clock.Now += TimeSpan.FromDays(1);
        await Store().CatchUpAsync(plant, Token);

        var garden = new GardenStore(database.ConnectionString);
        var history = (await garden.ReadHistoryAsync(gardener, plant, Token))!;
        Assert.Equal(history.OrderByDescending(entry => StepGrid.AtOrBefore(entry.OccurredAt)), history);
        Assert.Contains(history, entry => entry.Event?.Kind == PlantEventKinds.StageChanged);
        Assert.Equal(CareAction.PruneDamage, Assert.Single(history, entry => entry.Care is not null).Care);

        Assert.Null(await garden.ReadHistoryAsync(await database.AddGardenerAsync(), plant, Token)); // someone else's
    }

    [Fact]
    public async Task TheCodesInTheDatabaseMatchTheCore() => await new GardenStore(database.ConnectionString).CheckDatabaseAsync(Token);

    [Fact]
    public async Task APlantThatDoesNotExistIsNull()
    {
        _ = database.ConnectionString;
        Assert.Null(await Store().CatchUpAsync(Guid.NewGuid(), Token));
        Assert.Null(await Store().RecordCareAsync(Guid.NewGuid(), CareAction.Water, Guid.NewGuid(), Token));
    }

    [Theory]
    [InlineData("annual-01", 0)]
    [InlineData("annual-01", 1)]
    [InlineData("annual-01", 2)]
    [InlineData("sport", 3)]
    [InlineData("sport", 4)]
    [InlineData("rebloom", 5)]
    [InlineData("resurrection", 6)]
    [InlineData("touch", 7)]
    public async Task SavedVisitsGiveTheSameLifeAsOneWalk(string kind, int number)
    {
        var random = new Random(number);
        var seed = kind == "sport" ? SeedsWithSport.Value[number - 3] : number;
        var founder = kind switch
        {
            "rebloom" => await FounderAsync(kind, "RBL1=b", "RBL2=b"),
            "resurrection" => await FounderAsync(kind, "RES=R"),
            "touch" => await FounderAsync(kind, "TCH=T"),
            _ => "annual-01",
        };
        var plant = await PlantAsync(seed, founder);

        // The first visit is often before the plant's life has started.
        var (water, feed) = (Morning, Morning.AddDays(5));
        while (_clock.Now < Morning.AddDays(35))
        {
            await Store().CatchUpAsync(plant, Token);
            if (_clock.Now >= water)
            {
                await CareAsync(plant, CareAction.Water);
                water = _clock.Now.AddHours(random.Next(30, 100));
            }

            if (_clock.Now >= feed)
            {
                await CareAsync(plant, CareAction.Feed);
                feed = _clock.Now.AddHours(random.Next(100, 220));
            }

            if (random.Next(8) == 0)
            {
                await CareAsync(plant, (CareAction)random.Next(2, 6));
            }

            _clock.Now += TimeSpan.FromMinutes(random.Next(1, random.Next(2) == 0 ? 50 : 1500));
        }

        await Store().CatchUpAsync(plant, Token);
        var life = await AssertMatchesOneWalkAsync(plant);
        Assert.Equal(kind == "sport", life.NewSport is not null);
    }

    [Fact]
    public async Task CareIsNeverLostWhenRequestsRace()
    {
        // Each reading of the clock is ten minutes on, so hour boundaries keep falling between the requests.
        var clock = new TestClock(Morning, perReading: TimeSpan.FromMinutes(10));
        var store = new PlantStore(database.ConnectionString, TestDatabase.World, clock);
        var plant = (await store.PlantFounderAsync(await database.AddGardenerAsync(), "annual-01", 0, cancellationToken: Token)).PublicId!.Value;

        await Task.WhenAll(Enumerable.Range(0, 8).Select(worker => Task.Run(async () =>
        {
            for (var i = 0; i < 40; i++)
            {
                if (worker % 2 == 0)
                {
                    await store.CatchUpAsync(plant, Token);
                }
                else
                {
                    var result = await store.RecordCareAsync(plant, i % 10 == 0 ? CareAction.Water : CareAction.PruneSport, Guid.NewGuid(), Token);
                    Assert.Equal(CareOutcome.Recorded, result!.Outcome);
                }
            }
        }, Token)));

        await store.CatchUpAsync(plant, Token);
        Assert.Equal(160, await CountCareAsync(plant));
        await AssertMatchesOneWalkAsync(plant);
    }

    [Fact]
    public async Task ARepeatedRequestCountsOnce()
    {
        var plant = await PlantAsync();
        _clock.Now += TimeSpan.FromHours(3);
        var request = Guid.NewGuid();

        var first = await Store().RecordCareAsync(plant, CareAction.Feed, request, Token);
        _clock.Now += TimeSpan.FromHours(2);
        var second = await Store().RecordCareAsync(plant, CareAction.Feed, request, Token);

        Assert.Equal(CareOutcome.Recorded, first!.Outcome);
        Assert.Equal(CareOutcome.AlreadyRecorded, second!.Outcome);
        Assert.Equal(1, await CountCareAsync(plant));
        await AssertMatchesOneWalkAsync(plant);
    }

    [Fact]
    public async Task ADeadPlantTakesNoCare()
    {
        var plant = await PlantAsync();
        _clock.Now += TimeSpan.FromDays(20);

        // The request itself is what finds the plant dead.
        var result = await Store().RecordCareAsync(plant, CareAction.Water, Guid.NewGuid(), Token);

        Assert.Equal(CareOutcome.PlantIsDead, result!.Outcome);
        Assert.Contains(result.Visit.NewEvents, item => item.Kind == PlantEventKinds.Died);
        Assert.Equal(0, await CountCareAsync(plant));
        Assert.Empty((await Store().CatchUpAsync(plant, Token))!.NewEvents);
        await AssertMatchesOneWalkAsync(plant);
    }

    [Fact]
    public async Task OnlyTheTouchThatFirstClosesLeavesIsRecorded()
    {
        var plant = await PlantAsync(founder: await FounderAsync("touch", "TCH=T"));

        Assert.Equal(CareOutcome.TouchNotRecorded, (await CareAsync(plant, CareAction.Touch)).Outcome); // still a seed
        _clock.Now += TimeSpan.FromDays(1.5);
        Assert.Equal(CareOutcome.Recorded, (await CareAsync(plant, CareAction.Touch)).Outcome);
        _clock.Now += TimeSpan.FromMinutes(5);
        Assert.Equal(CareOutcome.TouchNotRecorded, (await CareAsync(plant, CareAction.Touch)).Outcome); // not lived yet
        _clock.Now += TimeSpan.FromHours(2);
        var last = await CareAsync(plant, CareAction.Touch);

        Assert.Equal(CareOutcome.TouchNotRecorded, last.Outcome);
        Assert.Contains(last.Visit.NewEvents, item => item.Kind == PlantEventKinds.TraitDiscovered && item.Detail!.Contains("TCH"));
        Assert.Equal(1, await CountCareAsync(plant));
        await AssertMatchesOneWalkAsync(plant);
    }

    [Fact]
    public async Task TouchingAnOrdinaryPlantIsNotRecorded()
    {
        var plant = await PlantAsync();
        _clock.Now += TimeSpan.FromDays(1.5);
        Assert.Equal(CareOutcome.TouchNotRecorded, (await CareAsync(plant, CareAction.Touch)).Outcome);
    }

    [Fact]
    public async Task CareStillCountsAfterTheClockIsSetBack()
    {
        var plant = await PlantAsync();
        _clock.Now = Morning.AddDays(2);
        await CareAsync(plant, CareAction.Feed);
        _clock.Now -= TimeSpan.FromHours(5);

        Assert.Equal(CareOutcome.Recorded, (await CareAsync(plant, CareAction.Water)).Outcome);

        _clock.Now = Morning.AddDays(3);
        var visit = await Store().CatchUpAsync(plant, Token);
        Assert.True(visit!.Plant.State.Needs.Hydration > 0.7);
        await AssertMatchesOneWalkAsync(plant);
    }

    [Fact]
    public async Task ThePredictedEventIsReadyWhenItIsDueAndNotBefore()
    {
        var plant = await PlantAsync();
        for (var i = 0; i < 6; i++)
        {
            var row = Assert.Single(await database.RowsAsync("SELECT next_event_at, next_event_kind FROM dbo.plant WHERE public_id = @id;", ("@id", plant)));
            var due = (DateTimeOffset)row[0];

            _clock.Now = due.AddTicks(-1);
            Assert.DoesNotContain((await Store().CatchUpAsync(plant, Token))!.NewEvents, item => item.Kind == (string)row[1]);
            _clock.Now = due;
            Assert.Contains((await Store().CatchUpAsync(plant, Token))!.NewEvents, item => item.Kind == (string)row[1]);
        }
    }

    [Fact]
    public async Task PlantsThatGrowTheSameSportTogetherShareItsGenome()
    {
        var seed = SeedsWithSport.Value[2];
        List<Guid> plants = [];
        for (var i = 0; i < 6; i++)
        {
            plants.Add(await PlantAsync(seed));
        }

        var arises = LiveWell(seed).NewSport!.AroseAt;
        for (; _clock.Now < arises; _clock.Now += TimeSpan.FromDays(2))
        {
            foreach (var plant in plants)
            {
                await CareAsync(plant, CareAction.Water);
            }
        }

        // Nobody has looked since, so all six find the branch at the same moment.
        await Task.WhenAll(plants.Select(plant => Store().CatchUpAsync(plant, Token)));

        var genomes = await database.RowsAsync("""
            SELECT s.genome_id, COUNT(*) FROM dbo.plant_sport AS s JOIN dbo.plant AS p ON p.plant_id = s.plant_id WHERE p.random_seed = @seed
            GROUP BY s.genome_id;
            """, ("@seed", seed));
        Assert.Equal(6, Assert.Single(genomes)[1]);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private PlantStore Store() => new(database.ConnectionString, TestDatabase.World, _clock);

    private async Task<Guid> PlantAsync(long seed = 0, string founder = "annual-01") =>
        (await Store().PlantFounderAsync(await database.AddGardenerAsync(), founder, seed, cancellationToken: Token)).PublicId!.Value;

    private async Task<CareResult> CareAsync(Guid plant, CareAction action) =>
        (await Store().RecordCareAsync(plant, action, Guid.NewGuid(), Token))!;

    private async Task<string> FounderAsync(string code, params string[] changes)
    {
        await database.AddFounderAsync(code, TestGenetics.FounderWith(changes));
        return code;
    }

    private async Task<int> CountCareAsync(Guid plant) => (int)(await database.ScalarAsync(
        "SELECT COUNT(*) FROM dbo.care_event AS c JOIN dbo.plant AS p ON p.plant_id = c.plant_id WHERE p.public_id = @id;", ("@id", plant)))!;

    /// <summary>Lives the stored care log again from planting in one go, with the core alone, and compares everything.</summary>
    private async Task<PlantAdvance> AssertMatchesOneWalkAsync(Guid plant)
    {
        var row = Assert.Single(await database.RowsAsync("""
            SELECT p.plant_id, p.random_seed, p.planted_at, g.sequence, p.state_as_of, p.stage, p.is_alive, p.biological_age_s,
                   p.has_sport, CAST(p.state AS nvarchar(max)), p.next_event_at, p.next_event_kind
            FROM dbo.plant AS p JOIN dbo.genome AS g ON g.genome_id = p.genome_id
            WHERE p.public_id = @id;
            """, ("@id", plant)));
        var id = ("@id", row[0]);
        var plantedAt = (DateTimeOffset)row[2];
        var care = (await database.RowsAsync("""
            SELECT occurred_at, action, JSON_VALUE(parameters, '$.target')
            FROM dbo.care_event WHERE plant_id = @id ORDER BY occurred_at, care_event_id;
            """, id)).ConvertAll(item => new CareEvent((DateTimeOffset)item[0], ToAction((string)item[1], item[2] as string)));

        var life = new PlantLife(
            Genome.Parse((string)row[3], TestGenetics.Catalogue), (long)row[1], plantedAt, TestDatabase.Rules, TestDatabase.Rules, compressionFactor: 9);
        var asOf = (DateTimeOffset)row[4];
        var walk = life.Advance(life.Start(), asOf, care, Environment);

        var expected = walk.Checkpoint;
        Assert.Equal(
            [expected.AsOf, LifeStageCodes.ToCode(expected.Stage), expected.IsAlive, (double)expected.BiologicalAgeSeconds, expected.HasSport],
            row[4..9]);
        Assert.Equal(expected.State.Write(), PlantState.Read(1, (string)row[9]).Write());

        var replay = (await Store().ReplayAsync(plant, Token))!;
        Assert.Equal((true, plantedAt, asOf), (replay.IsExact, replay.Moments[0].At, replay.Moments[^1].At));

        CareEvent[] pending = [.. care.Where(item => item.OccurredAt >= asOf || asOf == plantedAt)];
        var next = life.PredictNext(expected, pending, Environment);
        Assert.Equal((next?.ReadyAt, next?.Event.Kind), (row[10] as DateTimeOffset?, row[11] as string));

        var events = await database.RowsAsync(
            "SELECT occurred_at, kind, CAST(detail AS nvarchar(max)) FROM dbo.plant_event WHERE plant_id = @id ORDER BY plant_event_id;", id);
        Assert.Equal(walk.Events, events.ConvertAll(item => new PlantEvent(
            (DateTimeOffset)item[0], (string)item[1], item[2] is string detail ? JsonNode.Parse(detail)!.ToJsonString() : null)));

        var sports = await database.RowsAsync("""
            SELECT s.branch_key, g.sequence, s.arose_at FROM dbo.plant_sport AS s JOIN dbo.genome AS g ON g.genome_id = s.genome_id WHERE s.plant_id = @id;
            """, id);
        Assert.Equal(
            walk.NewSport is null ? [] : [walk.NewSport],
            sports.ConvertAll(item => new SportBranch((string)item[0], Genome.Parse((string)item[1], TestGenetics.Catalogue), (DateTimeOffset)item[2])));
        return walk;
    }

    // Spelled out here, so that a change to the stored codes fails.
    private static CareAction ToAction(string action, string? target) => (action, target) switch
    {
        ("water", null) => CareAction.Water,
        ("feed", null) => CareAction.Feed,
        ("prune", "spent_flowers") => CareAction.PruneSpentFlowers,
        ("prune", "damaged") => CareAction.PruneDamage,
        ("prune", "sport-1") => CareAction.PruneSport,
        ("touch", null) => CareAction.Touch,
        _ => throw new ArgumentOutOfRangeException(nameof(action), $"{action} {target}"),
    };

    private static PlantAdvance LiveWell(long seed)
    {
        var start = new DateTimeOffset(2027, 3, 14, 9, 0, 0, TimeSpan.Zero);
        var life = new PlantLife(TestGenetics.Founder, seed, start, TestDatabase.Rules, TestDatabase.Rules, compressionFactor: 9);
        CareEvent[] care = [.. Enumerable.Range(1, 12).Select(i => new CareEvent(start.AddDays(2 * i), CareAction.Water))];
        return life.Advance(life.Start(), start.AddDays(24), care, Environment);
    }
}
