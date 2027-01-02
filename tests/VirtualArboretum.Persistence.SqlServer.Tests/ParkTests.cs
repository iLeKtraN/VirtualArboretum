using VirtualArboretum.Environment.World;
using VirtualArboretum.Tests.Shared;
using Climates = VirtualArboretum.Environment.World.Tests.Places;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>The living park with a real SQL Server (docs/spec/phase-4.md, M37 to M39; ADR 0050).</summary>
public class ParkTests(TestDatabase database)
{
    private static readonly WildWorld Wild = new(WildFloraTests.Populations, new OpenRegions(WildFloraTests.Regions));
    private static readonly PlantWorld World = TestDatabase.CreateWorld(TestDatabase.GardenRules, Wild);

    private readonly TestClock _clock = new(new DateTimeOffset(2027, 4, 2, 9, 20, 0, TimeSpan.Zero));

    private PlantStore Store => new(database.ConnectionString, World, _clock);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    // M38: watered at the same times, a park is the same however often anybody looked. And what happened in it can be lived again exactly.
    [Fact]
    public async Task AParkDoesntMindWhoIsLooking()
    {
        await using var second = new TestDatabase();
        await second.InitializeAsync();
        var (watched, other) = (Store, new PlantStore(second.ConnectionString, World, _clock));
        var random = new Random(4);
        var start = _clock.Now;
        var (park, same) = (await BeginAsync("Portland", 4), await BeginAsync("Portland", 4, on: second));
        for (var care = 1; _clock.Now < start.AddDays(45);)
        {
            await watched.LookAtParkAsync(park, isDaylight: random.Next(2) == 0, Token);
            if (_clock.Now >= start.AddDays(5 * care))
            {
                var bed = (care++ % GardenPlace.ParkBeds) + 1;
                Assert.Equal(await watched.WaterBedAsync(park, bed, await database.AddGardenerAsync(), Guid.NewGuid(), Token), await other.WaterBedAsync(same, bed, await second.AddGardenerAsync(), Guid.NewGuid(), Token));
            }

            _clock.Now += TimeSpan.FromMinutes(random.Next(60, 2400));
        }

        await watched.TendParkAsync(park, Token);
        await other.TendParkAsync(same, Token);
        var lived = await LookAsync(database, park);
        Assert.Equal(lived, await LookAsync(second, same));
        Assert.Contains(lived, line => line.StartsWith("by_insects", StringComparison.Ordinal));
        Assert.Contains(lived, line => line.StartsWith("child", StringComparison.Ordinal));
        var plants = (await database.RowsAsync("SELECT public_id FROM dbo.plant WHERE gardener_id = @park;", ("@park", park.GardenerId))).Select(row => (Guid)row[0]).ToList();
        Assert.True(plants.Count > 25, "Nothing came up.");
        foreach (var plant in plants)
        {
            Assert.True((await watched.ReplayAsync(plant, Token))!.IsExact);
        }

        static async Task<List<string>> LookAsync(TestDatabase where, LivingPark park) => [.. (await where.RowsAsync("""
            SELECT CONCAT_WS(' ', p.place_code, p.planted_at, p.random_seed, g.sequence, p.stage, p.is_alive, p.biological_age_s, p.cleared_at,
                JSON_VALUE(p.state, '$.needs.hydration'), (SELECT COUNT(*) FROM dbo.care_event AS c WHERE c.plant_id = p.plant_id)) AS line
            FROM dbo.plant AS p JOIN dbo.genome AS g ON g.genome_id = p.genome_id WHERE p.gardener_id = @park
            UNION ALL SELECT CONCAT_WS(' ', place_code, moisture, moisture_at, food, leaves) FROM dbo.garden_soil WHERE gardener_id = @park
            UNION ALL SELECT CONCAT_WS(' ', week_start, plant_number, ISNULL(kind_code, 'cross'), found_at, gone_at) FROM dbo.wild_find WHERE gardener_id = @park
            UNION ALL SELECT CONCAT_WS(' ', 'child', c.week_start, c.child_number, ISNULL(c.kind_code, c.kind_codes), c.season_kind_code, c.genome)
            FROM dbo.wild_child AS c JOIN dbo.park AS k ON k.region_code = c.region_code WHERE k.gardener_id = @park
            UNION ALL SELECT CONCAT_WS(' ', 'fell', seed_number, fell_at, gone_at) FROM dbo.ground_seed WHERE gardener_id = @park
            UNION ALL SELECT CONCAT_WS(' ', o.way_code, o.pollinated_at, o.pod_number, o.random_seed, p.place_code)
            FROM dbo.pollination AS o JOIN dbo.plant AS p ON p.plant_id = o.plant_id WHERE p.gardener_id = @park
            ORDER BY line;
            """, ("@park", park.GardenerId))).Select(row => (string)row[0])];
    }

    // R3, 3B and 11B.
    [Fact]
    public async Task ItIsSownOnceWithWhatIsAtHomeInItsZone()
    {
        var region = Find("Santa Barbara");
        var middle = PlantStore.MiddleOf(region.Region);
        await new PlaceStore(database.ConnectionString).AddClimateAsync(middle, Climates.LosAngeles.Climate, Token);
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Store.BeginParkAsync(region, Token))); // by five at the same moment
        var park = Assert.Single(await Store.ListParksAsync(Token), park => park.Region == region.Region);
        var seen = await Store.LookAtParkAsync(park, isDaylight: true, Token);
        Assert.Equal(25, seen.Garden.Plants.Count);
        Assert.Equal(32, seen.Garden.Soil.Count);
        Assert.Equal([(1, true), (2, true), (3, false), (4, false)], seen.Beds.Select(bed => (bed.Number, bed.HasStream)));
        var homes = WildFloraTests.Populations.MaxBy(version => version.CountsFrom)!.FindZone(region.Region.Zone, Region.ZonesAround)!.Homes;
        foreach (var bed in seen.Garden.Plants.GroupBy(plant => plant.Place.Bed))
        {
            var kinds = bed.Select(plant => plant.Kind.Pure!.Code).ToList();
            Assert.Equal(bed.Key == 1 ? 7 : 6, kinds.Count);
            Assert.Equal(homes.Order(), kinds.Where(kind => kind.StartsWith("annual", StringComparison.Ordinal)).Distinct().Order());
        }

        // Nobody can do anything else there, and nobody is told anything for it.
        Assert.Equal(0, await CountAsync("SELECT COUNT(*) FROM dbo.notice WHERE gardener_id = @park;", park));
        Assert.Equal(0, await CountAsync("SELECT COUNT(*) FROM dbo.account WHERE gardener_id = @park;", park));
    }

    // 4B, 2C and R9.
    [Fact]
    public async Task ADryBedIsToldOnceAndWateredOnce()
    {
        _clock.Now = new DateTimeOffset(2027, 6, 11, 18, 0, 0, TimeSpan.Zero);
        var park = await BeginAsync("Fresno", 9, climate: Climates.LosAngeles.Climate);
        var gardeners = new[] { await database.AddGardenerAsync(), await database.AddGardenerAsync() };
        Assert.All((await Store.LookAtParkAsync(park, true, Token)).Beds, bed => Assert.Equal(BedState.Moist, bed.State));
        Assert.False(await Store.WaterBedAsync(park, 3, gardeners[0], Guid.NewGuid(), Token)); // there is nothing to do yet
        var days = 0;
        for (; (await Store.LookAtParkAsync(park, true, Token)).Beds[2].State != BedState.Dry; days++)
        {
            Assert.True(days < 40, "It never got dry.");
            await Store.TellDryParkAsync(park, gardeners, Token);
            _clock.Now += TimeSpan.FromDays(1);
        }

        var before = await CountAsync("SELECT COUNT(*) FROM dbo.notice WHERE kind_code = 'park_dry';", park);
        await Store.TellDryParkAsync(park, gardeners, Token);
        await Store.TellDryParkAsync(park, gardeners, Token);
        Assert.Equal(before == 0 ? 2 : before, await CountAsync("SELECT COUNT(*) FROM dbo.notice WHERE kind_code = 'park_dry';", park));
        Assert.Equal(0, await CountAsync("SELECT COUNT(*) FROM dbo.notice_delivery AS d JOIN dbo.notice AS n ON n.notice_id = d.notice_id WHERE n.kind_code = 'park_dry';", park));

        // The stream keeps its two from that.
        Assert.All((await Store.LookAtParkAsync(park, true, Token)).Beds.Take(2), bed => Assert.NotEqual(BedState.Dry, bed.State));

        // Three at the same moment: one waters it, and for the others it is done. Sending it again is no second time.
        var request = Guid.NewGuid();
        Assert.Single(await Task.WhenAll(Enumerable.Range(0, 3).Select(number => Store.WaterBedAsync(park, 3, gardeners[number % 2], number == 0 ? request : Guid.NewGuid(), Token))), isWatered => isWatered);
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM dbo.park_watering AS w JOIN dbo.park AS k ON k.region_code = w.region_code WHERE k.gardener_id = @park;", park));
        var seen = await Store.LookAtParkAsync(park, true, Token);
        Assert.Equal(BedState.Moist, seen.Beds[2].State);
        Assert.NotEqual(BedState.Moist, seen.Beds[3].State);
        Assert.All(seen.Garden.Soil.Where(soil => soil.Place.Bed == 3), soil => Assert.True(soil.Moisture > 0.5));

        // Not again for two weeks.
        _clock.Now += TimeSpan.FromDays(15);
        await Store.TellDryParkAsync(park, gardeners, Token);
        Assert.Equal(before == 0 ? 4 : before + 2, await CountAsync("SELECT COUNT(*) FROM dbo.notice WHERE kind_code = 'park_dry';", park));
    }

    // 5A.
    [Fact]
    public async Task SeedIsTakenFromARipePodAndOneStays()
    {
        var region = Find("Eugene");
        var park = await BeginAsync("Eugene", 2);
        SeenPark seen;
        List<VisitedPod> ripe;
        while ((ripe = Ripe(seen = await Store.LookAtParkAsync(park, true, Token))).Count < 3)
        {
            Assert.DoesNotContain(seen.Garden.Plants, plant => plant.Pods.Any(pod => pod.SeedsLeft < 3));
            Assert.True(_clock.Now < new DateTimeOffset(2027, 8, 1, 0, 0, 0, TimeSpan.Zero), "No pod got ripe.");
            _clock.Now += TimeSpan.FromDays(2);
            for (var bed = 1; bed <= 4; bed++)
            {
                await Store.WaterBedAsync(park, bed, park.GardenerId, Guid.NewGuid(), Token);
            }
        }

        var unripe = seen.Garden.Plants.SelectMany(plant => plant.Pods.Where(pod => pod.Flowering > plant.LastRipeFlowering)).FirstOrDefault();
        var (finds, gifts) = (Finds, Gifts);
        var gardeners = new List<long>();
        for (var number = 0; number < 4; number++)
        {
            gardeners.Add(await database.AddGardenerAsync());
        }

        // Four want a seed of the same pod at the same moment.
        var outcomes = await Task.WhenAll(gardeners.Select(gardener => TakeAsync(gardener, ripe[0].Id)));
        Assert.Equal((2, 2), (outcomes.Count(outcome => outcome == ParkSeedOutcome.Taken), outcomes.Count(outcome => outcome == ParkSeedOutcome.LastOne)));
        Assert.Equal(1, Ripe(await Store.LookAtParkAsync(park, true, Token)).Single(pod => pod.Id == ripe[0].Id).SeedsLeft);
        Assert.Equal(ParkSeedOutcome.NoSuchPod, await TakeAsync(gardeners[0], Guid.NewGuid()));
        if (unripe is not null)
        {
            Assert.Equal(ParkSeedOutcome.NoSuchPod, await TakeAsync(gardeners[0], unripe.Id));
        }

        // One who comes later takes three, each once however often it is sent, and then none in the wild either.
        var late = await database.AddGardenerAsync();
        await new PlantStore(database.ConnectionString, World, _clock).SetPlaceAsync(late, PlantStore.MiddleOf(region.Region), Token);
        var request = Guid.NewGuid();
        Assert.All(await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => TakeAsync(late, ripe[1].Id, request))), outcome => Assert.Equal(ParkSeedOutcome.Taken, outcome));
        Assert.Equal((2, 2), (await finds.CountFindsLeftAsync(late, region, Token), (await finds.LookAroundAsync(late, Token))!.FindsLeft));
        var week = region.WeekAt(_clock.Now);
        Assert.Equal(FindingOutcome.Taken, await finds.TakeAsync(late, week, 1, Token));
        Assert.Equal(ParkSeedOutcome.Taken, await TakeAsync(late, ripe[2].Id));
        Assert.Equal(ParkSeedOutcome.NoneLeft, await TakeAsync(late, ripe[2].Id));
        Assert.Equal(FindingOutcome.NoneLeft, await finds.TakeAsync(late, week, 2, Token));

        // It comes with a label, and is sown and given on like any other.
        var labels = await gifts.ListAsync(late, Token);
        Assert.Equal(2, labels.Count);
        Assert.All(labels, label =>
        {
            Assert.Equal((null, null, "Eugene", GiftSource.Bred, 1), (label.From, label.By, label.LivingPark, label.Source, label.InDrawer));
            Assert.NotNull(label.SeedParent!.Kind);
        });
        Assert.NotNull((await Store.PlantGivenAsync(late, labels[0].Id, 1, cancellationToken: Token)).PublicId);

        Task<ParkSeedOutcome> TakeAsync(long gardener, Guid pod, Guid? request = null) => gifts.TakeFromParkAsync(seen, region, gardener, pod, request ?? Guid.NewGuid(), World, Token);

        static List<VisitedPod> Ripe(SeenPark seen) =>
            [.. seen.Garden.Plants.SelectMany(plant => plant.Pods.Where(pod => pod.Flowering <= plant.LastRipeFlowering)).OrderByDescending(pod => pod.SeedsLeft)];
    }

    private FindStore Finds => new(database.ConnectionString, World, WildFloraTests.Populations, new OpenRegions(WildFloraTests.Regions), _clock, Store);

    private GiftStore Gifts
    {
        get
        {
            var garden = new GardenStore(database.ConnectionString);
            return new GiftStore(database.ConnectionString, garden, new Herbarium(database.ConnectionString, garden, Store, World), _clock);
        }
    }

    private async Task<int> CountAsync(string sql, LivingPark park) => (int)(await database.ScalarAsync(sql, ("@park", park.GardenerId)))!;

    private static RegionParks Find(string name) => WildFloraTests.Regions.Single(region => region.Name == name);

    private async Task<LivingPark> BeginAsync(string name, long number, Climate? climate = null, TestDatabase? on = null)
    {
        var (region, where) = (Find(name), (on ?? database).ConnectionString);
        var middle = PlantStore.MiddleOf(region.Region);
        await new PlaceStore(where).AddClimateAsync(middle, climate ?? Climates.Seattle.Climate, Token);

        var store = new PlantStore(where, World, _clock);
        await store.BeginParkAsync(region, number, Token);
        return (await store.ListParksAsync(Token)).Single(park => park.Region == region.Region);
    }
}
