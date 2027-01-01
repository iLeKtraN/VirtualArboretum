using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Tests.Genetics;
using VirtualArboretum.Tests.Shared;
using Climates = VirtualArboretum.Environment.World.Tests.Places;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>Seeds on the ground, seedlings and dead plants that rot, with a real SQL Server (docs/spec/phase-3.md, F39 and C8; ADR 0044).</summary>
public class SeedlingTests(TestDatabase database)
{
    private static readonly DateTimeOffset Spring = new(2027, 4, 20, 9, 20, 0, TimeSpan.Zero);

    // Seeds come up on every other day that suits them, so that much happens in a short time.
    private static readonly PlantWorld Busy = TestDatabase.CreateWorld(TestDatabase.GardenRules with { Seedlings = TestDatabase.GardenRules.Seedlings with { ChancePerDay = 0.5 } });

    private readonly TestClock _clock = new(Spring);

    // C5 and C1 with seedlings: who comes up where, and everything about their lives, doesn't depend on who looks.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task AGardenThatSowsItselfDoesntMindWhoIsLooking(int number)
    {
        var random = new Random(number);
        var gardens = new[] { await PlantGardenAsync(), await PlantGardenAsync() };
        var (watched, other) = (gardens[0], gardens[1]);
        List<(DateTimeOffset At, Func<long, Task> Do)> plan =
        [
            (Spring.AddDays(50 + random.Next(20)), async gardener => await Store.ClearAsync(await FirstAsync(gardener), Token)),
            (Spring.AddDays(75), async gardener => Assert.True(await Store.LetSeedsComeUpAsync(gardener, 3, mayComeUp: false, Token))),
            (Spring.AddDays(90), PickUpAsync),
            (Spring.AddDays(100), async gardener => Assert.True(await Store.LetSeedsComeUpAsync(gardener, 3, mayComeUp: true, Token))),
        ];
        var care = Spring;
        while (_clock.Now < Spring.AddDays(115))
        {
            await Store.TurnDaysAsync(watched, Token);
            foreach (var plant in await Garden.ListGardenAsync(watched, Token))
            {
                await Store.CatchUpAsync(plant.PublicId, Token);
            }

            var due = plan.Where(step => step.At <= _clock.Now).ToList();
            plan.RemoveAll(due.Contains);
            var isCare = _clock.Now >= care && _clock.Now < Spring.AddDays(60);
            foreach (var garden in gardens)
            {
                foreach (var (_, act) in due)
                {
                    await act(garden);
                }

                if (isCare)
                {
                    await Store.CareForAllAsync(garden, CareAction.Water, Guid.NewGuid(), Token);
                }
            }

            care = isCare ? _clock.Now.AddHours(50) : care;
            _clock.Now += TimeSpan.FromHours(random.Next(2, 60));
        }

        foreach (var garden in gardens)
        {
            await Store.TurnDaysAsync(garden, Token);
            foreach (var plant in await Garden.ListGardenAsync(garden, Token))
            {
                await Store.CatchUpAsync(plant.PublicId, Token);
            }
        }

        Assert.Empty(plan);
        var lives = await LivesAsync(watched);
        Assert.Equal(lives, await LivesAsync(other));
        Assert.Equal(await GroundAsync(watched), await GroundAsync(other));
        Assert.Equal(await SoilAsync(watched), await SoilAsync(other));
        var all = await Garden.ListAllAsync(watched, Token);
        Assert.InRange(all.Count(plant => plant.IsSelfSown), 4, 60);
        Assert.Contains(all, plant => plant.HasRotted);
        foreach (var plant in all)
        {
            Assert.True((await Store.ReplayAsync(plant.PublicId, Token))!.IsExact);
        }

        async Task<long> PlantGardenAsync()
        {
            var gardener = await AddGardenerAsync(Climates.Singapore);
            foreach (var (founder, seed) in new[] { ("annual-01", 1), ("annual-02", 2), ("annual-03", 3), ("annual-04", 4) })
            {
                await Store.PlantFounderAsync(gardener, founder, seed, spot: Spot.Outdoors, cancellationToken: Token);
            }

            // The same chances for both.
            await database.RowsAsync("UPDATE dbo.garden SET random_seed = @seed WHERE gardener_id = @id;", ("@seed", (long)number), ("@id", gardener));
            return gardener;
        }

        async Task PickUpAsync(long gardener)
        {
            await Store.TurnDaysAsync(gardener, Token);
            if (await Seeds.ListOnGroundAsync(gardener, Token) is [var fallen, ..])
            {
                Assert.True(await Store.PickUpSeedsAsync(gardener, fallen.Origin.Pod, fallen.Seeds, Token));
            }
        }

        async Task<Guid> FirstAsync(long gardener)
        {
            await Store.TurnDaysAsync(gardener, Token);
            return (await Garden.ListGardenAsync(gardener, Token)).MinBy(plant => plant.Place!.Value.Number)!.PublicId;
        }
    }

    // F39 and C8: after two weeks it is gone, its seeds lie there and can be picked up, and after two years those that are left have rotted.
    [Fact]
    public async Task ADeadPlantRotsAndItsSeedsLieThereForTwoYears()
    {
        var gardener = await AddGardenerAsync(Climates.Singapore);
        await LetNothingComeUpAsync(gardener);
        var plant = await LiveOutAsync(gardener);
        var (summary, pods) = (await FindAsync(gardener, plant), (await Garden.ListPodsAsync(gardener, plant, Token))[plant].Where(pod => pod.Number is not null).ToList());
        Assert.NotEmpty(pods);
        Assert.Equal(KeepingOutcome.Kept, await Store.KeepSeedsAsync(gardener, plant, pods[0].Id, [2], Token));
        Assert.Empty(await Seeds.ListOnGroundAsync(gardener, Token));

        _clock.Now = summary.DiedAt!.Value.AddDays(13.9);
        await Store.TurnDaysAsync(gardener, Token);
        Assert.NotNull((await FindAsync(gardener, plant)).Place);
        _clock.Now = summary.DiedAt.Value.AddDays(15);
        await Store.TurnDaysAsync(gardener, Token);
        summary = await FindAsync(gardener, plant);
        Assert.True(summary is { Place: null, HasRotted: true, IsAlive: false, TakenOutAt: null });
        Assert.Null(await Store.CatchUpAsync(plant, Token));
        Assert.Equal(KeepingOutcome.NoSuchPod, await Store.KeepSeedsAsync(gardener, plant, pods[0].Id, [1], Token));

        var ground = await Seeds.ListOnGroundAsync(gardener, Token);
        Assert.Equal((pods.Count * 3) - 1, ground.Sum(fallen => fallen.Seeds.Count));
        var fallen = ground.Single(item => item.Origin.Pod == pods[0].Id);
        Assert.Equal([1, 3], fallen.Seeds);
        Assert.Equal(summary.ClearedAt, fallen.FellAt);
        Assert.Equal(plant, fallen.Origin.SeedParent.Id);
        Assert.False(await Store.PickUpSeedsAsync(await database.AddGardenerAsync(), pods[0].Id, [3], Token)); // somebody else's
        for (var again = 0; again < 2; again++)
        {
            Assert.True(await Store.PickUpSeedsAsync(gardener, pods[0].Id, [3], Token));
            Assert.Equal(2, (await Seeds.ListBredAsync(gardener, Token)).Single().InDrawer);
        }

        _clock.Now = summary.ClearedAt!.Value.AddDays(729);
        await Store.TurnDaysAsync(gardener, Token);
        Assert.NotEmpty(await Seeds.ListOnGroundAsync(gardener, Token));
        _clock.Now += TimeSpan.FromDays(2);
        await Store.TurnDaysAsync(gardener, Token);
        Assert.Empty(await Seeds.ListOnGroundAsync(gardener, Token));
        Assert.False(await Store.PickUpSeedsAsync(gardener, pods[0].Id, [1], Token));
        Assert.Equal(2, (await Seeds.ListBredAsync(gardener, Token)).Single().InDrawer); // those in the drawer never spoil
    }

    // E4, E8, E9: it has parents, starts in the soil as it is, and doesn't call the gardener before they have taken to it.
    [Fact]
    public async Task ASeedlingIsABredPlantThatNobodyPlanted()
    {
        var gardener = await AddGardenerAsync(Climates.Singapore);
        await new PushStore(database.ConnectionString, _clock).SaveDeviceAsync(gardener, new PushAddress($"https://push.example/{Guid.NewGuid()}", "key", "secret"), null, Token);
        var parent = await LiveOutAsync(gardener);
        Assert.True(await Store.ClearAsync(parent, Token));
        Assert.NotEmpty(await Seeds.ListOnGroundAsync(gardener, Token));
        Assert.False((await FindAsync(gardener, parent)).HasRotted);

        PlantSummary? seedling = null;
        for (var day = 0; seedling is null && day < 60; day++)
        {
            _clock.Now += TimeSpan.FromDays(1);
            await Store.TurnDaysAsync(gardener, Token);
            seedling = (await Garden.ListGardenAsync(gardener, Token)).FirstOrDefault(plant => plant.IsSelfSown);
        }

        Assert.NotNull(seedling);
        Assert.Equal(Spot.Outdoors, seedling.Place!.Value.Spot);
        Assert.Equal(1, seedling.Kind.Generation);
        Assert.Equal(parent, (await Garden.FindOriginAsync(seedling.PublicId, Token))!.SeedParent.Id);
        Assert.Contains("self_sown", (await Garden.ReadHistoryAsync(gardener, seedling.PublicId, Token))!.Select(entry => entry.Event?.Detail).OfType<string>().Aggregate(string.Concat), StringComparison.Ordinal);
        Assert.InRange((decimal)(await database.ScalarAsync("SELECT start_moisture FROM dbo.plant WHERE public_id = @id;", ("@id", seedling.PublicId)))!, 0.6m, 1.1m);

        var summary = seedling;
        while (summary.IsAlive)
        {
            _clock.Now += TimeSpan.FromHours(6);
            await Store.CatchUpAsync(seedling.PublicId, Token);
            summary = await FindAsync(gardener, seedling.PublicId);
        }

        Assert.Equal(0, await CountPushesAsync(seedling.PublicId));
        Assert.Equal(1, await database.ScalarAsync(
            "SELECT COUNT(*) FROM dbo.notice AS n JOIN dbo.plant AS p ON p.plant_id = n.plant_id WHERE p.public_id = @id AND n.title LIKE '% has come up by itself' AND n.in_app = 1;",
            ("@id", seedling.PublicId))); // E7
        Assert.NotEqual(0, await CountPushesAsync(parent));

        async Task<int> CountPushesAsync(Guid plant) => (int)(await database.ScalarAsync(
            "SELECT COUNT(*) FROM dbo.notice_delivery AS d JOIN dbo.notice AS n ON n.notice_id = d.notice_id JOIN dbo.plant AS p ON p.plant_id = n.plant_id WHERE p.public_id = @id;",
            ("@id", plant)))!;
    }

    // F40: whoever looks, and whenever, it is found on the same day, and both journals tell it.
    [Fact]
    public async Task APlantThatWarnsIsFoundBesideAStressedOne()
    {
        await database.AddFounderAsync("warns", TestGenetics.FounderWith("WRN=W"));
        List<(Guid Warner, Guid Dry)> pairs = [];
        foreach (var _ in Enumerable.Range(0, 2))
        {
            var gardener = await AddGardenerAsync(Climates.Oslo);
            await LetNothingComeUpAsync(gardener);
            pairs.Add((await PlantAsync(gardener, "warns", 2), await PlantAsync(gardener, "annual-01", 3)));
        }

        // Only the one that warns is cared for.
        for (var day = 0; day < 40; day++)
        {
            foreach (var (warner, _) in pairs)
            {
                await Store.RecordCareAsync(warner, CareAction.Water, Guid.NewGuid(), Token);
            }

            for (var hour = 0; hour < 24; hour += 6)
            {
                _clock.Now += TimeSpan.FromHours(6);
                await Store.CatchUpAsync(pairs[0].Dry, Token);
            }
        }

        List<(string, DateTimeOffset, string?)> told = [];
        foreach (var (warner, dry) in pairs)
        {
            var (found, heard) = (await ReadAsync(warner, PlantEventKinds.TraitDiscovered), await ReadAsync(dry, HistoryEntry.NeighbourWarned));
            Assert.Equal(found.OccurredAt, heard.OccurredAt);
            Assert.Contains("\"trait\":\"WRN\",\"other\":\"annual-01\"".Replace("annual-01", await NameOfAsync(dry), StringComparison.Ordinal), found.Event!.Detail, StringComparison.Ordinal);
            Assert.Contains($"\"other\":\"{await NameOfAsync(warner)}\"", heard.Event!.Detail, StringComparison.Ordinal);
            Assert.True((await Store.ReplayAsync(warner, Token))!.IsExact);
            Assert.True((await Store.ReplayAsync(dry, Token))!.IsExact);
            told.Add((found.Event.Detail!, found.OccurredAt, heard.Event.Detail));
        }

        Assert.Equal(told[0], told[1]);

        async Task<Guid> PlantAsync(long gardener, string founder, int number) => (await Store.PlantFounderAsync(
            gardener, founder, randomSeed: 1, spot: Spot.Outdoors, number: number, cancellationToken: Token)).PublicId!.Value;

        async Task<long> OwnerAsync(Guid plant) => (long)(await database.ScalarAsync("SELECT gardener_id FROM dbo.plant WHERE public_id = @id;", ("@id", plant)))!;

        async Task<string> NameOfAsync(Guid plant) => (await FindAsync(await OwnerAsync(plant), plant)).Kind.Name!;

        async Task<HistoryEntry> ReadAsync(Guid plant, string kind) => Assert.Single(
            (await Garden.ReadHistoryAsync(await OwnerAsync(plant), plant, Token))!,
            entry => entry.Event?.Kind == kind && (kind != PlantEventKinds.TraitDiscovered || entry.Event.Detail!.Contains("WRN", StringComparison.Ordinal)));
    }

    // Decision 8 and F39: a place can be kept free, and nothing comes up in the greenhouse or falls there.
    [Fact]
    public async Task SeedsStayWhereTheyMay()
    {
        var gardener = await AddGardenerAsync(Climates.Singapore);
        var plant = await LiveOutAsync(gardener);
        await LetNothingComeUpAsync(gardener);
        Assert.True(await Store.LetSeedsComeUpAsync(gardener, 5, mayComeUp: true, Token));
        Assert.Equal([5], (await Store.FindSoilAsync(gardener, Token)).Where(place => place.SeedsComeUp).Select(place => place.Place.Number));
        await Store.ClearAsync(plant, Token);
        _clock.Now += TimeSpan.FromDays(60);
        await Store.TurnDaysAsync(gardener, Token);
        var wild = (await Garden.ListAllAsync(gardener, Token)).Where(item => item.IsSelfSown).ToList();
        Assert.NotEmpty(wild);
        Assert.All(wild, item => Assert.True(item.Place is null || item.Place == new GardenPlace(Spot.Outdoors, 5)));

        Assert.False(await Store.LetSeedsComeUpAsync(await database.AddGardenerAsync(), 1, mayComeUp: false, Token)); // no place on the map

        var inside = await database.AddGardenerAsync();
        var indoors = await LiveOutAsync(inside, Spot.Greenhouse);
        _clock.Now += TimeSpan.FromDays(30);
        Assert.NotNull((await FindAsync(inside, indoors)).Place);
        await Store.ClearAsync(indoors, Token);
        Assert.Empty(await Seeds.ListOnGroundAsync(inside, Token));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private PlantStore Store => new(database.ConnectionString, Busy, _clock);

    private GardenStore Garden => new(database.ConnectionString);

    private SeedStore Seeds => new(database.ConnectionString, Busy, SeedShelf.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "seed-shelf.json"))), _clock);

    private async Task<PlantSummary> FindAsync(long gardener, Guid plant) => (await Garden.FindPlantAsync(gardener, plant, Token))!;

    // An annual that is watered and fed until it dies of old age.
    private async Task<Guid> LiveOutAsync(long gardener, Spot spot = Spot.Outdoors)
    {
        var plant = (await Store.PlantFounderAsync(gardener, "annual-01", randomSeed: 1, spot: spot, cancellationToken: Token)).PublicId!.Value;
        while ((await Store.CatchUpAsync(plant, Token))!.Plant.IsAlive)
        {
            await Store.CareForAllAsync(gardener, CareAction.Water, Guid.NewGuid(), Token);
            await Store.CareForAllAsync(gardener, CareAction.Feed, Guid.NewGuid(), Token);
            _clock.Now += TimeSpan.FromHours(20);
        }

        return plant;
    }

    private async Task LetNothingComeUpAsync(long gardener)
    {
        for (var number = 1; number <= 8; number++)
        {
            Assert.True(await Store.LetSeedsComeUpAsync(gardener, number, mayComeUp: false, Token));
        }
    }

    private async Task<long> AddGardenerAsync((Hexagon Place, Climate Climate) where)
    {
        var gardener = await database.AddGardenerAsync();
        await new PlaceStore(database.ConnectionString).AddClimateAsync(where.Place, where.Climate, Token);
        await Store.SetPlaceAsync(gardener, where.Place, Token);
        await Store.TurnDaysAsync(gardener, Token);
        return gardener;
    }

    private Task<List<string>> LivesAsync(long gardener) => TextsAsync(
        """
        SELECT CONCAT_WS(' ', place_code, stage, is_alive, biological_age_s, state_as_of, CAST(state AS nvarchar(max)), planted_at, cleared_at, has_rotted, start_moisture, next_event_at,
            (SELECT SUM(food + drying_share + water) FROM dbo.plant_day AS d WHERE d.plant_id = p.plant_id),
            (SELECT STRING_AGG(CONCAT(kind, ' ', occurred_at), ',') WITHIN GROUP (ORDER BY plant_event_id) FROM dbo.plant_event AS e WHERE e.plant_id = p.plant_id),
            (SELECT STRING_AGG(CONCAT(way_code, ' ', pod_number, ' ', pollinated_at, ' ', generation), ',') WITHIN GROUP (ORDER BY pollination_id) FROM dbo.pollination AS o WHERE o.plant_id = p.plant_id),
            (SELECT CONVERT(varchar(64), hash, 2) FROM dbo.genome AS g WHERE g.genome_id = p.genome_id))
        FROM dbo.plant AS p WHERE gardener_id = @id ORDER BY plant_id;
        """, gardener);

    private Task<List<string>> GroundAsync(long gardener) => TextsAsync(
        """
        SELECT CONCAT_WS(' ', o.pollinated_at, o.pod_number, s.seed_number, s.fell_at, s.gone_at) FROM dbo.ground_seed AS s
        JOIN dbo.pollination AS o ON o.pollination_id = s.pollination_id WHERE s.gardener_id = @id ORDER BY s.fell_at, o.plant_id, o.pod_number, s.seed_number;
        """, gardener);

    private Task<List<string>> SoilAsync(long gardener) => TextsAsync(
        "SELECT CONCAT_WS(' ', place_code, moisture, moisture_at, food, leaves, drying_share, seeds_come_up) FROM dbo.garden_soil WHERE gardener_id = @id ORDER BY place_code;", gardener);

    private async Task<List<string>> TextsAsync(string sql, object id) => [.. (await database.RowsAsync(sql, ("@id", id))).Select(row => (string)row[0])];
}
