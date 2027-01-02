using System.Data;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

// What happens between plants without the gardener: insects outdoors, and the pod that a plant makes by itself (docs/spec/phase-3.md, F15 and
// F16; ADR 0036, Decision 1).
public sealed partial class PlantStore
{
    /// <summary>
    /// Works out where insects went in every hour that has passed since the last time, and gives plants whose flowers ended without a pod
    /// one of their own. It comes out the same however often it is called.
    /// </summary>
    private async Task SettleGardenAsync(long gardenerId, CancellationToken cancellationToken)
    {
        // Mostly there is nothing to do, and then nothing is locked.
        var isSettled = await Work.ReadAsync(
            _connectionString,
            $"""
            SELECT 1 FROM dbo.garden AS g
            WHERE g.gardener_id = @gardener_id AND g.insects_until >= @until
                AND NOT EXISTS (SELECT 1 FROM dbo.plant AS p {OfGardener} WHERE p.gardener_id = g.gardener_id AND {NeedsOwnPod});
            """,
            reader => reader.GetInt32(0),
            cancellationToken,
            ("@gardener_id", gardenerId),
            ("@until", StepGrid.AtOrBefore(Now())));
        if (isSettled.Count > 0)
        {
            return;
        }

        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        var garden = await LockGardenAsync(work, gardenerId, cancellationToken);
        await SettleGardenAsync(work, gardenerId, garden, Now(), cancellationToken);
        await CommitAsync(work, cancellationToken);
    }

    // The garden has to be locked.
    private async Task SettleGardenAsync(
        Work work, long gardenerId, Dictionary<GardenPlace, Guid> garden, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await TurnDaysAsync(work, gardenerId, garden, now, cancellationToken);
        var (seed, from, outside, _, _) = await EnsureGardenAsync(work, gardenerId, now, cancellationToken);
        var insects = new Insects(seed, _world.GardenRules.Insects);
        var until = StepGrid.AtOrBefore(now);
        if (until > from)
        {
            // Every plant that may have been in flower has to be known for all of these hours. One that was moved or cleared since was
            // caught up then.
            var outdoors = new List<StoredPlant>();
            foreach (var (_, plant) in garden.Where(entry => entry.Key.Spot == Spot.Outdoors).OrderBy(entry => entry.Key.Number))
            {
                if (await LockAsync(work, plant, cancellationToken) is { Checkpoint.IsAlive: true } stored && stored.Checkpoint.AsOf < until)
                {
                    outdoors.Add(stored);
                }
            }

            foreach (var stored in outdoors)
            {
                await SaveCheckpointAsync(work, stored, await LiveAsync(work, stored, now, cancellationToken), cancellationToken);
            }

        }

        await MakePodsAsync(work, gardenerId, insects, from, until, outside, cancellationToken);
    }

    // Every plant outdoors has to have lived up to then.
    private async Task MakePodsAsync(
        Work work, long gardenerId, Insects insects, DateTimeOffset from, DateTimeOffset until, OutsideFrom outside, CancellationToken cancellationToken)
    {
        if (until > from)
        {
            await LetInsectsFlyAsync(work, gardenerId, insects, from, until, outside, cancellationToken);
            await using var update = work.Command("UPDATE dbo.garden SET insects_until = @until WHERE gardener_id = @gardener_id;");
            update.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
            Work.AddTime(update, "@until", until);
            await update.ExecuteNonQueryAsync(cancellationToken);
        }

        await MakeOwnPodsAsync(work, gardenerId, insects, cancellationToken);
    }

    private async Task LetInsectsFlyAsync(
        Work work, long gardenerId, Insects insects, DateTimeOffset from, DateTimeOffset until, OutsideFrom outside, CancellationToken cancellationToken)
    {
        var plants = new List<FloweringPlant>();
        foreach (var plant in await ReadFloweringAsync(work, gardenerId, from, cancellationToken))
        {
            var stays = await Surroundings.ReadStaysAsync(work, plant.PlantId, cancellationToken);
            if (stays.Any(stay => stay.Zone is not null))
            {
                var known = plant with { Stays = stays, Pods = await ReadPodsAsync(work, plant, cancellationToken) };
                if (plant.HasSport || plant.Phenotype.HasTrait("MNB"))
                {
                    // When the branch had an open flower depends on how fast it grew, and when flowers waited for the full moon on when that was found.
                    var life = await known.ReadLifeAsync(ReadLifeAsync);
                    known = known with { BranchHours = HoursWhen(life, PlantVisit.HasOpenBranch), ClosedHours = HoursWhen(life, looks => PlantVisit.IsWaitingForMoon(looks.Plant)) };
                }

                plants.Add(known);
            }
        }

        var zones = new Dictionary<string, OutdoorEnvironment>();
        var weeks = new Dictionary<(string Region, DateOnly Week), List<(OutsideFlower Flower, Phenotype Phenotype)>>();
        var parks = new Dictionary<string, List<ParkFlower>>();
        var isPark = (await FindPlotAsync(work, gardenerId, cancellationToken)).IsPark;
        for (var hour = from; hour < until && plants.Count > 0; hour += StepGrid.Step)
        {
            var open = plants.Where(plant => plant.IsOpen(hour)).ToList();
            foreach (var plant in open)
            {
                var flowering = plant.FloweringAt(hour);
                var pods = plant.Pods[flowering];
                if (pods.Count >= Pods.Most)
                {
                    continue;
                }

                // A gardener has one place, but may have moved to another one meanwhile.
                var zone = plant.ZoneAt(hour)!;
                if (!zones.TryGetValue(zone, out var outdoors))
                {
                    (outdoors, _) = await Surroundings.ReadZoneAsync(work, _world, zone, from - Surroundings.FrostAhead, cancellationToken);
                    zones.Add(zone, outdoors);
                }

                if (!insects.Fly(outdoors, hour))
                {
                    continue;
                }

                var wild = hour < outside.Wild ? [] : (await ReadWildFlowersAsync(work, zone, hour, weeks, cancellationToken)).Where(other => other.Phenotype.CanCrossWith(plant.Phenotype)).ToList();
                var park = isPark || hour < outside.Park ? [] : (await ReadParkFlowersAsync(work, zone, hour, from, parks, cancellationToken)).Where(other => other.Phenotype.CanCrossWith(plant.Phenotype)).ToList();
                if (insects.VisitTo(hour, plant.At(hour), [.. open.Where(other => other.Phenotype.CanCrossWith(plant.Phenotype)).Select(other => other.At(hour))], wild.Count, park.Count) is not { } visit)
                {
                    continue;
                }

                var giver = visit.From is { } home ? open.Single(other => other.Number == home.Number) : null;
                // The flowers at the end of the hour, so that none is chosen that was cut in it. Living the plant again is slow, so only a plant that is
                // visited does. That locks it too, before anyone can wait for its new pod.
                var looks = (await plant.ReadLifeAsync(ReadLifeAsync))[hour + StepGrid.Step];
                var isToBranch = visit.IsToBranch;
                var heads = FlowersFor(isToBranch);
                if (heads.Count == 0)
                {
                    isToBranch = !isToBranch;
                    heads = FlowersFor(isToBranch);
                }

                if (heads.Count == 0)
                {
                    continue; // all that are open bear a pod
                }

                var to = new Flower(plant.PlantId, KeyOf(isToBranch), insects.ChooseFlower(hour, plant.Number, heads));
                if (giver == plant && !await AcceptsOwnPollenAsync(work, to, cancellationToken))
                {
                    continue;
                }

                // Dated at the end of the hour, so that pollen put on by hand in the same hour came first, as it does here.
                var at = hour + StepGrid.Step;
                pods.Add(new PodSite(isToBranch, to.Head));
                var podSeed = insects.PodSeed(hour, plant.Number);
                if (giver is null)
                {
                    var pollen = visit.Outside < wild.Count ? wild[visit.Outside].Flower : await DescribeAsync(work, park[visit.Outside - wild.Count], hour, cancellationToken);
                    await Pods.AddFromOutsideAsync(work, gardenerId, to, flowering, pollen, at, pods.Count, podSeed, cancellationToken);
                }
                else
                {
                    await Pods.AddAsync(
                        work, to, flowering, new Flower(giver.PlantId, KeyOf(visit.IsFromBranch)), PollinationWay.ByInsects, at, pods.Count, podSeed, requestId: null, cancellationToken);
                }

                IReadOnlyList<int> FlowersFor(bool onBranch)
                {
                    var (open, withPod) = (plant.At(hour), PodSite.HeadsOf(pods, onBranch));
                    return onBranch
                        ? open.HasOpenBranch ? FlowerHeads.ForPollenOnBranch(looks, withPod) : []
                        : open.HasOpenFlower ? FlowerHeads.ForPollen(looks.Flowers, withPod) : [];
                }
            }
        }

        static string? KeyOf(bool isBranch) => isBranch ? SportBranch.OnlyKey : null;

        static HashSet<DateTimeOffset> HoursWhen(Dictionary<DateTimeOffset, PlantLooks> life, Func<PlantLooks, bool> isSo) => [.. life.Where(hour => isSo(hour.Value)).Select(hour => hour.Key)];

        Task<Dictionary<DateTimeOffset, PlantLooks>> ReadLifeAsync(Guid plant) => this.ReadLifeAsync(work, plant, cancellationToken);
    }

    // The wild plants that are in flower around a place in an hour. None where no region is open.
    private async Task<IReadOnlyList<(OutsideFlower Flower, Phenotype Phenotype)>> ReadWildFlowersAsync(
        Work work, string zone, DateTimeOffset hour, Dictionary<(string Region, DateOnly Week), List<(OutsideFlower Flower, Phenotype Phenotype)>> weeks,
        CancellationToken cancellationToken)
    {
        if (_world.Wild is not { } wild || wild.Regions.Find(Region.Of(Hexagon.Parse(zone))) is not { } region
            || region.WeekAt(hour) is var week && !region.IsOpenIn(week))
        {
            return [];
        }

        if (!weeks.TryGetValue((region.Region.Code, week), out var flowers))
        {
            _wildFounders ??= await ReadFoundersAsync(work, cancellationToken);
            var children = await WildChildren.ReadAsync(work, _world, region.Region.Code, week, cancellationToken);
            flowers =
            [
                .. new WildFlora(_world, wild.Populations, _wildFounders).List(region, week, children).Where(plant => plant.State == GrownState.Flowers)
                    .Select(plant => (
                        new OutsideFlower(region, week, plant.Number, plant.Founder, plant.Child?.Cross, plant.Child?.Kinds ?? [], plant.Genome), Phenotype.Express(plant.Genome))),
            ];
            weeks.Add((region.Region.Code, week), flowers);
        }

        return flowers;
    }

    /// <summary>How long before a day its gardens look at what is in flower in the living park.</summary>
    private static readonly TimeSpan ParkAhead = TimeSpan.FromHours(12);

    // What was in flower in the region's living park at noon of the day before (ADR 0051, J6). By then it never changes any more, so a garden comes out the
    // same whenever anyone looks. Branches are left out, and so are flowers that wait for the moon. Insects don't fly from one park to another.
    private async Task<IReadOnlyList<ParkFlower>> ReadParkFlowersAsync(
        Work work, string zone, DateTimeOffset hour, DateTimeOffset from, Dictionary<string, List<ParkFlower>> parks, CancellationToken cancellationToken)
    {
        if (_world.Wild?.Regions.Find(Region.Of(Hexagon.Parse(zone))) is not { } region)
        {
            return [];
        }

        if (!parks.TryGetValue(region.Region.Code, out var flowers))
        {
            parks.Add(region.Region.Code, flowers = await ReadParkPlantsAsync(work, region, from.AddDays(-2), cancellationToken));
        }

        var day = hour;
        while (OutdoorEnvironment.DateAt(Hexagon.Parse(zone), day - StepGrid.Step) == OutdoorEnvironment.DateAt(Hexagon.Parse(zone), hour))
        {
            day -= StepGrid.Step;
        }

        var at = day - ParkAhead;
        return [.. flowers.Where(plant => at < plant.GoneAt && plant.Flowerings.Any(flowering => flowering.OpenedAt <= at && !(flowering.ClosedAt <= at)))];
    }

    // Reading doesn't wait for anybody who waits for this garden: whoever locks a park and a garden has both before they change anything.
    private async Task<List<ParkFlower>> ReadParkPlantsAsync(Work work, RegionParks region, DateTimeOffset since, CancellationToken cancellationToken)
    {
        var plants = new List<(long Id, DateTimeOffset GoneAt, Genome Genome, List<PlantEvent> Events)>();
        await using (var select = work.Command($"""
            SELECT p.plant_id, p.cleared_at, g.sequence, g.catalogue_version, e.kind, e.occurred_at, e.detail
            FROM dbo.park AS k
            JOIN dbo.plant AS p {OfGardener} ON p.gardener_id = k.gardener_id
            JOIN dbo.genome AS g ON g.genome_id = p.genome_id
            JOIN dbo.plant_event AS e WITH (FORCESEEK) ON e.plant_id = p.plant_id
            WHERE k.region_code = @region AND (p.cleared_at IS NULL OR p.cleared_at > @since) AND e.kind IN ('{PlantEventKinds.StageChanged}', '{PlantEventKinds.Died}')
            ORDER BY p.plant_id, e.occurred_at, e.plant_event_id
            OPTION (LOOP JOIN); -- or it could read other gardeners' rows
            """))
        {
            select.Parameters.Add("@region", SqlDbType.Char, 15).Value = region.Region.Code;
            Work.AddTime(select, "@since", since);
            await using var reader = await select.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                if (plants.Count == 0 || plants[^1].Id != reader.GetInt64(0))
                {
                    plants.Add((
                        reader.GetInt64(0), reader.IsDBNull(1) ? DateTimeOffset.MaxValue : reader.GetDateTimeOffset(1),
                        Genome.Parse(reader.GetString(2), _world.GetCatalogue(reader.GetInt32(3))), []));
                }

                plants[^1].Events.Add(new PlantEvent(reader.GetDateTimeOffset(5), reader.GetString(4), Work.TextOrNull(reader, 6)));
            }
        }

        return
        [
            .. plants.Select(plant => new ParkFlower(region, plant.Id, plant.GoneAt, plant.Genome, Phenotype.Express(plant.Genome), FloweringsOf(plant.Events)))
                .Where(plant => plant.Flowerings.Count > 0 && !plant.Phenotype.HasTrait("MNB")),
        ];
    }

    private static async Task<OutsideFlower> DescribeAsync(Work work, ParkFlower plant, DateTimeOffset hour, CancellationToken cancellationToken)
    {
        var (kind, cross) = await Crosses.OfPlantAsync(work, plant.PlantId, cancellationToken);
        var kinds = cross is null ? [] : (await Crosses.TraceAsync(work, (kind, cross), cancellationToken)).Kinds;
        return new OutsideFlower(plant.Region, plant.Region.WeekAt(hour), Number: null, cross is null ? kind : null, cross, kinds, plant.Genome);
    }

    /// <summary>A plant of a living park that has flowered.</summary>
    private sealed record ParkFlower(
        RegionParks Region, long PlantId, DateTimeOffset GoneAt, Genome Genome, Phenotype Phenotype, IReadOnlyList<Flowering> Flowerings);

    /// <summary>From when on insects bring pollen from outside: from the hour in which the program first ran with it, so that no pod appears in the past.</summary>
    private sealed record OutsideFrom(DateTimeOffset Wild, DateTimeOffset Park);

    private IReadOnlyDictionary<string, Genome>? _wildFounders; // never change once loaded

    private async Task<IReadOnlyDictionary<string, Genome>> ReadFoundersAsync(Work work, CancellationToken cancellationToken)
    {
        await using var select = work.Command("SELECT f.code, g.sequence, g.catalogue_version FROM dbo.founder AS f JOIN dbo.genome AS g ON g.genome_id = f.genome_id;");
        var founders = new Dictionary<string, Genome>();
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            founders.Add(reader.GetString(0), Genome.Parse(reader.GetString(1), _world.GetCatalogue(reader.GetInt32(2))));
        }

        return founders;
    }

    // How a plant looked at the start of every hour so far, which only living it again can tell.
    private async Task<Dictionary<DateTimeOffset, PlantLooks>> ReadLifeAsync(Work work, Guid plant, CancellationToken cancellationToken)
    {
        var stored = (await LockAsync(work, plant, cancellationToken))!;
        var care = await ReadCareAsync(work, stored.PlantId, DateTimeOffset.MinValue, cancellationToken);
        var surroundings = await Surroundings.LoadAsync(
            work, _world, stored.PlantId, from: stored.Life.Start().AsOf, to: stored.Checkpoint.AsOf, rests: stored.Life.Rest is not null, cancellationToken);
        var (moments, _) = stored.Life.Replay(stored.Checkpoint.AsOf, care, surroundings.Environment);
        return moments.ToDictionary(moment => moment.At, moment => moment.Looks);
    }

    // The plants of a garden that were in flower at some time after an hour, wherever they stood and even if they are gone now.
    private async Task<List<FloweringPlant>> ReadFloweringAsync(
        Work work, long gardenerId, DateTimeOffset from, CancellationToken cancellationToken)
    {
        var candidates = new List<FloweringPlant>();
        await using (var select = work.Command($"""
            SELECT p.plant_id, p.public_id, p.number, p.has_sport, p.cleared_at, g.sequence, g.catalogue_version FROM ({NumberedPlants}) AS p
            JOIN dbo.genome AS g ON g.genome_id = p.genome_id
            WHERE p.cleared_at IS NULL OR p.cleared_at > @from
            ORDER BY p.number;
            """))
        {
            select.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
            Work.AddTime(select, "@from", from);
            await using var reader = await select.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                candidates.Add(new FloweringPlant(
                    reader.GetInt64(0), reader.GetGuid(1), (int)reader.GetInt64(2), reader.GetBoolean(3),
                    reader.IsDBNull(4) ? DateTimeOffset.MaxValue : reader.GetDateTimeOffset(4),
                    Phenotype.Express(Genome.Parse(reader.GetString(5), _world.GetCatalogue(reader.GetInt32(6))))));
            }
        }

        var plants = new List<FloweringPlant>();
        foreach (var plant in candidates)
        {
            var flowerings = await ReadFloweringsAsync(work, plant.PlantId, cancellationToken);
            if (flowerings.Any(flowering => (flowering.ClosedAt < plant.GoneAt ? flowering.ClosedAt : plant.GoneAt) > from))
            {
                plants.Add(plant with { Flowerings = flowerings });
            }
        }

        return plants;
    }

    private static async Task<Dictionary<int, List<PodSite>>> ReadPodsAsync(Work work, FloweringPlant plant, CancellationToken cancellationToken)
    {
        var pods = new Dictionary<int, List<PodSite>>();
        for (var flowering = 1; flowering <= plant.Flowerings.Count; flowering++)
        {
            pods.Add(flowering, await Pods.ReadSitesAsync(work, plant.PlantId, flowering, cancellationToken));
        }

        return pods;
    }

    // When a plant was in flower, the first time first, which is how its flowerings are numbered.
    private static async Task<List<Flowering>> ReadFloweringsAsync(
        Work work, long plantId, CancellationToken cancellationToken)
    {
        await using var select = work.Command($"""
            SELECT kind, occurred_at, detail FROM dbo.plant_event WITH (FORCESEEK)
            WHERE plant_id = @plant_id AND kind IN ('{PlantEventKinds.StageChanged}', '{PlantEventKinds.Died}')
            ORDER BY occurred_at, plant_event_id;
            """);
        select.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
        var events = new List<PlantEvent>();
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            events.Add(new PlantEvent(reader.GetDateTimeOffset(1), reader.GetString(0), Work.TextOrNull(reader, 2)));
        }

        return FloweringsOf(events);
    }

    // From its changes of stage and its death, in order.
    private static List<Flowering> FloweringsOf(IEnumerable<PlantEvent> events)
    {
        var flowerings = new List<Flowering>();
        foreach (var item in events)
        {
            var detail = item.Detail is null ? null : JsonNode.Parse(item.Detail);
            var isEnd = (string?)detail?["from"] == "flowering";
            if ((string?)detail?["to"] == "flowering")
            {
                flowerings.Add(new Flowering(item.OccurredAt, null, IsOver: false));
            }
            else if (flowerings.Count > 0 && flowerings[^1].ClosedAt is null && (isEnd || item.Kind == PlantEventKinds.Died))
            {
                flowerings[^1] = flowerings[^1] with { ClosedAt = item.OccurredAt, IsOver = isEnd };
            }
        }

        return flowerings;
    }

    // A plant whose flowers ended without a pod uses its own pollen, or notes that it rejects it (F16). Only now, because an insect may have
    // come in the last hours of its flowers.
    private async Task MakeOwnPodsAsync(Work work, long gardenerId, Insects insects, CancellationToken cancellationToken)
    {
        var plants = new List<(long PlantId, Guid PublicId, int Number)>();
        await using (var select = work.Command($"SELECT p.plant_id, p.public_id, p.number FROM ({NumberedPlants}) AS p WHERE {NeedsOwnPod} ORDER BY p.number;"))
        {
            select.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
            await using var reader = await select.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                plants.Add((reader.GetInt64(0), reader.GetGuid(1), (int)reader.GetInt64(2)));
            }
        }

        foreach (var (plantId, publicId, number) in plants)
        {
            await LockAsync(work, publicId, cancellationToken); // before anyone can wait for its new pod
            Dictionary<DateTimeOffset, PlantLooks>? life = null;
            var tried = await ReadOwnTriesAsync(plantId);
            foreach (var (index, flowering) in (await ReadFloweringsAsync(work, plantId, cancellationToken)).Index())
            {
                if (flowering.IsOver && !tried.Contains(index + 1))
                {
                    var endedAt = flowering.ClosedAt!.Value;
                    if ((await Pods.ReadSitesAsync(work, plantId, index + 1, cancellationToken)).Count > 0)
                    {
                        continue;
                    }

                    // The pod grows on the youngest flower (ADR 0041, T4).
                    life ??= await ReadLifeAsync(work, publicId, cancellationToken);
                    var open = life.TryGetValue(endedAt, out var looks) ? FlowerHeads.Open(looks.Flowers, withPod: []) : [];
                    await PollinateItselfAsync(work, new Flower(plantId, Head: open.Count > 0 ? open[^1] : null), index + 1, endedAt, insects.PodSeed(endedAt, number), cancellationToken);
                }
            }
        }

        // The flowerings after which it noted that it rejects its own pollen.
        async Task<HashSet<int>> ReadOwnTriesAsync(long plantId)
        {
            await using var select = work.Command(
                "SELECT flowering FROM dbo.pollination WITH (FORCESEEK) WHERE plant_id = @plant_id AND pod_number IS NULL AND way_code = 'by_itself';");
            select.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
            var tried = new HashSet<int>();
            await using var reader = await select.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                tried.Add(reader.GetInt16(0));
            }

            return tried;
        }
    }

    // Insects come from the hour on in which a garden is first worked out. Never sooner, because pods can't appear in the past.
    private static async Task<(long Seed, DateTimeOffset InsectsUntil, OutsideFrom Outside, DateTimeOffset? DayStartedAt, DateTimeOffset? NextDayAt)> EnsureGardenAsync(
        Work work, long gardenerId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var ensure = work.Command("""
            INSERT dbo.garden (gardener_id, random_seed, insects_until, wild_from, park_from)
            SELECT @gardener_id, @random_seed, @now, @now, @now WHERE NOT EXISTS (SELECT 1 FROM dbo.garden WHERE gardener_id = @gardener_id);
            UPDATE dbo.garden SET wild_from = @now WHERE gardener_id = @gardener_id AND wild_from IS NULL;
            UPDATE dbo.garden SET park_from = @now WHERE gardener_id = @gardener_id AND park_from IS NULL;

            SELECT random_seed, insects_until, wild_from, park_from, day_started_at, next_day_at FROM dbo.garden WHERE gardener_id = @gardener_id;
            """);
        ensure.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        ensure.Parameters.Add("@random_seed", SqlDbType.BigInt).Value = BitConverter.ToInt64(RandomNumberGenerator.GetBytes(sizeof(long)));
        Work.AddTime(ensure, "@now", StepGrid.AtOrBefore(now));
        await using var reader = await ensure.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return (reader.GetInt64(0), reader.GetDateTimeOffset(1), new OutsideFrom(reader.GetDateTimeOffset(2), reader.GetDateTimeOffset(3)), TimeOrNull(4), TimeOrNull(5));

        DateTimeOffset? TimeOrNull(int column) => reader.IsDBNull(column) ? null : reader.GetDateTimeOffset(column);
    }

    // A garden's plants, those that are gone included, by the order they were planted in.
    private const string NumberedPlants =
        $"SELECT *, ROW_NUMBER() OVER (ORDER BY plant_id) AS number FROM dbo.plant {OfGardener} WHERE gardener_id = @gardener_id";

    // How often a plant's flowers have ended, or once more for one that grew old without flowering again. It reads
    // neither events nor the state: whoever holds no lock on the plant could wait for them in a circle with someone who does.
    private const string FloweringsOver =
        "(p.flowering - IIF(p.stage IN ('seeding', 'senescent'), 0, 1))";

    // Not every flowering that is over has a pod, or a note that it got none. Old age can make it look so, which only costs another look.
    private const string NeedsOwnPod = $"""
        p.place_code IS NOT NULL
        AND {FloweringsOver} > (
            SELECT COUNT(*) FROM (
                SELECT o.flowering FROM dbo.pollination AS o WITH (FORCESEEK) WHERE o.plant_id = p.plant_id AND o.pod_number IS NOT NULL
                UNION
                SELECT o.flowering FROM dbo.pollination AS o WITH (FORCESEEK)
                WHERE o.plant_id = p.plant_id AND o.pod_number IS NULL AND o.way_code = 'by_itself') AS done
            WHERE done.flowering <= {FloweringsOver})
        """;

    /// <summary>A time in which a plant was in flower.</summary>
    /// <param name="OpenedAt">When its first flower opened.</param>
    /// <param name="ClosedAt">When the last one was over or the plant died, or null.</param>
    /// <param name="IsOver">Whether the flowers ended while it lived.</param>
    private sealed record Flowering(DateTimeOffset OpenedAt, DateTimeOffset? ClosedAt, bool IsOver);

    // A plant while insects are worked out.
    private sealed record FloweringPlant(long PlantId, Guid PublicId, int Number, bool HasSport, DateTimeOffset GoneAt, Phenotype Phenotype)
    {
        public List<Flowering> Flowerings { get; init; } = [];

        public List<(DateTimeOffset Since, string? Zone)> Stays { get; init; } = [];

        public HashSet<DateTimeOffset> BranchHours { get; init; } = [];

        /// <summary>When its own flowers waited for the full moon.</summary>
        public HashSet<DateTimeOffset> ClosedHours { get; init; } = [];

        /// <summary>Those that it bears from each flowering.</summary>
        public Dictionary<int, List<PodSite>> Pods { get; init; } = [];

        private Dictionary<DateTimeOffset, PlantLooks>? Life { get; set; }

        /// <summary>How it looked at the start of each hour. Read once, when it is first asked for.</summary>
        public async Task<Dictionary<DateTimeOffset, PlantLooks>> ReadLifeAsync(Func<Guid, Task<Dictionary<DateTimeOffset, PlantLooks>>> read) => Life ??= await read(PublicId);

        /// <summary>Whether it had a flower outdoors for the whole of an hour.</summary>
        public bool IsOpen(DateTimeOffset hour) => FloweringAt(hour) > 0 && hour + StepGrid.Step <= GoneAt && ZoneAt(hour) is not null
            && (!ClosedHours.Contains(hour) || BranchHours.Contains(hour));

        /// <summary>Which of its flowerings lasted through an hour, from 1, or 0 for none.</summary>
        public int FloweringAt(DateTimeOffset hour) =>
            1 + Flowerings.FindIndex(flowering => hour >= flowering.OpenedAt && !(hour + StepGrid.Step > flowering.ClosedAt));

        public string? ZoneAt(DateTimeOffset hour) => Stays.LastOrDefault(stay => stay.Since <= hour).Zone;

        public OpenPlant At(DateTimeOffset hour) => new(Number, !ClosedHours.Contains(hour), BranchHours.Contains(hour));
    }
}
