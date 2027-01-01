using System.Data;
using System.Text.Json;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

// The soil outdoors, settled once a day for the whole garden (ADR 0044). No plant outdoors lives past the start of a day before that is done,
// so it comes out the same whenever anyone looks.
public sealed partial class PlantStore
{
    /// <summary>The soil of a gardener's eight places outdoors, up to this hour. Empty if they have set no place on the map.</summary>
    public async Task<IReadOnlyList<PlaceSoil>> FindSoilAsync(long gardenerId, CancellationToken cancellationToken = default)
    {
        await TurnDaysAsync(gardenerId, cancellationToken);
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        return await ReadSoilNowAsync(work, gardenerId, Now(), cancellationToken);
    }

    private async Task<IReadOnlyList<PlaceSoil>> ReadSoilNowAsync(Work work, long gardenerId, DateTimeOffset moment, CancellationToken cancellationToken)
    {
        if (await PlaceStore.ReadPlaceOfAsync(work, gardenerId, cancellationToken) is not { } home
            || await ReadSoilAsync(work, gardenerId, cancellationToken) is not { Count: > 0 } soil)
        {
            return [];
        }

        var places = (await FindPlotAsync(work, gardenerId, cancellationToken)).Places;
        var now = StepGrid.AtOrBefore(moment);
        var (outdoors, _) = await Surroundings.ReadZoneAsync(work, _world, home.Hexagon.Code, soil.Min(place => place.MoistureAt), cancellationToken);
        return [.. soil.Select((place, index) => new PlaceSoil(
            places[index], Math.Min(1, Soil.DryOut(place, now, outdoors).Moisture), place.Food / _world.GardenRules.Soil.Food.Most, Soil.CoverOf(place), 1 - place.DryingShare, place.SeedsComeUp))];
    }

    /// <summary>The gardeners whose garden has a day to begin, so that even an empty one goes on by the weather that was forecast.</summary>
    public Task<List<long>> FindGardensToTurnAsync(CancellationToken cancellationToken = default) => Work.ReadAsync(
        _connectionString,
        "SELECT gardener_id FROM dbo.garden WHERE next_day_at <= @now ORDER BY next_day_at;",
        reader => reader.GetInt64(0),
        cancellationToken,
        ("@now", Now()));

    /// <summary>Begins every day of a garden that has come since the last time. Mostly there is none, and then nothing is locked.</summary>
    public async Task TurnDaysAsync(long gardenerId, CancellationToken cancellationToken = default)
    {
        var isSettled = await Work.ReadAsync(
            _connectionString,
            """
            SELECT 1 FROM dbo.gardener AS o
            LEFT JOIN dbo.garden AS g ON g.gardener_id = o.gardener_id
            WHERE o.gardener_id = @gardener_id AND (o.zone_code IS NULL OR g.next_day_at > @now);
            """,
            reader => reader.GetInt32(0),
            cancellationToken,
            ("@gardener_id", gardenerId),
            ("@now", Now()));
        if (isSettled.Count > 0)
        {
            return;
        }

        // A park that stood still for months is caught up in parts, so that none of them takes long.
        for (var isDone = false; !isDone;)
        {
            await using var work = await Work.StartAsync(_connectionString, cancellationToken);
            var garden = await LockGardenAsync(work, gardenerId, cancellationToken);
            var now = Now();
            var next = (await FindPlotAsync(work, gardenerId, cancellationToken)).IsPark ? (await EnsureGardenAsync(work, gardenerId, now, cancellationToken)).NextDayAt : null;
            isDone = !(next + MostAtOnce < now);
            await TurnDaysAsync(work, gardenerId, garden, isDone ? now : next!.Value + MostAtOnce, cancellationToken);
            await CommitAsync(work, cancellationToken);
        }
    }

    private async Task TurnDaysOfAsync(Guid plant, CancellationToken cancellationToken)
    {
        var owners = await Work.ReadAsync(
            _connectionString, "SELECT gardener_id FROM dbo.plant WHERE public_id = @public_id;", reader => reader.GetInt64(0), cancellationToken, ("@public_id", plant));
        foreach (var owner in owners)
        {
            await TurnDaysAsync(owner, cancellationToken);
        }
    }

    // The garden has to be locked, and none of its plants yet.
    private async Task TurnDaysAsync(
        Work work, long gardenerId, Dictionary<GardenPlace, Guid> garden, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await PlaceStore.ReadPlaceOfAsync(work, gardenerId, cancellationToken) is not { } home)
        {
            return;
        }

        var hour = StepGrid.AtOrBefore(now);
        var plot = await FindPlotAsync(work, gardenerId, cancellationToken);
        var state = await EnsureGardenAsync(work, gardenerId, now, cancellationToken);
        if (state.NextDayAt is null)
        {
            await SaveSoilAsync(work, gardenerId, [.. Enumerable.Repeat(Soil.Start(hour), plot.Places.Count)], null, NextDay(home.Hexagon, hour), cancellationToken);
            return;
        }

        var (previous, next) = (state.DayStartedAt, state.NextDayAt.Value);
        var seedlings = new Seedlings(state.Seed, _world.GardenRules.Seedlings with { NewestThatComeUp = _world.GardenRules.Seedlings.NewestThatComeUp * plot.Beds });
        for (var hasRoom = false; next <= hour; hasRoom = true)
        {
            // When a plant is gone or a seed comes up, all that came before is saved, and then the garden is read again.
            (previous, next, var changes) = await TurnDaysAsync(work, gardenerId, plot, garden, seedlings, home.Hexagon, previous, next, hour, now, hasRoom, cancellationToken);
            foreach (var change in changes)
            {
                await change();
            }
        }
    }

    // Begins one day after another, and stops before the first on which something in the garden changes. Returns where it stopped, and what
    // there is to do before that day can begin.
    private async Task<(DateTimeOffset? Previous, DateTimeOffset Next, List<Func<Task>> Changes)> TurnDaysAsync(
        Work work, long gardenerId, Plot plot, Dictionary<GardenPlace, Guid> garden, Seedlings seedlings, Hexagon home, DateTimeOffset? previous, DateTimeOffset next,
        DateTimeOffset hour, DateTimeOffset now, bool hasRoom, CancellationToken cancellationToken)
    {
        var plants = new StoredPlant?[plot.Places.Count];
        for (var index = 0; index < plants.Length; index++)
        {
            plants[index] = garden.TryGetValue(plot.Places[index], out var id) ? await LockAsync(work, id, cancellationToken) : null;
        }

        var soil = await ReadSoilAsync(work, gardenerId, cancellationToken);
        var outdoors = await LoadSoilWeatherAsync(work, home, [.. soil.Select(place => place.MoistureAt)], hour, cancellationToken);
        var lives = new List<LivedDays>();
        foreach (var plant in plants.OfType<StoredPlant>())
        {
            var from = await ReadyToLiveAsync(work, plant, cancellationToken);
            plant.Surroundings = await LoadSurroundingsAsync(work, plant, from.AsOf, from.IsAlive && hour > from.AsOf ? hour : from.AsOf, cancellationToken);
            lives.Add(new LivedDays(plant, from));
        }

        var bySpot = plants.Select(plant => lives.Find(life => life.Plant == plant)).ToArray();
        var ground = await ReadGroundAsync(work, gardenerId, plot, cancellationToken);
        var changes = new List<Func<Task>>();
        for (; next <= hour; previous = next, next = NextDay(home, next), hasRoom = false)
        {
            foreach (var life in lives)
            {
                life.LiveTo(next);
            }

            if (!hasRoom)
            {
                soil = await RotSeedsAsync(work, seedlings, ground, soil, next, cancellationToken);
                changes = FindChanges(work, gardenerId, plot, garden, seedlings, ground, soil, bySpot, next, outdoors, cancellationToken);
                if (changes.Count > 0)
                {
                    break;
                }
            }

            // Each bed is a garden's eight places. Only seeds and insects know of the others.
            var beds = soil.Chunk(SoilDays.Places).Zip(bySpot.Chunk(SoilDays.Places)).ToList();
            soil = [];
            foreach (var (earth, lived) in beds)
            {
                var (settled, days) = Soil.Turn(
                    earth, [.. lived.Select(life => life is null ? null : new SoilPlant(life.Plant.Life, life.Now, life.Plant.Surroundings.Garden.LastDay, life.Plant.PlantId))], previous, next, outdoors);
                soil.AddRange(settled);
                foreach (var (index, day) in days.Index())
                {
                    if (day is not null)
                    {
                        lived[index]!.Begin(day, NextDay(home, next));
                    }
                }
            }
        }

        await SaveSoilAsync(work, gardenerId, soil, previous, next, cancellationToken);
        DateTimeOffset? until = changes.Count > 0 ? next : null;
        foreach (var life in lives.Where(life => life.WasAlive))
        {
            life.LiveTo(until ?? hour);
            await SaveDaysAsync(work, life.Plant.PlantId, life.Begun, cancellationToken);
            await SaveCheckpointAsync(work, life.Plant, await TellAsync(work, life.Plant, life.From, life.Lived, now, cancellationToken, until), cancellationToken);
        }

        return (previous, next, changes);
    }

    // A plant that stands outdoors no longer, or is about to: its place goes on as it left it.
    private async Task LeavePlaceAsync(Work work, StoredPlant stored, PlantCheckpoint plant, CancellationToken cancellationToken)
    {
        var index = OutdoorPlaces.IndexOf(stored.Place!.Value);
        var soil = await ReadSoilAsync(work, stored.GardenerId, cancellationToken);
        if (index < 0 || soil.Count == 0)
        {
            return;
        }

        await using var select = work.Command("SELECT day_started_at FROM dbo.garden WHERE gardener_id = @gardener_id;");
        select.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = stored.GardenerId;
        var day = await select.ExecuteScalarAsync(cancellationToken) as DateTimeOffset?;
        await SaveSoilAsync(
            work, stored.GardenerId, Soil.Leave(soil, index, new SoilPlant(stored.Life, plant, stored.Surroundings.Garden.LastDay), day), cancellationToken);
    }

    // A garden that moves to another hexagon takes its soil along. Until this hour it had the weather of the old one.
    // Places where something stands go by that.
    private async Task MoveSoilAsync(
        Work work, long gardenerId, Dictionary<GardenPlace, Guid> garden, Hexagon from, Hexagon to, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var hour = StepGrid.AtOrBefore(now);
        var soil = await ReadSoilAsync(work, gardenerId, cancellationToken);
        var outdoors = await LoadSoilWeatherAsync(work, from, [.. soil.Select(place => place.MoistureAt)], hour, cancellationToken);
        var state = await EnsureGardenAsync(work, gardenerId, now, cancellationToken);
        await SaveSoilAsync(work, gardenerId, [.. soil.Select((place, index) => garden.ContainsKey(OutdoorPlaces[index]) ? place : Soil.DryOut(place, hour, outdoors))], state.DayStartedAt, NextDay(to, hour), cancellationToken);
    }

    private SoilDays Soil => field ??= new SoilDays(_world.GardenRules.Soil, _world.CurrentRules.Needs);

    private static List<GardenPlace> OutdoorPlaces { get; } = [.. GardenPlace.All.Where(place => place.Spot == Spot.Outdoors)];

    /// <summary>The first midnight by the sun after an hour.</summary>
    internal static DateTimeOffset NextDay(Hexagon place, DateTimeOffset hour)
    {
        var today = DateOf(hour);
        do
        {
            hour += StepGrid.Step;
        }
        while (DateOf(hour) == today);
        return hour;

        DateOnly DateOf(DateTimeOffset time) => OutdoorEnvironment.DateAt(place, time);
    }

    // Weather that the soil had is settled like weather that a plant had.
    private async Task<OutdoorEnvironment> LoadSoilWeatherAsync(
        Work work, Hexagon place, IEnumerable<DateTimeOffset> froms, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var from = froms.Min();
        var knownFrom = from - TimeSpan.FromDays(1); // whether leaves rotted depends on the noon before
        var (outdoors, _) = await Surroundings.ReadZoneAsync(work, _world, place.Code, knownFrom, cancellationToken);
        return await Surroundings.KeepWeatherAsync(work, place.Code, outdoors, from, to, cancellationToken)
            ? outdoors
            : (await Surroundings.ReadZoneAsync(work, _world, place.Code, knownFrom, cancellationToken)).Item1;
    }

    private static async Task<List<SoilPlace>> ReadSoilAsync(Work work, long gardenerId, CancellationToken cancellationToken)
    {
        await using var select = work.Command("""
            SELECT moisture, moisture_at, food, leaves, drying_share, seeds_come_up FROM dbo.garden_soil WHERE gardener_id = @gardener_id ORDER BY place_code;
            """);
        select.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        var soil = new List<SoilPlace>();
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            soil.Add(new SoilPlace(
                (double)reader.GetDecimal(0), reader.GetDateTimeOffset(1), (double)reader.GetDecimal(2), (double)reader.GetDecimal(3), (double)reader.GetDecimal(4),
                reader.GetBoolean(5)));
        }

        return soil;
    }

    private async Task SaveSoilAsync(
        Work work, long gardenerId, IReadOnlyList<SoilPlace> soil, DateTimeOffset? dayStartedAt, DateTimeOffset nextDayAt, CancellationToken cancellationToken)
    {
        await using (var update = work.Command("UPDATE dbo.garden SET day_started_at = @day_started_at, next_day_at = @next_day_at WHERE gardener_id = @gardener_id;"))
        {
            update.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
            Work.AddTime(update, "@day_started_at", dayStartedAt);
            Work.AddTime(update, "@next_day_at", nextDayAt);
            await update.ExecuteNonQueryAsync(cancellationToken);
        }

        await SaveSoilAsync(work, gardenerId, soil, cancellationToken);
    }

    private async Task SaveSoilAsync(Work work, long gardenerId, IReadOnlyList<SoilPlace> soil, CancellationToken cancellationToken)
    {
        var places = (await FindPlotAsync(work, gardenerId, cancellationToken)).Places;
        await using var save = work.Command("""
            DECLARE @new TABLE (place varchar(32), m decimal(9,6), at datetimeoffset(3), f decimal(9,6), l decimal(9,6), d decimal(7,6));
            INSERT @new SELECT place, m, at, f, l, d
            FROM OPENJSON(@soil) WITH (place varchar(32), m decimal(9,6), at datetimeoffset(3), f decimal(9,6), l decimal(9,6), d decimal(7,6));

            UPDATE s SET moisture = n.m, moisture_at = n.at, food = n.f, leaves = n.l, drying_share = n.d
            FROM dbo.garden_soil AS s JOIN @new AS n ON n.place = s.place_code WHERE s.gardener_id = @gardener_id;
            IF @@ROWCOUNT = 0
                INSERT dbo.garden_soil (gardener_id, place_code, moisture, moisture_at, food, leaves, drying_share) SELECT @gardener_id, place, m, at, f, l, d FROM @new OPTION (LOOP JOIN);
            """);
        save.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        save.Parameters.Add("@soil", SqlDbType.NVarChar, -1).Value = JsonSerializer.Serialize(soil.Select((place, index) => new
        {
            place = places[index].Code,
            m = (decimal)place.Moisture,
            at = place.MoistureAt,
            f = (decimal)place.Food,
            l = (decimal)place.Leaves,
            d = (decimal)place.DryingShare,
        }));
        await save.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task SaveDaysAsync(Work work, long plantId, IReadOnlyCollection<PlantDay> days, CancellationToken cancellationToken)
    {
        if (days.Count == 0)
        {
            return;
        }

        // With several rows at once the server may check that there is such a plant by reading them all, and wait for other gardeners' plants.
        await using var insert = work.Command("""
            INSERT dbo.plant_day (plant_id, since, drying_share, food, water, biological_age_s, food_kept, garden_rules_version, stressed_neighbour_id)
            SELECT @plant_id, at, d, f, w, a, k, @version, n
            FROM OPENJSON(@days) WITH (at datetimeoffset(3), d decimal(7,6), f decimal(9,6), w decimal(9,6), a bigint, k decimal(9,6), n bigint)
            OPTION (LOOP JOIN);
            """);
        insert.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
        insert.Parameters.Add("@version", SqlDbType.SmallInt).Value = (short)_world.GardenRules.Version;
        insert.Parameters.Add("@days", SqlDbType.NVarChar, -1).Value = JsonSerializer.Serialize(days.Select(day => new
        {
            at = day.Since,
            d = (decimal)day.DryingShare,
            f = (decimal)day.Food,
            w = (decimal)day.Water,
            a = day.BiologicalAgeSeconds,
            k = (decimal)day.FoodKept,
            n = day.StressedNeighbour,
        }));
        await insert.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>One plant while the garden's days go by. Nothing of it is saved until they are all over.</summary>
    private sealed class LivedDays(StoredPlant plant, PlantCheckpoint from)
    {
        private readonly List<PlantEvent> _events = [];
        private SportBranch? _sport;

        public StoredPlant Plant => plant;

        public PlantCheckpoint From { get; } = from;

        public PlantCheckpoint Now { get; private set; } = from;

        public bool WasAlive => From.IsAlive;

        public List<PlantDay> Begun { get; } = [];

        public PlantAdvance Lived => new(Now, _events, _sport);

        public void LiveTo(DateTimeOffset to)
        {
            if (!Now.IsAlive || to <= Now.AsOf)
            {
                return;
            }

            // A plant at its start also has the care of the hour before.
            var care = ReferenceEquals(Now, From) ? plant.Care : [.. plant.Care.SkipWhile(item => item.OccurredAt < Now.AsOf)];
            var advance = plant.Life.Advance(Now, to, care, plant.Surroundings.Environment);
            Now = advance.Checkpoint;
            _events.AddRange(advance.Events);
            _sport ??= advance.NewSport;
        }

        public void Begin(PlantDay day, DateTimeOffset next)
        {
            plant.Surroundings.Garden.Add(day, next);
            Begun.Add(day);
        }
    }
}

/// <summary>The soil of a place outdoors, as the page shows it. All are shares from 0 to 1.</summary>
/// <param name="Place">Which place.</param>
/// <param name="Moisture">How moist it is. Where a living plant stands, its own water meter tells it instead.</param>
/// <param name="Food">How full of food it is.</param>
/// <param name="Cover">How much of it fallen leaves cover.</param>
/// <param name="SlowerDrying">By how much shade, leaves and roots slow its drying today.</param>
/// <param name="SeedsComeUp">Whether seeds on the ground may come up there.</param>
public sealed record PlaceSoil(GardenPlace Place, double Moisture, double Food, double Cover, double SlowerDrying, bool SeedsComeUp);
