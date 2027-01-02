using System.Collections.Concurrent;
using System.Data;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

// A region's living park (ADR 0050): a garden outdoors of four beds that nobody owns. It grows by the same rules as any other, and what is different
// is here: how it begins, what blows in, the stream, and that everybody in the region may water it.
public sealed partial class PlantStore
{
    // Where in a bed things are sown at first. The last place stays free, and the tree's too in the other beds.
    private const int FirstShrub = 2;
    private const int FirstTree = 7;
    private static readonly int[] FirstAnnuals = [1, 3, 4, 5, 6];

    // Finds of a park have the numbers of the week's wild plants. Those that it was sown with come from no such plant.
    private const int FirstSownNumber = 1001;

    /// <summary>How much of a park's life is worked out in one transaction.</summary>
    private static readonly TimeSpan MostAtOnce = TimeSpan.FromDays(14);

    private readonly ConcurrentDictionary<long, Plot> _plots = new();

    /// <summary>Every park that has begun, by the name of its region.</summary>
    public async Task<IReadOnlyList<LivingPark>> ListParksAsync(CancellationToken cancellationToken = default) => await Work.ReadAsync(
        _connectionString,
        "SELECT region_code, region_name, gardener_id, begun_at FROM dbo.park ORDER BY region_name, region_code;",
        reader => new LivingPark(
            Region.TryParse(reader.GetString(0), out var region) ? region : throw new InvalidOperationException("A park's region isn't one."),
            reader.GetString(1), reader.GetInt64(2), reader.GetDateTimeOffset(3)),
        cancellationToken);

    /// <summary>
    /// Begins a region's park, if there is none yet (3B): in each bed five annuals of its zone and a Winterwake, and one Goldenbough in the first (R3).
    /// The climate of the hexagon in the middle of the region must be there already.
    /// </summary>
    public Task BeginParkAsync(RegionParks region, CancellationToken cancellationToken = default) => BeginParkAsync(region, hiddenNumber: null, cancellationToken);

    // A park with the same hidden number comes out the same, which the tests need.
    internal async Task BeginParkAsync(RegionParks region, long? hiddenNumber, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(region);
        var wild = _world.Wild ?? throw new InvalidOperationException("Nothing is known of the wild, so no park can be sown.");
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        var (now, zone) = (Now(), MiddleOf(region.Region).Code);
        long park;
        await using (var insert = work.Command("""
            IF EXISTS (SELECT 1 FROM dbo.park WITH (UPDLOCK, HOLDLOCK) WHERE region_code = @region)
                RETURN;
            INSERT dbo.gardener (display_name, zone_code) VALUES (@display_name, @zone);
            DECLARE @id bigint = SCOPE_IDENTITY();
            INSERT dbo.park (region_code, region_name, gardener_id, begun_at, children_from) VALUES (@region, @name, @id, @now, @children_from);
            INSERT dbo.garden (gardener_id, random_seed, insects_until, wild_from, park_from) VALUES (@id, @hidden_number, @hour, @hour, @hour);
            SELECT @id;
            """))
        {
            insert.Parameters.Add("@region", SqlDbType.Char, 15).Value = region.Region.Code;
            insert.Parameters.Add("@name", SqlDbType.NVarChar, 100).Value = region.Name;
            insert.Parameters.Add("@display_name", SqlDbType.NVarChar, 100).Value = $"{region.Name}'s living park";
            insert.Parameters.Add("@hidden_number", SqlDbType.BigInt).Value = hiddenNumber ?? NewPodSeed();
            PlaceStore.AddZone(insert, zone);
            insert.Parameters.Add("@children_from", SqlDbType.Date).Value = region.WeekAt(now).AddDays(7);
            Work.AddTime(insert, "@now", now);
            Work.AddTime(insert, "@hour", StepGrid.AtOrBefore(now));
            if (await insert.ExecuteScalarAsync(cancellationToken) is not long id)
            {
                return;
            }

            park = id;
        }

        var garden = await LockPlacesAsync(work, park, cancellationToken); // nobody else knows of it yet
        await TurnDaysAsync(work, park, garden, now, cancellationToken);
        var random = new RandomSource((await EnsureGardenAsync(work, park, now, cancellationToken)).Seed);

        // The newest version, even in the days before it counts, so that no park begins without its zone.
        var population = wild.Populations.MaxBy(version => version.CountsFrom)!;
        var flora = population.FindZone(region.Region.Zone, Region.ZonesAround);
        var founders = _wildFounders ??= await ReadFoundersAsync(work, cancellationToken);
        var woody = population.Kinds.Select(kind => kind.Founder)
            .Where(founder => IsWoody(_world.CreateLife(founders[founder], 0, DateTimeOffset.UnixEpoch, _world.CurrentRules.Version))).ToList();
        var homes = flora?.Homes ?? [.. population.Kinds.Select(kind => kind.Founder).Except(woody)];
        var (week, plantedAt, number) = (region.WeekAt(now), StepGrid.AtOrAfter(now), FirstSownNumber);
        for (var bed = 1; bed <= GardenPlace.ParkBeds; bed++)
        {
            // Each of the zone's annuals once, in an order of its own, and one of them twice.
            var order = homes.OrderBy(founder => random.NextUnit(bed, $"park.order.{founder}")).ToList();
            foreach (var (index, place) in FirstAnnuals.Index())
            {
                await SowAsync(new GardenPlace(Spot.Outdoors, place, bed), order[index % order.Count], PlantStart.Seed);
            }

            // As saplings, so that something stands there from the first day, in winter too.
            await SowAsync(new GardenPlace(Spot.Outdoors, FirstShrub, bed), woody[0], PlantStart.Sapling);
            if (bed == 1)
            {
                await SowAsync(new GardenPlace(Spot.Outdoors, FirstTree, bed), woody[1], PlantStart.Sapling);
            }
        }

        await CommitAsync(work, cancellationToken);

        async Task SowAsync(GardenPlace place, string founder, PlantStart start)
        {
            var seed = NextLong(random, number, "park.sown");
            var isUncommon = random.NextUnit(number, "park.is_uncommon") < population.Uncommon.Parks;
            var genome = population.Draw(
                population.Kinds.Single(kind => kind.Founder == founder), founders[founder], _world.NewestCatalogue, region.Region.Seed, seed, isUncommon, flora);
            var (find, genomeId) = await AddFindAsync(work, park, region, week, number, (founder, null), genome, now, cancellationToken);
            var (publicId, plantId) = await InsertPlantAsync(
                work,
                new NewPlant(park, place, genomeId, genome, Name: null, seed, plantedAt, start, PollinationId: null, VarietyId: null, WildFindId: find),
                cancellationToken);
            await PutAsync(work, plantId, plantedAt, zone, now, cancellationToken);
            var stored = (await LockAsync(work, publicId, cancellationToken))!;
            await SaveCheckpointAsync(work, stored, await LiveAsync(work, stored, now, cancellationToken), cancellationToken);
            number++;
        }
    }

    /// <summary>The hexagon whose weather and seasons a region's park has (R2). It is nobody's.</summary>
    public static Hexagon MiddleOf(Region region)
    {
        ArgumentNullException.ThrowIfNull(region);
        var (latitude, longitude) = region.Middle;
        return Region.HexagonAt(latitude, longitude);
    }

    /// <summary>Works a park out up to now, its pods too. What is done already isn't done again.</summary>
    public async Task TendParkAsync(LivingPark park, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(park);
        await TurnDaysAsync(park.GardenerId, cancellationToken);
        await SettleGardenAsync(park.GardenerId, cancellationToken);
        if (_world.Wild?.Regions.Find(park.Region) is { } region)
        {
            await ReadyParkAsync(region, cancellationToken);
        }

        await new ZoneCrosses(_connectionString, _clock).EnterAsync(park, cancellationToken);
    }

    /// <summary>How long before a week its wild children are settled. Until then everything that they depend on is done.</summary>
    private static readonly TimeSpan SettledAhead = TimeSpan.FromHours(12);

    /// <summary>How long before that a pod can have become ripe (ADR 0051, J3).</summary>
    private static readonly TimeSpan RipeWithin = TimeSpan.FromDays(28);

    /// <summary>
    /// Brings a region's living park so far up to date that the gardens and the wild of its region can go on: every day so far has begun there, and the
    /// children of this week and of one that begins soon are settled. Mostly that is so, and then nothing is locked. Nothing happens without a park.
    /// </summary>
    internal async Task ReadyParkAsync(RegionParks region, CancellationToken cancellationToken)
    {
        var week = region.WeekAt(Now() + SettledAhead);
        var parks = await Work.ReadAsync(
            _connectionString,
            $"""
            SELECT k.gardener_id, IIF(k.children_from > DATEADD(DAY, @week, CAST('00010101' AS date)) OR (k.children_from IS NOT NULL
                       AND EXISTS (SELECT 1 FROM dbo.park_week AS w WHERE w.region_code = k.region_code AND w.week_start = DATEADD(DAY, @week, CAST('00010101' AS date)))), 1, 0)
            FROM dbo.park AS k WHERE k.region_code = '{region.Region.Code}';
            """,
            reader => (Id: reader.GetInt64(0), IsSettled: reader.GetInt32(1) == 1), cancellationToken, ("@week", (long)week.DayNumber));
        foreach (var (park, isSettled) in parks)
        {
            await TurnDaysAsync(park, cancellationToken);
            if (!isSettled)
            {
                await using var work = await Work.StartAsync(_connectionString, cancellationToken);
                var garden = await LockPlacesAsync(work, park, cancellationToken);
                await SettleGardenAsync(work, park, garden, Now(), cancellationToken);
                await SettleWeekAsync(work, park, region, week, cancellationToken);
                await CommitAsync(work, cancellationToken);
            }
        }
    }

    // The parks of the regions where a garden's plants have stood: mostly one. A park itself depends on nothing.
    private async Task ReadyParksOfAsync(long gardenerId, CancellationToken cancellationToken)
    {
        if (_world.Wild is not { } wild)
        {
            return;
        }

        var zones = await Work.ReadAsync(
            _connectionString,
            $"""
            SELECT s.zone_code FROM dbo.plant AS p {OfGardener}
            JOIN dbo.plant_spot AS s WITH (FORCESEEK) ON s.plant_id = p.plant_id
            WHERE p.gardener_id = @gardener_id AND p.place_code IS NOT NULL AND s.zone_code IS NOT NULL
                AND NOT EXISTS (SELECT 1 FROM dbo.park AS k WHERE k.gardener_id = @gardener_id)
            GROUP BY s.zone_code;
            """,
            reader => reader.GetString(0), cancellationToken, ("@gardener_id", gardenerId));
        foreach (var region in zones.Select(zone => wild.Regions.Find(Region.Of(Hexagon.Parse(zone)))).OfType<RegionParks>().DistinctBy(region => region.Region))
        {
            await ReadyParkAsync(region, cancellationToken);
        }
    }

    // Draws a week's children once (J1 to J4). Only what was ripe half a day before the week decides, so it comes out the same whenever it is done. The park
    // is locked and its pods are made at least until then.
    private async Task SettleWeekAsync(Work work, long parkId, RegionParks region, DateOnly week, CancellationToken cancellationToken)
    {
        var now = Now();
        await using (var begin = work.Command("""
            UPDATE dbo.park SET children_from = @next WHERE gardener_id = @park AND children_from IS NULL;
            SELECT IIF(k.children_from > @week OR EXISTS (SELECT 1 FROM dbo.park_week AS w WHERE w.region_code = k.region_code AND w.week_start = @week), 1, 0)
            FROM dbo.park AS k WHERE k.gardener_id = @park;
            """))
        {
            // No week that somebody may have seen gets any.
            begin.Parameters.Add("@park", SqlDbType.BigInt).Value = parkId;
            begin.Parameters.Add("@week", SqlDbType.Date).Value = week;
            begin.Parameters.Add("@next", SqlDbType.Date).Value = region.WeekAt(now).AddDays(7);
            if ((int)(await begin.ExecuteScalarAsync(cancellationToken))! == 1)
            {
                return;
            }
        }

        var rules = _world.GardenRules.Park;
        var random = new RandomSource((await EnsureGardenAsync(work, parkId, now, cancellationToken)).Seed);
        var (until, children, crosses) = (region.StartOf(week) - SettledAhead, new List<WildChild>(), 0);
        foreach (var (plant, _) in (await ReadBearersAsync(until)).OrderBy(plant => random.NextUnit(week.DayNumber, $"park.bearer.{plant.Number}")))
        {
            if (children.Count == rules.ChildrenPerWeek)
            {
                break;
            }

            var ripe = (await ReadFloweringsAsync(work, plant, cancellationToken)).Index()
                .Where(each => each.Item is { IsOver: true, ClosedAt: { } at } && at <= until && at > until - RipeWithin).Select(each => each.Index + 1).ToList();
            var pods = (await ReadPodKindsAsync(plant)).Where(pod => ripe.Contains(pod.Flowering) && (pod.Cross is null || crosses < rules.CrossesAmongThem)).ToList();
            if (pods.Count == 0)
            {
                continue;
            }

            var slot = (week.DayNumber * 10L) + children.Count;
            var pod = pods[random.NextIndex(slot, "park.child_pod", pods.Count)];
            var (seed, pollen, _) = await Pods.ReadParentsAsync(work, pod.Id, _world, cancellationToken);
            var genome = Inheritance.Cross(seed, pollen, _world.NewestCatalogue, NextLong(random, slot, "park.child"));
            var (line, _) = await Crosses.TraceAsync(work, await Crosses.OfPlantAsync(work, plant, cancellationToken), cancellationToken);
            var kinds = pod.Cross is null ? [] : (await Crosses.TraceAsync(work, (null, pod.Cross), cancellationToken)).Kinds;
            children.Add(new WildChild(pod.Kind, pod.Cross, CrossName: null, kinds, line, genome));
            crosses += pod.Cross is null ? 0 : 1;
        }

        await WildChildren.SettleAsync(work, region.Region.Code, week, children, now, cancellationToken);

        // Everything that may have borne a pod that was ripe in time, those that rotted away since too, with its number in the park.
        async Task<List<(long Plant, int Number)>> ReadBearersAsync(DateTimeOffset until)
        {
            await using var select = work.Command($"""
                SELECT p.plant_id, p.number FROM ({NumberedPlants}) AS p
                WHERE (p.cleared_at IS NULL OR p.cleared_at > @since)
                    AND EXISTS (SELECT 1 FROM dbo.pollination AS o WITH (FORCESEEK) WHERE o.plant_id = p.plant_id AND o.pod_number IS NOT NULL);
                """);
            select.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = parkId;
            Work.AddTime(select, "@since", until - RipeWithin);
            var plants = new List<(long, int)>();
            await using var reader = await select.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                plants.Add((reader.GetInt64(0), (int)reader.GetInt64(1)));
            }

            return plants;
        }

        async Task<List<(long Id, int Flowering, string? Kind, long? Cross)>> ReadPodKindsAsync(long plant)
        {
            await using var select = work.Command("""
                SELECT pollination_id, flowering, kind_code, bred_cross_id FROM dbo.pollination WITH (FORCESEEK)
                WHERE plant_id = @plant AND pod_number IS NOT NULL ORDER BY flowering, pod_number;
                """);
            select.Parameters.Add("@plant", SqlDbType.BigInt).Value = plant;
            var pods = new List<(long, int, string?, long?)>();
            await using var reader = await select.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                pods.Add((reader.GetInt64(0), reader.GetInt16(1), Work.TextOrNull(reader, 2), reader.IsDBNull(3) ? null : reader.GetInt64(3)));
            }

            return pods;
        }
    }

    /// <summary>The park as everybody sees it, by their own time of day (R6).</summary>
    /// <param name="park">Which.</param>
    /// <param name="isDaylight">Whether it is day for whoever looks.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<SeenPark> LookAtParkAsync(LivingPark park, bool isDaylight, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(park);
        VisitedGarden? garden;
        do
        {
            await TendParkAsync(park, cancellationToken);
        }
        while ((garden = await VisitAsync(park.GardenerId, isDaylight, cancellationToken)) is null);

        return new SeenPark(park, garden, [.. Enumerable.Range(1, GardenPlace.ParkBeds).Select(bed => new ParkBed(bed, HasStream(bed), StateOf(MoistureOf(garden, bed))))]);
    }

    /// <summary>Waters one bed: its dry plants and its empty places (4B).</summary>
    /// <param name="park">Which park. That the gardener lives in its region, or is there, is for the caller to know.</param>
    /// <param name="bed">Which bed, from 1.</param>
    /// <param name="gardenerId">Who waters.</param>
    /// <param name="requestId">Made up for each try, so that sending it again doesn't count twice.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>False if the bed is still moist, so that there was nothing to do.</returns>
    public async Task<bool> WaterBedAsync(LivingPark park, int bed, long gardenerId, Guid requestId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(park);
        ArgumentOutOfRangeException.ThrowIfLessThan(bed, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(bed, GardenPlace.ParkBeds);
        await TurnDaysAsync(park.GardenerId, cancellationToken);
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        var garden = await LockGardenAsync(work, park.GardenerId, cancellationToken);
        await using (var find = work.Command("SELECT 1 FROM dbo.park_watering WHERE region_code = @region AND client_request_id = @request;"))
        {
            find.Parameters.Add("@region", SqlDbType.Char, 15).Value = park.Region.Code;
            find.Parameters.Add("@request", SqlDbType.UniqueIdentifier).Value = requestId;
            if (await find.ExecuteScalarAsync(cancellationToken) is not null)
            {
                return true;
            }
        }

        // Read once the garden is locked, so that it is no earlier than what somebody else has just done.
        var now = Now();
        await TurnDaysAsync(work, park.GardenerId, garden, now, cancellationToken);
        var soil = await ReadSoilNowAsync(work, park.GardenerId, now, cancellationToken);
        var (plants, empty) = (new List<(StoredPlant Stored, PlantVisit Visit)>(), new List<PlaceSoil>());
        foreach (var place in soil.Where(place => place.Place.Bed == bed))
        {
            if (!garden.TryGetValue(place.Place, out var id))
            {
                empty.Add(place);
                continue;
            }

            var stored = (await LockAsync(work, id, cancellationToken))!;
            var visit = await LiveAsync(work, stored, NoEarlierThanSaved(now, stored), cancellationToken);
            if (CanDrink(visit.Seen, visit.Spot.IsResting))
            {
                plants.Add((stored, visit));
            }
        }

        if (StateOf([.. plants.Select(plant => plant.Visit.Seen.State.Needs.Hydration), .. empty.Select(place => place.Moisture)]) == BedState.Moist)
        {
            return false;
        }

        var limit = _world.GardenRules.Park.WaterBelow;
        foreach (var (stored, visit) in plants.Where(plant => plant.Visit.Seen.State.Needs.Hydration < limit))
        {
            var at = NoEarlierThanSaved(now, stored);
            await InsertCareAsync(work, stored, CareAction.Water, at, requestId, cancellationToken);
            await SaveCheckpointAsync(
                work, stored, Look(stored, visit.Plant, [.. visit.PendingCare, new CareEvent(at, CareAction.Water)], visit.NewEvents, at), cancellationToken);
        }

        await FillAsync(work, park.GardenerId, empty.Where(place => place.Moisture < limit).Select(place => place.Place), StepGrid.AtOrBefore(now), cancellationToken);
        await using (var insert = work.Command(
            "INSERT dbo.park_watering (region_code, bed_number, watered_at, client_request_id) VALUES (@region, @bed, @now, @request);"))
        {
            insert.Parameters.Add("@region", SqlDbType.Char, 15).Value = park.Region.Code;
            insert.Parameters.Add("@bed", SqlDbType.TinyInt).Value = (byte)bed;
            insert.Parameters.Add("@request", SqlDbType.UniqueIdentifier).Value = requestId;
            Work.AddTime(insert, "@now", now);
            await insert.ExecuteNonQueryAsync(cancellationToken);
        }

        // Who it was isn't kept with the park, only that they cared for the zone this week (ADR 0051, Decision 3).
        if (_world.Wild?.Regions.Find(park.Region) is { } region)
        {
            await ParkLife.AddCareAsync(work, region, gardenerId, now, cancellationToken);
        }

        await CommitAsync(work, cancellationToken);
        return true;
    }

    /// <summary>
    /// Notes for the journal when a bed without the stream is dry, and tells the region's gardeners, in the list only and then not again for two weeks (R9).
    /// </summary>
    /// <param name="park">Which park.</param>
    /// <param name="gardeners">Who lives in its region.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task TellDryParkAsync(LivingPark park, IReadOnlyCollection<long> gardeners, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(park);
        ArgumentNullException.ThrowIfNull(gardeners);
        var isDry = (await LookAtParkAsync(park, isDaylight: true, cancellationToken)).Beds.Any(bed => !bed.HasStream && bed.State == BedState.Dry);
        var now = Now();
        await NoteDrySpellAsync(park, isDry, now, cancellationToken);
        if (!isDry || gardeners.Count == 0)
        {
            return;
        }

        var wasTold = await Work.ReadAsync(
            _connectionString, "SELECT 1 FROM dbo.park WHERE gardener_id = @id AND dry_told_at > @since;", reader => reader.GetInt32(0), cancellationToken,
            ("@id", park.GardenerId), ("@since", now.AddDays(-_world.GardenRules.Park.DaysBetweenNotices)));
        if (wasTold.Count > 0)
        {
            return;
        }

        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using (var update = work.Command("UPDATE dbo.park SET dry_told_at = @now WHERE region_code = @region;"))
        {
            update.Parameters.Add("@region", SqlDbType.Char, 15).Value = park.Region.Code;
            Work.AddTime(update, "@now", now);
            await update.ExecuteNonQueryAsync(cancellationToken);
        }

        foreach (var gardener in gardeners.Order())
        {
            await NoticeWriter.WriteAsync(work, gardener, source: null, now, NoticeText.DryPark(park.RegionName), canPush: false, now, cancellationToken);
        }

        await CommitAsync(work, cancellationToken);
    }

    // One that ended less than three days ago goes on, so that a drop of rain doesn't make two of it.
    private async Task NoteDrySpellAsync(LivingPark park, bool isDry, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var note = work.Command("""
            IF @is_dry = 0
                UPDATE dbo.park_dry_spell SET ended_at = @now WHERE region_code = @region AND ended_at IS NULL;
            ELSE IF EXISTS (SELECT 1 FROM dbo.park_dry_spell WITH (UPDLOCK, HOLDLOCK) WHERE region_code = @region AND (ended_at IS NULL OR ended_at > DATEADD(DAY, -3, @now)))
                UPDATE dbo.park_dry_spell SET ended_at = NULL WHERE region_code = @region AND ended_at > DATEADD(DAY, -3, @now);
            ELSE
                INSERT dbo.park_dry_spell (region_code, began_at) VALUES (@region, @now);
            """);
        note.Parameters.Add("@region", SqlDbType.Char, 15).Value = park.Region.Code;
        note.Parameters.Add("@is_dry", SqlDbType.Bit).Value = isDry;
        Work.AddTime(note, "@now", now);
        await note.ExecuteNonQueryAsync(cancellationToken);
        await work.CommitAsync(cancellationToken);
    }

    // What the outdoors of a garden is made of. It never changes, so it is read once.
    private async Task<Plot> FindPlotAsync(Work work, long gardenerId, CancellationToken cancellationToken)
    {
        if (_plots.TryGetValue(gardenerId, out var known))
        {
            return known;
        }

        await using var select = work.Command("SELECT region_code FROM dbo.park WHERE gardener_id = @gardener_id;");
        select.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        var code = await select.ExecuteScalarAsync(cancellationToken) as string;
        return !Region.TryParse(code, out var region) ? _plots.GetOrAdd(gardenerId, new Plot(OutdoorPlaces))
            : _plots.GetOrAdd(gardenerId, new Plot(GardenPlace.InPark, MiddleOf(region), _world.Wild?.Regions.Find(region)));
    }

    // Seeds of some of the region's wild plants, other ones each week (R4).
    private async Task BlowInAsync(Work work, long parkId, RegionParks region, DateOnly week, Seedlings seedlings, DateTimeOffset day, CancellationToken cancellationToken)
    {
        _wildFounders ??= await ReadFoundersAsync(work, cancellationToken);
        var flora = new WildFlora(_world, _world.Wild!, _wildFounders);

        // The park's own children are among them, so they have to be known first.
        await MakePodsUntilAsync(work, parkId, day, cancellationToken);
        await SettleWeekAsync(work, parkId, region, week, cancellationToken);
        var children = await WildChildren.ReadAsync(work, _world, region.Region.Code, week, cancellationToken);
        foreach (var plant in flora.List(region, week, children).OrderBy(plant => seedlings.OrderOf(day, plant.Number)).Take(_world.GardenRules.Park.WildSeedsPerWeek))
        {
            await AddFindAsync(work, parkId, region, week, plant.Number, (plant.Founder, plant.Child?.Cross), flora.SeedFor(plant, region.Region.Seed), day, cancellationToken,
                plant.BroughtFrom?.Name);
        }
    }

    // Once a week, and only where it is dry (2C).
    private async Task LetStreamFlowAsync(
        Work work, long parkId, Plot plot, IReadOnlyList<SoilPlace> soil, LivedDays?[] plants, DateTimeOffset day, OutdoorEnvironment outdoors,
        CancellationToken cancellationToken)
    {
        var (limit, empty) = (_world.GardenRules.Park.WaterBelow, new List<GardenPlace>());
        foreach (var (index, place) in plot.Places.Index().Where(place => HasStream(place.Item.Bed)))
        {
            if (plants[index] is not { } plant)
            {
                empty.AddRange(Soil.DryOut(soil[index], day, outdoors).Moisture < limit ? [place] : []);
            }
            else if (plant.Now.State.Needs.Hydration < limit && CanDrink(plant.Now, IsResting(plant.Now, outdoors, day)))
            {
                await InsertCareAsync(work, plant.Plant, CareAction.Water, day, Guid.NewGuid(), cancellationToken);
            }
        }

        await FillAsync(work, parkId, empty, day, cancellationToken);
    }

    private static async Task FillAsync(Work work, long parkId, IEnumerable<GardenPlace> places, DateTimeOffset hour, CancellationToken cancellationToken)
    {
        foreach (var place in places)
        {
            await using var update = work.Command("UPDATE dbo.garden_soil SET moisture = 1, moisture_at = @hour WHERE gardener_id = @park AND place_code = @place;");
            update.Parameters.Add("@park", SqlDbType.BigInt).Value = parkId;
            update.Parameters.Add("@place", SqlDbType.VarChar, 32).Value = place.Code;
            Work.AddTime(update, "@hour", hour);
            await update.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    // A wild seed that the park gets. It lies on the ground there until it comes up or rots.
    private static async Task<(long Find, long Genome)> AddFindAsync(
        Work work, long parkId, RegionParks region, DateOnly week, int number, (string? Kind, long? Cross) what, Genome genome, DateTimeOffset at, CancellationToken cancellationToken,
        string? broughtFrom = null)
    {
        await using var insert = work.Command("""
            INSERT dbo.genome (hash, format_version, sequence, catalogue_version)
            SELECT @hash, @format_version, @sequence, @catalogue_version
            WHERE NOT EXISTS (SELECT 1 FROM dbo.genome WITH (UPDLOCK, HOLDLOCK) WHERE hash = @hash);

            DECLARE @genome_id bigint = (SELECT genome_id FROM dbo.genome WHERE hash = @hash);
            INSERT dbo.wild_find (gardener_id, week_start, region_code, region_name, plant_number, kind_code, bred_cross_id, genome_id, found_at, brought_from)
            VALUES (@park, @week, @region_code, @region_name, @number, @kind_code, @cross, @genome_id, @at, @brought_from);
            SELECT CAST(SCOPE_IDENTITY() AS bigint), @genome_id;
            """);
        insert.Parameters.Add("@park", SqlDbType.BigInt).Value = parkId;
        insert.Parameters.Add("@week", SqlDbType.Date).Value = week;
        insert.Parameters.Add("@region_code", SqlDbType.Char, 15).Value = region.Region.Code;
        insert.Parameters.Add("@region_name", SqlDbType.NVarChar, 100).Value = region.Name;
        insert.Parameters.Add("@number", SqlDbType.SmallInt).Value = (short)number;
        insert.Parameters.Add("@kind_code", SqlDbType.VarChar, 32).Value = (object?)what.Kind ?? DBNull.Value;
        insert.Parameters.Add("@cross", SqlDbType.BigInt).Value = (object?)what.Cross ?? DBNull.Value;
        insert.Parameters.Add("@brought_from", SqlDbType.NVarChar, 100).Value = (object?)broughtFrom ?? DBNull.Value;
        insert.Parameters.Add("@hash", SqlDbType.Binary, 32).Value = genome.Hash.ToArray();
        insert.Parameters.Add("@format_version", SqlDbType.SmallInt).Value = (short)Genome.FormatVersion;
        insert.Parameters.Add("@sequence", SqlDbType.NVarChar, -1).Value = genome.CanonicalText;
        insert.Parameters.Add("@catalogue_version", SqlDbType.Int).Value = genome.Catalogue.Version;
        Work.AddTime(insert, "@at", at);
        await using var reader = await insert.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return (reader.GetInt64(0), reader.GetInt64(1));
    }

    // In an order that doesn't depend on when anyone looked.
    private static async Task<List<GroundSeed>> ReadBlownInAsync(Work work, long parkId, CancellationToken cancellationToken)
    {
        await using var select = work.Command("""
            SELECT w.wild_find_id, w.found_at FROM dbo.wild_find AS w WITH (FORCESEEK)
            WHERE w.gardener_id = @park AND w.gone_at IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.plant AS p WITH (FORCESEEK) WHERE p.wild_find_id = w.wild_find_id)
            ORDER BY w.found_at DESC, w.plant_number;
            """);
        select.Parameters.Add("@park", SqlDbType.BigInt).Value = parkId;
        var seeds = new List<GroundSeed>();
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            seeds.Add(new GroundSeed(reader.GetInt64(0), 1, reader.GetDateTimeOffset(1), IsWild: true));
        }

        return seeds;
    }

    private async Task<bool> HasRoomForWoodAsync(Work work, Dictionary<GardenPlace, Guid> garden, int bed, CancellationToken cancellationToken)
    {
        var count = 0;
        foreach (var plant in garden.Where(entry => entry.Key.Bed == bed).Select(entry => entry.Value))
        {
            count += await LockAsync(work, plant, cancellationToken) is { Checkpoint.IsAlive: true } stored && IsWoody(stored.Life) ? 1 : 0;
        }

        return count < _world.GardenRules.Park.MostWoodyInBed;
    }

    private static bool IsWoody(PlantLife life) => life.Woodiness >= 0.5;

    private bool HasStream(int bed) => bed <= _world.GardenRules.Park.StreamBeds;

    // A seed that waits for its season.
    private static bool IsResting(PlantCheckpoint plant, IEnvironment environment, DateTimeOffset at) =>
        plant is { IsAlive: true, Stage: LifeStage.Seed } && !environment.Sample(at).SeedsMaySprout;

    private static bool CanDrink(PlantCheckpoint plant, bool isResting) => plant is { IsAlive: true, State.Dormancy: null } && !isResting;

    private static List<double> MoistureOf(VisitedGarden garden, int bed)
    {
        var plants = garden.Plants.Where(plant => plant.Place.Bed == bed).ToDictionary(plant => plant.Place);
        return [.. garden.Soil.Where(soil => soil.Place.Bed == bed && plants.GetValueOrDefault(soil.Place) is null or { CanDrink: true }).Select(soil => soil.Moisture)];
    }

    // By all of it together, so that it isn't watered again for a single place. One that is very dry is enough, though.
    private BedState StateOf(IReadOnlyCollection<double> moisture)
    {
        var rules = _world.GardenRules.Park;
        return moisture.Count == 0 ? BedState.Moist
            : moisture.Average() < rules.DryBelow ? BedState.Dry
            : moisture.Average() < rules.WaterBelow || moisture.Min() < rules.DryBelow ? BedState.Drying
            : BedState.Moist;
    }

    private static long NextLong(RandomSource random, long step, string purpose) =>
        ((long)random.NextIndex(step, $"{purpose}.high", int.MaxValue) << 32) | (uint)random.NextIndex(step, $"{purpose}.low", int.MaxValue);

    /// <summary>The outdoors of a garden or a park.</summary>
    /// <param name="Places">All its places, eight to a bed.</param>
    /// <param name="Middle">Where a park is. Null for a garden, which can move.</param>
    /// <param name="Region">What grows wild around a park. Null for a garden.</param>
    private sealed record Plot(IReadOnlyList<GardenPlace> Places, Hexagon? Middle = null, RegionParks? Region = null)
    {
        public bool IsPark => Middle is not null;

        public int Beds => Places.Count / SoilDays.Places;
    }
}

/// <summary>A region's living park.</summary>
/// <param name="Region">Where it is.</param>
/// <param name="RegionName">What the region was called when it began.</param>
/// <param name="GardenerId">The garden that it is in the database.</param>
/// <param name="BegunAt">When it began.</param>
public sealed record LivingPark(Region Region, string RegionName, long GardenerId, DateTimeOffset BegunAt);

/// <summary>A park as it looks now.</summary>
/// <param name="Park">Which.</param>
/// <param name="Garden">Its plants and soil.</param>
/// <param name="Beds">Its four beds.</param>
public sealed record SeenPark(LivingPark Park, VisitedGarden Garden, IReadOnlyList<ParkBed> Beds);

/// <summary>A bed of a park.</summary>
/// <param name="Number">Which, from 1.</param>
/// <param name="HasStream">Whether it lies on the stream, which waters it once a week.</param>
/// <param name="State">How moist it is.</param>
public sealed record ParkBed(int Number, bool HasStream, BedState State);

/// <summary>How moist a bed is (R10).</summary>
public enum BedState
{
    /// <summary>It can't be watered.</summary>
    Moist,

    /// <summary>It can be watered.</summary>
    Drying,

    /// <summary>It needs water.</summary>
    Dry,
}
