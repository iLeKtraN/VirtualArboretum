using Microsoft.Data.SqlClient;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Tests.Shared;
using Climates = VirtualArboretum.Environment.World.Tests.Places;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>Twelve places and what can be done with the plants in them (docs/spec/phase-3.md, part 1), with a real SQL Server.</summary>
public class GardenTests(TestDatabase database)
{
    private static readonly DateTimeOffset Spring = new(2027, 5, 10, 8, 20, 0, TimeSpan.Zero);

    private readonly TestClock _clock = new(Spring);

    [Fact]
    public async Task EveryPlaceHoldsOnePlant()
    {
        var gardener = await GardenerAsync(hasPlace: true);
        foreach (var place in GardenPlace.All)
        {
            Assert.Equal(PlantingOutcome.Planted, (await PlantAsync(gardener, place.Spot)).Outcome);
        }

        Assert.Equal(12, GardenPlace.All.Count);
        Assert.Equal(GardenPlace.All, (await Garden.ListGardenAsync(gardener, Token)).Select(plant => plant.Place!.Value).OrderBy(place => place.Spot).ThenBy(place => place.Number));
        Assert.Equal(PlantingOutcome.PlaceIsTaken, (await PlantAsync(gardener, Spot.Greenhouse)).Outcome);
        Assert.Equal(PlantingOutcome.PlaceIsTaken, (await PlantAsync(gardener, Spot.Outdoors, 8)).Outcome);

        // Clearing one makes room there and nowhere else.
        var third = await FindAsync(gardener, new GardenPlace(Spot.Outdoors, 3));
        Assert.True(await Store().ClearAsync(third, Token));
        Assert.False(await Store().ClearAsync(third, Token));
        Assert.Equal(PlantingOutcome.PlaceIsTaken, (await PlantAsync(gardener, Spot.Outdoors, 4)).Outcome);
        Assert.Equal(PlantingOutcome.PlaceIsTaken, (await PlantAsync(gardener, Spot.Outdoors, 9)).Outcome);
        var next = (await PlantAsync(gardener, Spot.Outdoors)).PublicId!.Value;
        Assert.Equal(next, await FindAsync(gardener, new GardenPlace(Spot.Outdoors, 3)));
    }

    [Fact]
    public async Task SeedsPlantedAtTheSameMomentGetPlacesOfTheirOwn()
    {
        var gardener = await GardenerAsync();
        var results = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => PlantAsync(gardener, Spot.Greenhouse)));
        Assert.Equal(4, results.Count(result => result.Outcome == PlantingOutcome.Planted));
        Assert.Equal(4, (await Garden.ListGardenAsync(gardener, Token)).Select(plant => plant.Place).Distinct().Count());
    }

    // F6. Inside to outside is a move, one place to the next isn't.
    [Fact]
    public async Task PlantsChangePlaces()
    {
        var gardener = await GardenerAsync(hasPlace: true);
        var (inside, outside) = ((await PlantAsync(gardener, Spot.Greenhouse)).PublicId!.Value, (await PlantAsync(gardener, Spot.Outdoors, 6)).PublicId!.Value);
        _clock.Now += TimeSpan.FromDays(3);

        var result = await Store().MoveAsync(inside, Spot.Outdoors, 6, Token);
        Assert.Equal((MoveOutcome.Moved, Spot.Outdoors), (result.Outcome, result.Visit!.Spot.Spot));
        Assert.Equal((inside, outside), (await FindAsync(gardener, new GardenPlace(Spot.Outdoors, 6)), await FindAsync(gardener, new GardenPlace(Spot.Greenhouse, 1))));
        Assert.Equal(Spot.Greenhouse, (await Store().CatchUpAsync(outside, Token))!.Spot.Spot);

        await Store().MoveAsync(inside, Spot.Outdoors, 1, Token);
        await Store().MoveAsync(inside, Spot.Outdoors, cancellationToken: Token); // it is there already
        Assert.Equal(inside, await FindAsync(gardener, new GardenPlace(Spot.Outdoors, 1)));
        Assert.Equal([HistoryEntry.Moved], await MovesAsync(gardener, inside));
        Assert.Equal([HistoryEntry.Moved, HistoryEntry.PlantedIn], await MovesAsync(gardener, outside));

        _clock.Now += TimeSpan.FromDays(1);
        foreach (var plant in new[] { inside, outside })
        {
            await Store().CatchUpAsync(plant, Token);
            Assert.True((await Store().ReplayAsync(plant, Token))!.IsExact);
        }
    }

    [Fact]
    public async Task SwapsAtTheSameMomentLoseNobody()
    {
        var gardener = await GardenerAsync(hasPlace: true);
        var plants = new List<Guid>();
        foreach (var spot in new[] { Spot.Greenhouse, Spot.Greenhouse, Spot.Outdoors, Spot.Outdoors })
        {
            plants.Add((await PlantAsync(gardener, spot)).PublicId!.Value);
        }

        var random = new Random(1);
        var moves = Enumerable.Range(0, 24).Select(_ => (Plant: plants[random.Next(4)], Spot: (Spot)random.Next(2), Number: random.Next(1, 3))).ToList();
        await Task.WhenAll(
            Task.WhenAll(moves.Select(move => Store().MoveAsync(move.Plant, move.Spot, move.Number, Token))),
            Task.WhenAll(plants.Select(plant => Store().CatchUpAsync(plant, Token))),
            Store().CareForAllAsync(gardener, CareAction.Feed, Guid.NewGuid(), Token));

        var garden = await Garden.ListGardenAsync(gardener, Token);
        Assert.Equal(plants.Order(), garden.Select(plant => plant.PublicId).Order());
        foreach (var plant in garden)
        {
            Assert.Equal(plant.Place!.Value.Spot, (await Store().CatchUpAsync(plant.PublicId, Token))!.Spot.Spot);
        }
    }

    // F7. It died unseen, and keeps its place until it is cleared.
    [Fact]
    public async Task ADeadPlantKeepsItsPlace()
    {
        var gardener = await GardenerAsync();
        var first = (await PlantAsync(gardener, Spot.Greenhouse)).PublicId!.Value;
        _clock.Now += TimeSpan.FromDays(20);
        var second = (await PlantAsync(gardener, Spot.Greenhouse)).PublicId!.Value;

        Assert.Equal(MoveOutcome.PlaceIsTaken, (await Store().MoveAsync(second, Spot.Greenhouse, 1, Token)).Outcome);
        Assert.Equal(MoveOutcome.PlantIsDead, (await Store().MoveAsync(first, Spot.Greenhouse, 2, Token)).Outcome);
        Assert.Empty(await Garden.ListPastPlantsAsync(gardener, Token));

        Assert.True(await Store().ClearAsync(first, Token));
        var past = Assert.Single(await Garden.ListPastPlantsAsync(gardener, Token));
        Assert.Equal((first, "neglect", null), (past.PublicId, past.CauseOfDeath, past.TakenOutAt));
        Assert.Equal(second, Assert.Single(await Garden.ListGardenAsync(gardener, Token)).PublicId);
        Assert.Equal(MoveOutcome.Moved, (await Store().MoveAsync(second, Spot.Greenhouse, 1, Token)).Outcome);
    }

    // F8. It stays as it was, and nothing about it is told any more.
    [Fact]
    public async Task APlantTakenOutLivesNoFurther()
    {
        var gardener = await GardenerAsync();
        var plant = (await PlantAsync(gardener, Spot.Greenhouse)).PublicId!.Value;
        await new PushStore(database.ConnectionString, _clock).SaveDeviceAsync(gardener, new PushAddress($"https://push.example/{Guid.NewGuid()}", "key", "secret"), null, Token);
        _clock.Now += TimeSpan.FromDays(2.2);
        Assert.True(await Store().ClearAsync(plant, Token));
        var state = await StateAsync();
        var takenOutAt = _clock.Now;
        Assert.Equal(0, await database.ScalarAsync("""
            SELECT COUNT(*) FROM dbo.notice_delivery AS d JOIN dbo.notice AS n ON n.notice_id = d.notice_id WHERE n.gardener_id = @gardener AND d.status_code = 'pending';
            """, ("@gardener", gardener)));

        _clock.Now += TimeSpan.FromDays(10);
        Assert.DoesNotContain(plant, await Store().FindDuePlantsAsync(Token));
        Assert.Null(await Store().CatchUpAsync(plant, Token));
        Assert.Null(await Store().RecordCareAsync(plant, CareAction.Water, Guid.NewGuid(), Token));
        Assert.Equal(MoveOutcome.NoSuchPlant, (await Store().MoveAsync(plant, Spot.Greenhouse, 2, Token)).Outcome);
        Assert.Equal(0, await Store().CareForAllAsync(gardener, CareAction.Water, Guid.NewGuid(), Token));
        Assert.Equal(state, await StateAsync());

        Assert.True((await Store().ReplayAsync(plant, Token))!.IsExact);
        var past = Assert.Single(await Garden.ListPastPlantsAsync(gardener, Token));
        Assert.Equal((takenOutAt, null), (past.TakenOutAt!.Value, past.DiedAt));
        Assert.Equal(HistoryEntry.TakenOut, (await Garden.ReadHistoryAsync(gardener, plant, Token))![0].Event!.Kind);

        async Task<object?> StateAsync() =>
            await database.ScalarAsync("SELECT CONCAT(state_as_of, CAST(state AS nvarchar(max))) FROM dbo.plant WHERE public_id = @id;", ("@id", plant));
    }

    // F1 in the database itself, whatever the program does.
    [Fact]
    public async Task TheDatabaseKeepsPlacesToThemselves()
    {
        var gardener = await GardenerAsync();
        await PlantAsync(gardener, Spot.Greenhouse);
        var second = (await PlantAsync(gardener, Spot.Greenhouse)).PublicId!.Value;
        Assert.Equal(2601, await FailAsync("UPDATE dbo.plant SET place_code = 'greenhouse_1' WHERE public_id = @id;", ("@id", second)));
        Assert.Equal(547, await FailAsync("UPDATE dbo.plant SET place_code = 'greenhouse_5' WHERE public_id = @id;", ("@id", second)));
        Assert.Equal(547, await FailAsync("UPDATE dbo.plant SET place_code = NULL WHERE public_id = @id;", ("@id", second)));
    }

    // C2, F5 and F11: all seven kinds, looked after only with the two buttons, by day and when something is asked for.
    [Fact]
    public async Task TwelvePlantsLiveWellOnAtMostFourVisitsAWeek()
    {
        // Four places in the greenhouse to a gardener, so three gardeners who always come together.
        var gardeners = new List<long>();
        for (var index = 0; index < 12; index++)
        {
            if (index % 4 == 0)
            {
                gardeners.Add(await GardenerAsync());
            }

            Assert.Equal(PlantingOutcome.Planted, (await Store().PlantFounderAsync(gardeners[^1], $"annual-0{(index % 7) + 1}", index, cancellationToken: Token)).Outcome);
        }

        var plants = new HashSet<Guid>();
        foreach (var gardener in gardeners)
        {
            plants.UnionWith((await Garden.ListGardenAsync(gardener, Token)).Select(plant => plant.PublicId));
        }

        var visits = new List<DateTimeOffset>();
        while (_clock.Now < Spring.AddDays(21))
        {
            var isAsking = false;
            foreach (var plant in (await Store().FindDuePlantsAsync(Token)).Where(plants.Contains))
            {
                var events = (await Store().CatchUpAsync(plant, Token))!.NewEvents;
                Assert.DoesNotContain(events, item => item.Kind == PlantEventKinds.Stressed);
                Assert.All(events.Where(item => item.Kind == PlantEventKinds.Died), item => Assert.Contains("old_age", item.Detail));
                isAsking |= events.Any(item => item.Kind is PlantEventKinds.NeedsWater or PlantEventKinds.NeedsFood);
            }

            if (isAsking)
            {
                while (_clock.Now.Hour is < 7 or > 21)
                {
                    _clock.Now += TimeSpan.FromHours(1);
                }

                visits.Add(_clock.Now);
                foreach (var gardener in gardeners)
                {
                    await Store().CareForAllAsync(gardener, CareAction.Water, Guid.NewGuid(), Token);
                    await Store().CareForAllAsync(gardener, CareAction.Feed, Guid.NewGuid(), Token);
                }
            }

            _clock.Now += TimeSpan.FromHours(1);
        }

        Assert.InRange(visits.Count, 6, 12);
        Assert.All(visits, first => Assert.InRange(visits.Count(visit => visit >= first && visit < first.AddDays(7)), 1, 4));

        // By now they are in flower, and everything they show has its specimen.
        var specimens = await Herbarium.ReadAsync(gardeners[0], Token);
        Assert.Equal(["annual-01", "annual-02", "annual-03", "annual-04"], Codes(SpecimenGroup.Kind).Order());
        Assert.Equal(["red", "white", "yellow"], Codes(SpecimenGroup.FlowerColour).Order());
        Assert.All(specimens, specimen => Assert.True(specimen.Finding.Pressed.Looks.Flowers.Opened > 0));
        Assert.Equal(specimens, await Herbarium.ReadAsync(gardeners[0], Token), (one, other) => one.Plant == other.Plant && one.Finding == other.Finding);

        IEnumerable<string> Codes(SpecimenGroup group) => specimens.Where(specimen => specimen.Finding.Group == group).Select(specimen => specimen.Finding.Code);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private GardenStore Garden => new(database.ConnectionString);

    private Herbarium Herbarium => new(database.ConnectionString, Garden, Store(), TestDatabase.World);

    private PlantStore Store() => new(database.ConnectionString, TestDatabase.World, _clock);

    private async Task<long> GardenerAsync(bool hasPlace = false)
    {
        var gardener = await database.AddGardenerAsync();
        if (hasPlace)
        {
            var (seattle, climate) = Climates.Seattle;
            await new PlaceStore(database.ConnectionString).AddClimateAsync(seattle, climate, Token);
            await Store().SetPlaceAsync(gardener, seattle, Token);
        }

        return gardener;
    }

    private Task<PlantingResult> PlantAsync(long gardener, Spot spot, int? number = null) =>
        Store().PlantFounderAsync(gardener, "annual-01", 0, spot: spot, number: number, cancellationToken: Token);

    private async Task<Guid> FindAsync(long gardener, GardenPlace place) =>
        (await Garden.ListGardenAsync(gardener, Token)).Single(plant => plant.Place == place).PublicId;

    // Newest first.
    private async Task<IEnumerable<string>> MovesAsync(long gardener, Guid plant) =>
        (await Garden.ReadHistoryAsync(gardener, plant, Token))!.Select(entry => entry.Event?.Kind).OfType<string>()
            .Where(kind => kind is HistoryEntry.Moved or HistoryEntry.PlantedIn or HistoryEntry.PlaceChanged);

    private async Task<int> FailAsync(string sql, params (string, object)[] parameters) =>
        (await Assert.ThrowsAsync<SqlException>(() => database.RowsAsync(sql, parameters))).Number;
}
