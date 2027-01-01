using System.Text.RegularExpressions;
using VirtualArboretum.Environment.Fixed;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Tests.Genetics;
using VirtualArboretum.Tests.Shared;
using Climates = VirtualArboretum.Environment.World.Tests.Places;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>The first shrub, saved: its start, its winters, its flowerings and its genus (docs/spec/phase-3.md, F30 to F34), with a real SQL Server.</summary>
public class ShrubTests(TestDatabase database)
{
    private const string Shrub = "shrub-01";
    private static readonly DateTimeOffset Spring = new(2027, 4, 25, 8, 20, 0, TimeSpan.Zero);

    // One insect comes to every open flower in every hour that suits them, and always from another plant if there is one.
    private static readonly PlantWorld Busy = new(
        [TestGenetics.Catalogue, TestGenetics.BreedingCatalogue, TestShrub.Catalogue, TestTree.Catalogue], [TestDatabase.Rules], compressionFactor: 9, new FixedEnvironment(),
        TestDatabase.GardenRules with { Insects = TestDatabase.GardenRules.Insects with { VisitsPerHour = 1, OwnPollenShare = 0 } });

    private readonly TestClock _clock = new(Spring);
    private PlantWorld _world = TestDatabase.World;

    // F32 and F33: seen often or hardly ever, with the same care, it is the same life through two winters, and a replay ends where it is.
    [Fact]
    public async Task AWatchedShrubLivesLikeAnUnwatchedOne()
    {
        var random = new Random(1);
        var (watcher, other) = (await AddGardenerAsync(Climates.Seattle), await AddGardenerAsync(Climates.Seattle));
        var watched = await PlantAsync(watcher, PlantStart.Sapling, Spot.Outdoors);
        var unwatched = await PlantAsync(other, PlantStart.Sapling, Spot.Outdoors);
        while (_clock.Now < Spring.AddYears(2))
        {
            var visit = (await Store.CatchUpAsync(watched, Token))!;
            if (!visit.IsAsleep)
            {
                foreach (var gardener in new[] { watcher, other })
                {
                    await Store.CareForAllAsync(gardener, CareAction.Water, Guid.NewGuid(), Token);
                    await Store.CareForAllAsync(gardener, CareAction.Feed, Guid.NewGuid(), Token); // only if the soil hasn't fed it already
                }
            }

            _clock.Now += TimeSpan.FromMinutes(random.Next(3 * 1440, 7 * 1440));
        }

        await Store.CatchUpAsync(unwatched, Token);
        await Store.CatchUpAsync(watched, Token);
        var row = await RowAsync(watched);
        Assert.Equal(row, await RowAsync(unwatched));
        Assert.True((bool)row[1]);
        Assert.IsType<DateTimeOffset>(row[8]); // when it woke
        Assert.True((await Store.ReplayAsync(watched, Token))!.IsExact);
        Assert.True((await Store.ReplayAsync(unwatched, Token))!.IsExact);

        // It never sprouted, slept in both winters, and bore pods of its own in each of its flowerings.
        var events = (await database.RowsAsync(
            """
            SELECT CONCAT(kind, ' ', JSON_VALUE(detail, '$.reason'), JSON_VALUE(detail, '$.to')) FROM dbo.plant_event AS e
            JOIN dbo.plant AS p ON p.plant_id = e.plant_id WHERE p.public_id = @id ORDER BY plant_event_id;
            """, ("@id", watched))).ConvertAll(item => (string)item[0]);
        Assert.DoesNotContain("stage_changed seedling", events);
        var sleeps = events.Count(item => item == "dormant winter");
        Assert.InRange(sleeps, 2, 5); // more than two, because a warm spell can wake it
        Assert.InRange(events.Count(item => item == "revived winter"), sleeps - 1, sleeps);
        var flowerings = events.Count(item => item == "stage_changed flowering");
        Assert.InRange(flowerings, 3, 12);
        var pods = (await Garden.ListPodsAsync(watcher, watched, Token))[watched].ToList();
        Assert.Equal(Enumerable.Range(1, (await Store.CatchUpAsync(watched, Token))!.Flowering - 1), pods.Select(pod => pod.Flowering).Distinct().Order());
        Assert.All(pods.GroupBy(pod => pod.Flowering), group => Assert.Equal(Enumerable.Range(1, group.Count()), group.Select(pod => pod.Number!.Value)));

        // Seeds from the first flowers are still there.
        Assert.Equal(KeepingOutcome.Kept, await Store.KeepSeedsAsync(watcher, watched, pods[0].Id, [1, 2], Token));
        var titles = (await database.RowsAsync("SELECT DISTINCT title FROM dbo.notice WHERE gardener_id = @id;", ("@id", watcher))).ConvertAll(item => (string)item[0]);
        Assert.Contains("Winterwake has gone to sleep for the winter", titles);
        Assert.Contains("Winterwake has woken from its winter sleep", titles);
        Assert.Contains("Winterwake has finished flowering", titles);
    }

    // The ten days before it came outdoors count, so they are settled with the rest and a replay finds them again.
    [Fact]
    public async Task ColdBeforeItCameOutdoorsPutsItToSleep()
    {
        _clock.Now = new DateTimeOffset(2028, 1, 10, 8, 20, 0, TimeSpan.Zero);
        var gardener = await AddGardenerAsync(Climates.Oslo);
        var plant = await PlantAsync(gardener, PlantStart.Sapling, Spot.Greenhouse);
        _clock.Now += TimeSpan.FromDays(5);
        await Store.MoveAsync(plant, Spot.Outdoors, cancellationToken: Token);
        var firstKept = (DateTimeOffset)(await database.ScalarAsync("SELECT MIN(starts_at) FROM dbo.weather_hour WHERE zone_code = @zone AND starts_at > '2028-01-01';", ("@zone", Climates.Oslo.Place.Code)))!;
        Assert.InRange(_clock.Now - firstKept, TimeSpan.FromDays(10), TimeSpan.FromDays(12));

        _clock.Now += TimeSpan.FromHours(2);
        var visit = (await Store.CatchUpAsync(plant, Token))!;
        Assert.True(visit.IsAsleep);
        Assert.Null(visit.Spot.FrostAt); // which would do it no harm
        Assert.InRange(visit.Spot.Winter!.WakesOn!.Value, new DateOnly(2028, 5, 1), new DateOnly(2028, 6, 10));
        Assert.Equal(0, await Store.CareForAllAsync(gardener, CareAction.Feed, Guid.NewGuid(), Token));

        _clock.Now += TimeSpan.FromDays(40);
        Assert.True((await Store.CatchUpAsync(plant, Token))!.IsAsleep);
        await Store.MoveAsync(plant, Spot.Greenhouse, cancellationToken: Token);
        _clock.Now += TimeSpan.FromHours(2);
        visit = (await Store.CatchUpAsync(plant, Token))!;
        Assert.False(visit.IsAsleep);
        Assert.Equal(new WinterRest(null, null), visit.Spot.Winter);
        Assert.True((await Store.ReplayAsync(plant, Token))!.IsExact);
        Assert.Contains("\"start\":\"sapling\"", (await Garden.ReadHistoryAsync(gardener, plant, Token))![^1].Event!.Detail);
    }

    // S6: it can be tried, both journals say why there is no pod, and nothing is used up.
    [Fact]
    public async Task PollenOfAnotherGenusGivesNoPod()
    {
        var gardener = await database.AddGardenerAsync();
        var (shrub, annual) = await BothInFlowerAsync(gardener, Spot.Greenhouse);
        var request = Guid.NewGuid();
        Assert.Equal(PollinationOutcome.NotRelated, await PollinateAsync(shrub, annual, request));
        Assert.Equal(PollinationOutcome.NotRelated, await PollinateAsync(shrub, annual, request)); // sent twice
        Assert.Equal(PollinationOutcome.NotRelated, await PollinateAsync(annual, shrub, Guid.NewGuid()));
        Assert.Equal(PollinationOutcome.Pollinated, await PollinateAsync(shrub, shrub, Guid.NewGuid()));

        var tries = (await Garden.ListPodsAsync(gardener, shrub, Token))[shrub].ToList();
        Assert.Equal([null, 1], tries.Select(item => item.Number));
        Assert.Equal(0, await database.ScalarAsync("SELECT COUNT(*) FROM dbo.bred_cross WHERE gardener_id = @id;", ("@id", gardener)));
        foreach (var plant in new[] { shrub, annual })
        {
            var journal = (await Garden.ReadHistoryAsync(gardener, plant, Token))!.Where(line => line.Event?.Kind == HistoryEntry.Pollinated).Select(line => line.Event!.Detail!).ToList();
            Assert.Single(journal, line => line.Contains("\"not_related\",\"side\":\"gave\"", StringComparison.Ordinal));
            Assert.Single(journal, line => line.Contains("\"not_related\",\"side\":\"received\"", StringComparison.Ordinal));
        }

        Task<PollinationOutcome> PollinateAsync(Guid to, Guid from, Guid id) =>
            Store.PollinateAsync(gardener, new FlowerChoice(to, IsOnBranch: false), new FlowerChoice(from, IsOnBranch: false), id, Token);
    }

    [Fact]
    public async Task InsectsKeepToTheGenus()
    {
        _world = Busy;
        var gardener = await AddGardenerAsync(Climates.Seattle);
        await BothInFlowerAsync(gardener, Spot.Outdoors);
        for (var day = 0; day < 10; day++)
        {
            await WaterAsync(gardener, TimeSpan.FromDays(1));
        }

        var visits = await database.RowsAsync("""
            SELECT bearer.sequence, giver.sequence
            FROM dbo.pollination AS o
                JOIN dbo.plant AS p ON p.plant_id = o.plant_id
                JOIN dbo.genome AS bearer ON bearer.genome_id = p.genome_id
                JOIN dbo.plant AS q ON q.plant_id = o.pollen_plant_id
                JOIN dbo.genome AS giver ON giver.genome_id = q.genome_id
            WHERE p.gardener_id = @id;
            """, ("@id", gardener));

        // The annual may have neighbours of its own genus by now, which came up by themselves.
        // A genome from before the gene KIN is of the first genus.
        static string Genus(object genome) => Regex.Match((string)genome, @"\bKIN=(\S+)") is { Success: true } gene ? gene.Groups[1].Value : "Ho";
        Assert.Equal(2, visits.Select(visit => Genus(visit[0])).Distinct().Count());
        Assert.All(visits, visit => Assert.Equal(Genus(visit[0]), Genus(visit[1])));
    }

    // S9: nobody guesses how many days a shrub lives.
    [Fact]
    public async Task ItsDaysArentGuessed()
    {
        var gardener = await database.AddGardenerAsync();
        var (shrub, annual) = (await PlantAsync(gardener, PlantStart.Seed, Spot.Greenhouse), await PlantAsync(gardener, PlantStart.Seed, Spot.Greenhouse, "annual-01"));
        var guesses = new GuessStore(database.ConnectionString, Store, _world, _clock);
        Assert.Equal([GuessKind.FirstFlower, GuessKind.GreatestHeight], await guesses.ListQuestionsAsync(gardener, shrub, Token));
        Assert.Equal([GuessKind.FirstFlower, GuessKind.GreatestHeight, GuessKind.DaysLived], await guesses.ListQuestionsAsync(gardener, annual, Token));
        Assert.Equal(GuessOutcome.NotAsked, await guesses.GuessAsync(gardener, shrub, new PlantGuess(GuessKind.DaysLived, Number: 900), Token));
        Assert.Equal(GuessOutcome.Kept, await guesses.GuessAsync(gardener, shrub, new PlantGuess(GuessKind.GreatestHeight, Number: 120), Token));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private PlantStore Store => new(database.ConnectionString, _world, _clock);

    private GardenStore Garden => new(database.ConnectionString);

    private async Task<long> AddGardenerAsync((Hexagon Place, Climate Climate) where)
    {
        var gardener = await database.AddGardenerAsync();
        await new PlaceStore(database.ConnectionString).AddClimateAsync(where.Place, where.Climate, Token);
        await Store.SetPlaceAsync(gardener, where.Place, Token);
        return gardener;
    }

    private async Task<Guid> PlantAsync(long gardener, PlantStart start, Spot spot, string founder = Shrub) =>
        (await Store.PlantFounderAsync(gardener, founder, 1, spot: spot, start: start, cancellationToken: Token)).PublicId!.Value;

    // The annual comes later, so that both are in flower at once.
    private async Task<(Guid Shrub, Guid Annual)> BothInFlowerAsync(long gardener, Spot spot)
    {
        var shrub = await PlantAsync(gardener, PlantStart.Sapling, spot);
        List<Guid> annuals = [];
        while (true)
        {
            annuals.Add(await PlantAsync(gardener, PlantStart.Seed, spot, "annual-01"));
            for (var day = 0; day < 10; day += 2)
            {
                await WaterAsync(gardener, TimeSpan.FromDays(2));
                var isOpen = (await Store.CatchUpAsync(shrub, Token))!.HasOpenFlower;
                foreach (var annual in annuals)
                {
                    if (isOpen && (await Store.CatchUpAsync(annual, Token)) is { HasOpenFlower: true })
                    {
                        return (shrub, annual);
                    }
                }
            }

            if (annuals.Count == 3)
            {
                await Store.ClearAsync(annuals[0], Token);
                annuals.RemoveAt(0);
            }
        }
    }

    private async Task WaterAsync(long gardener, TimeSpan then)
    {
        await Store.CareForAllAsync(gardener, CareAction.Water, Guid.NewGuid(), Token);
        await Store.CareForAllAsync(gardener, CareAction.Feed, Guid.NewGuid(), Token);
        _clock.Now += then;
    }

    private async Task<object[]> RowAsync(Guid plant) => (await database.RowsAsync("""
        SELECT stage, is_alive, biological_age_s, state_as_of, CAST(state AS nvarchar(max)), next_event_at, next_event_kind, rested_hours, woke_at, size_share, pruned_heads, new_heads, height_seconds, node_seconds,
               (SELECT STRING_AGG(CAST(CONCAT(kind, ' ', occurred_at) AS nvarchar(max)), ',') WITHIN GROUP (ORDER BY plant_event_id) FROM dbo.plant_event AS e WHERE e.plant_id = p.plant_id)
        FROM dbo.plant AS p WHERE public_id = @id;
        """, ("@id", plant)))[0];
}
