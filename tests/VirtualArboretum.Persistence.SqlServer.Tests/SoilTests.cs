using Microsoft.Data.SqlClient;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Environment.World.Tests;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Tests.Shared;
using Climates = VirtualArboretum.Environment.World.Tests.Places;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>The soil outdoors with a real SQL Server (docs/spec/phase-3.md, F36 to F38 and F42; ADR 0044).</summary>
public class SoilTests(TestDatabase database)
{
    private static readonly DateTimeOffset Spring = new(2027, 4, 20, 9, 20, 0, TimeSpan.Zero);

    private readonly TestClock _clock = new(Spring);

    // C5 and C1: however often anyone looks, every plant, its days and the soil come out the same, and so do their replays.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task AGardenDoesntMindWhoIsLooking(int number)
    {
        var random = new Random(number);
        var (watched, other) = (await PlantGardenAsync(), await PlantGardenAsync());
        List<(DateTimeOffset At, Func<(long Gardener, List<Guid> Plants), Task> Do)> plan =
        [
            (At(6), garden => Store.MoveAsync(garden.Plants[4], Spot.Outdoors, 8, Token)), // from the greenhouse
            (At(9), garden => Store.MoveAsync(garden.Plants[0], Spot.Outdoors, 7, Token)), // to an empty place
            (At(12), garden => Store.MoveAsync(garden.Plants[1], Spot.Outdoors, 8, Token)), // two change places
            (At(15), garden => Store.ClearAsync(garden.Plants[2], Token)),
            (At(18), garden => Store.MoveAsync(garden.Plants[1], Spot.Greenhouse, cancellationToken: Token)),
            (At(18.3), garden => Store.MoveAsync(garden.Plants[1], Spot.Outdoors, 2, Token)),
            (At(21), garden => SetPlaceAsync(garden.Gardener, Climates.Singapore)),
        ];
        var care = Spring.AddDays(3);
        while (_clock.Now < Spring.AddDays(70))
        {
            await Store.CatchUpAsync(watched.Plants[random.Next(5)], Token);
            if (random.Next(3) == 0)
            {
                await Store.FindSoilAsync(watched.Gardener, Token);
            }

            var due = plan.Where(step => step.At <= _clock.Now).ToList();
            plan.RemoveAll(due.Contains);
            var isCare = _clock.Now >= care && _clock.Now < Spring.AddDays(30);
            foreach (var garden in new[] { watched, other })
            {
                foreach (var (_, act) in due)
                {
                    await act(garden);
                }

                if (isCare)
                {
                    await Store.CareForAllAsync(garden.Gardener, CareAction.Water, Guid.NewGuid(), Token);
                }
            }

            care = isCare ? _clock.Now.AddHours(random.Next(50, 90)) : care;
            _clock.Now += TimeSpan.FromMinutes(random.Next(10, 900));
        }

        await Store.TurnDaysAsync(watched.Gardener, Token);
        await Store.TurnDaysAsync(other.Gardener, Token);
        Assert.Empty(plan);
        var days = await DaysAsync(watched.Gardener);
        Assert.InRange(days.Count, 60, 400);
        Assert.Equal(days, await DaysAsync(other.Gardener));
        Assert.Equal(await SoilAsync(watched.Gardener), await SoilAsync(other.Gardener));

        foreach (var plant in watched.Plants.Zip(other.Plants))
        {
            await Store.CatchUpAsync(plant.First, Token);
            await Store.CatchUpAsync(plant.Second, Token);
            Assert.Equal(await LifeAsync(plant.First), await LifeAsync(plant.Second));
            Assert.True((await Store.ReplayAsync(plant.First, Token))!.IsExact);
            Assert.True((await Store.ReplayAsync(plant.Second, Token))!.IsExact);
        }

        DateTimeOffset At(double day) => Spring.AddDays(day).AddHours(random.Next(20));

        async Task<(long Gardener, List<Guid> Plants)> PlantGardenAsync()
        {
            var gardener = await AddGardenerAsync(Climates.Seattle);
            var plants = new List<Guid>();
            foreach (var founder in new[] { "annual-01", "shrub-01", "annual-02", "annual-03" })
            {
                plants.Add(await PlantAsync(gardener, founder));
            }

            plants.Add(await PlantAsync(gardener, "annual-04", Spot.Greenhouse));

            // The same chances for both, or other seeds would come up.
            await database.RowsAsync("UPDATE dbo.garden SET random_seed = @seed WHERE gardener_id = @id;", ("@seed", (long)number), ("@id", gardener));
            return (gardener, plants);
        }
    }

    // C1: until its garden is first settled a plant has no such days, and what it lived by then stays as it was.
    [Fact]
    public async Task ALifeFromBeforeStaysAsItWas()
    {
        var gardener = await AddGardenerAsync(Climates.Seattle);
        var (plant, neighbour) = (await PlantAsync(gardener, "annual-01"), await PlantAsync(gardener, "annual-02"));
        await database.RowsAsync("DELETE dbo.garden_soil WHERE gardener_id = @id; UPDATE dbo.garden SET day_started_at = NULL, next_day_at = NULL WHERE gardener_id = @id;", ("@id", gardener));
        _clock.Now += TimeSpan.FromDays(4); // the program wasn't running, and then it is the new one
        var before = (await Store.CatchUpAsync(plant, Token))!.Plant;
        Assert.Equal(0, await CountDaysAsync(plant));
        var alone = new PlantLife(
            ReviewedFiles.Founder("annual-01"), randomSeed: 1, before.AsOf - TimeSpan.FromHours((4 * 24) - 1), TestDatabase.Rules, TestDatabase.Rules, compressionFactor: 9);
        var lived = alone.Advance(alone.Start(), before.AsOf, [], Climates.Seattle.Outdoors()).Checkpoint;
        Assert.Equal(lived.State.Write(), before.State.Write());

        _clock.Now += TimeSpan.FromDays(2);
        await Store.CatchUpAsync(plant, Token);
        Assert.Equal(2, await CountDaysAsync(plant));
        Assert.Equal(2, await CountDaysAsync(neighbour));
        var replay = (await Store.ReplayAsync(plant, Token))!;
        Assert.True(replay.IsExact);
        Assert.Equal(before.Stage, replay.Moments.Single(moment => moment.At == before.AsOf).Stage);
        Assert.Equal(51063, (await Assert.ThrowsAsync<SqlException>(() => database.RowsAsync("UPDATE dbo.plant_day SET food = 0;"))).Number);
    }

    [Fact]
    public async Task APlantLeavesItsPlaceMoistAndTakesItsOwnWaterAlong()
    {
        var gardener = await AddGardenerAsync(Climates.Phoenix);
        var plant = await PlantAsync(gardener, "annual-01");
        var clock = _clock.Now = _clock.Now.AddDays(3);
        var visit = (await Store.MoveAsync(plant, Spot.Outdoors, 6, Token)).Visit!;
        Assert.InRange(visit.Plant.State.Needs.Hydration, 0, 0.8);
        var soil = await Store.FindSoilAsync(gardener, Token);
        Assert.Equal(visit.Plant.State.Needs.Hydration, soil[0].Moisture, 6);

        // It dries on without a plant, and taking the plant out leaves the other place as it was too.
        _clock.Now = clock.AddHours(5);
        Assert.True((await Store.FindSoilAsync(gardener, Token))[0].Moisture < soil[0].Moisture);
        var last = (await Store.CatchUpAsync(plant, Token))!.Plant.State.Needs.Hydration;
        Assert.True(await Store.ClearAsync(plant, Token));
        Assert.Equal(last, (await Store.FindSoilAsync(gardener, Token))[5].Moisture, 6);
    }

    // An empty garden has weather too, and its days don't wait for a plant.
    [Fact]
    public async Task AnEmptyGardenGoesOn()
    {
        var gardener = await AddGardenerAsync(Climates.Phoenix);
        Assert.Equal(8, (await Store.FindSoilAsync(gardener, Token)).Count(place => place is { Moisture: 1, Cover: 0, SlowerDrying: 0 }));
        Assert.DoesNotContain(gardener, await Store.FindGardensToTurnAsync(Token));
        _clock.Now += TimeSpan.FromDays(4);
        Assert.Contains(gardener, await Store.FindGardensToTurnAsync(Token));
        await Store.TurnDaysAsync(gardener, Token);
        Assert.DoesNotContain(gardener, await Store.FindGardensToTurnAsync(Token));
        Assert.All(await Store.FindSoilAsync(gardener, Token), place => Assert.InRange(place.Moisture, 0, 0.7));

        Assert.Empty(await Store.FindSoilAsync(await database.AddGardenerAsync(), Token)); // who has no place on the map
    }

    [Fact]
    public async Task ADeadPlantFeedsTheSoilOnceEvenIfItIsClearedOnTheSameDay()
    {
        // The same plant dies in two gardens. One is cleared at once, the other a few days later.
        var (early, late) = (await AddGardenerAsync(Climates.Phoenix), await AddGardenerAsync(Climates.Phoenix));
        var (first, second) = (await PlantAsync(early, "annual-01"), await PlantAsync(late, "annual-01"));
        _clock.Now += TimeSpan.FromDays(2);
        while ((await Store.CatchUpAsync(first, Token))!.Plant.IsAlive)
        {
            _clock.Now += TimeSpan.FromHours(1);
        }

        await Store.CatchUpAsync(second, Token);
        Assert.True(await Store.ClearAsync(first, Token));
        _clock.Now += TimeSpan.FromDays(3);
        await Store.TurnDaysAsync(early, Token);
        await Store.TurnDaysAsync(late, Token);
        var settled = await FoodAsync(late);
        Assert.True((decimal)(await database.ScalarAsync("SELECT SUM(leaves) FROM dbo.garden_soil WHERE gardener_id = @id;", ("@id", late)))! > 0);
        Assert.Equal(settled, await FoodAsync(early), 4);
        _clock.Now += TimeSpan.FromDays(3);
        Assert.True(await Store.ClearAsync(second, Token));
        Assert.Equal(settled, await FoodAsync(late), 4);

        async Task<double> FoodAsync(long gardener) =>
            (double)(await database.ScalarAsync("SELECT CAST(SUM(food + leaves) AS float) FROM dbo.garden_soil WHERE gardener_id = @id;", ("@id", gardener)))!;
    }

    [Fact]
    public void ADayStartsAtMidnightByTheSun()
    {
        Assert.Equal(new DateTimeOffset(2027, 4, 21, 9, 0, 0, TimeSpan.Zero), PlantStore.NextDay(Climates.Seattle.Place, new DateTimeOffset(2027, 4, 20, 9, 0, 0, TimeSpan.Zero)));
        Assert.Equal(new DateTimeOffset(2027, 4, 20, 18, 0, 0, TimeSpan.Zero), PlantStore.NextDay(Climates.Singapore.Place, new DateTimeOffset(2027, 4, 20, 9, 0, 0, TimeSpan.Zero)));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private PlantStore Store => new(database.ConnectionString, TestDatabase.World, _clock);

    private async Task<Guid> PlantAsync(long gardener, string founder, Spot spot = Spot.Outdoors) =>
        (await Store.PlantFounderAsync(gardener, founder, randomSeed: 1, spot: spot, cancellationToken: Token)).PublicId!.Value;

    private async Task<long> AddGardenerAsync((Hexagon Place, Climate Climate) where)
    {
        var gardener = await database.AddGardenerAsync();
        await SetPlaceAsync(gardener, where);
        return gardener;
    }

    private async Task SetPlaceAsync(long gardener, (Hexagon Place, Climate Climate) where)
    {
        await new PlaceStore(database.ConnectionString).AddClimateAsync(where.Place, where.Climate, Token);
        await Store.SetPlaceAsync(gardener, where.Place, Token);
    }

    private async Task<int> CountDaysAsync(Guid plant) => (int)(await database.ScalarAsync(
        "SELECT COUNT(*) FROM dbo.plant_day AS d JOIN dbo.plant AS p ON p.plant_id = d.plant_id WHERE p.public_id = @id;", ("@id", plant)))!;

    private async Task<List<string>> DaysAsync(long gardener) => await TextsAsync(
        """
        SELECT CONCAT_WS(' ', DENSE_RANK() OVER (ORDER BY d.plant_id), d.since, d.drying_share, d.food, d.water, d.biological_age_s, d.food_kept)
        FROM dbo.plant_day AS d JOIN dbo.plant AS p ON p.plant_id = d.plant_id WHERE p.gardener_id = @id ORDER BY d.plant_id, d.since;
        """, gardener);

    private async Task<List<string>> SoilAsync(long gardener) => await TextsAsync(
        "SELECT CONCAT_WS(' ', place_code, moisture, moisture_at, food, leaves, drying_share) FROM dbo.garden_soil WHERE gardener_id = @id ORDER BY place_code;", gardener);

    private async Task<List<string>> LifeAsync(Guid plant) => await TextsAsync(
        """
        SELECT CONCAT_WS(' ', stage, is_alive, biological_age_s, state_as_of, CAST(state AS nvarchar(max)), next_event_at, next_event_kind, rested_hours,
            (SELECT STRING_AGG(CONCAT(kind, ' ', occurred_at), ',') WITHIN GROUP (ORDER BY plant_event_id) FROM dbo.plant_event AS e WHERE e.plant_id = p.plant_id))
        FROM dbo.plant AS p WHERE public_id = @id;
        """, plant);

    private async Task<List<string>> TextsAsync(string sql, object id) => [.. (await database.RowsAsync(sql, ("@id", id))).Select(row => (string)row[0])];
}
