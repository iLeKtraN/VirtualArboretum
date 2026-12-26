using System.Data;
using System.Security.Cryptography;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core;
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
        var (seed, from) = await EnsureGardenAsync(work, gardenerId, now, cancellationToken);
        var insects = new Insects(seed, _world.GardenRules.Insects);
        var until = StepGrid.AtOrBefore(now);
        if (until > from)
        {
            // Every plant that may have been in flower has to be known for all of these hours. One that was moved or cleared since was
            // caught up then. All are locked before the first one lives, because living locks the weather that others may wait for.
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

            await LetInsectsFlyAsync(work, gardenerId, insects, from, until, cancellationToken);
            await using var update = work.Command("UPDATE dbo.garden SET insects_until = @until WHERE gardener_id = @gardener_id;");
            update.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
            Work.AddTime(update, "@until", until);
            await update.ExecuteNonQueryAsync(cancellationToken);
        }

        await MakeOwnPodsAsync(work, gardenerId, insects, cancellationToken);
    }

    private async Task LetInsectsFlyAsync(
        Work work, long gardenerId, Insects insects, DateTimeOffset from, DateTimeOffset until, CancellationToken cancellationToken)
    {
        var plants = new List<FloweringPlant>();
        foreach (var plant in await ReadFloweringAsync(work, gardenerId, from, cancellationToken))
        {
            var stays = await Surroundings.ReadStaysAsync(work, plant.PlantId, cancellationToken);
            if (stays.Any(stay => stay.Zone is not null))
            {
                plants.Add(plant with
                {
                    Stays = stays,
                    BranchHours = plant.HasSport ? await FindBranchHoursAsync(work, plant, cancellationToken) : [],
                    Pods = await Pods.CountAsync(work, plant.PlantId, cancellationToken),
                });
            }
        }

        var zones = new Dictionary<string, OutdoorEnvironment>();
        for (var hour = from; hour < until && plants.Count > 0; hour += StepGrid.Step)
        {
            var open = plants.Where(plant => plant.IsOpen(hour)).ToList();
            foreach (var plant in open.Where(plant => plant.Pods < Pods.Most))
            {
                // A gardener has one place, but may have moved to another one meanwhile.
                var zone = plant.ZoneAt(hour)!;
                if (!zones.TryGetValue(zone, out var outdoors))
                {
                    (outdoors, _) = await Surroundings.ReadZoneAsync(work, _world, zone, from, cancellationToken);
                    zones.Add(zone, outdoors);
                }

                if (!insects.Fly(outdoors, hour)
                    || insects.VisitTo(hour, plant.At(hour), [.. open.Select(other => other.At(hour))]) is not { } visit)
                {
                    continue;
                }

                var giver = open.Single(other => other.Number == visit.From.Number);
                var (to, pollen) = (new Flower(plant.PlantId, KeyOf(visit.IsToBranch)), new Flower(giver.PlantId, KeyOf(visit.IsFromBranch)));
                if (giver == plant && !await AcceptsOwnPollenAsync(work, to, cancellationToken))
                {
                    continue;
                }

                // Dated at the end of the hour, so that pollen put on by hand in the same hour came first, as it does here.
                var at = hour + StepGrid.Step;
                await Pods.AddAsync(work, to, pollen, PollinationWay.ByInsects, at, ++plant.Pods, insects.PodSeed(hour, plant.Number), requestId: null, cancellationToken);
            }
        }

        static string? KeyOf(bool isBranch) => isBranch ? SportBranch.OnlyKey : null;
    }

    // When the branch of a plant had an open flower. That depends on how fast it grew, which only living the plant again can tell.
    private async Task<HashSet<DateTimeOffset>> FindBranchHoursAsync(Work work, FloweringPlant plant, CancellationToken cancellationToken)
    {
        var stored = (await LockAsync(work, plant.PublicId, cancellationToken))!;
        var care = await ReadCareAsync(work, plant.PlantId, DateTimeOffset.MinValue, cancellationToken);
        var surroundings = await Surroundings.LoadAsync(
            work, _world, plant.PlantId, from: stored.Life.Start().AsOf, to: stored.Checkpoint.AsOf, cancellationToken);
        var (moments, _) = stored.Life.Replay(stored.Checkpoint.AsOf, care, surroundings.Environment);
        return [.. moments.Where(moment => PlantVisit.IsBranchLargeEnough(moment.Looks)).Select(moment => moment.At)];
    }

    // The plants of a garden that were in flower at some time after an hour, wherever they stood and even if they are gone now.
    private static async Task<List<FloweringPlant>> ReadFloweringAsync(
        Work work, long gardenerId, DateTimeOffset from, CancellationToken cancellationToken)
    {
        var candidates = new List<FloweringPlant>();
        await using (var select = work.Command($"""
            SELECT p.plant_id, p.public_id, p.number, p.has_sport, p.cleared_at FROM ({NumberedPlants}) AS p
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
                    reader.GetInt64(0), reader.GetGuid(1), (int)reader.GetInt64(2), reader.GetBoolean(3), default,
                    reader.IsDBNull(4) ? DateTimeOffset.MaxValue : reader.GetDateTimeOffset(4)));
            }
        }

        var plants = new List<FloweringPlant>();
        foreach (var plant in candidates)
        {
            if (await ReadFlowersAsync(work, plant.PlantId, cancellationToken) is not { } flowers)
            {
                continue;
            }

            var closedAt = flowers.ClosedAt < plant.ClosedAt ? flowers.ClosedAt.Value : plant.ClosedAt;
            if (closedAt > from)
            {
                plants.Add(plant with { OpenedAt = flowers.OpenedAt, ClosedAt = closedAt });
            }
        }

        return plants;
    }

    // When a plant's first flower opened, and when the last one was over or it died, if that is so. Null if it never had one.
    private static async Task<(DateTimeOffset OpenedAt, DateTimeOffset? ClosedAt)?> ReadFlowersAsync(
        Work work, long plantId, CancellationToken cancellationToken)
    {
        await using var select = work.Command($"""
            SELECT kind, occurred_at, JSON_VALUE(detail, '$.from'), JSON_VALUE(detail, '$.to') FROM dbo.plant_event WITH (FORCESEEK)
            WHERE plant_id = @plant_id AND kind IN ('{PlantEventKinds.StageChanged}', '{PlantEventKinds.Died}')
            ORDER BY occurred_at, plant_event_id;
            """);
        select.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
        var (openedAt, closedAt) = ((DateTimeOffset?)null, (DateTimeOffset?)null);
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var at = reader.GetDateTimeOffset(1);
            openedAt ??= Work.TextOrNull(reader, 3) == "flowering" ? at : null;
            closedAt ??= reader.GetString(0) == PlantEventKinds.Died || Work.TextOrNull(reader, 2) == "flowering" ? at : null;
        }

        return openedAt is null ? null : (openedAt.Value, closedAt);
    }

    // A plant whose flowers ended without a pod uses its own pollen, or notes that it rejects it (F16). Only now, because an insect may have
    // come in the last hours of its flowers.
    private async Task MakeOwnPodsAsync(Work work, long gardenerId, Insects insects, CancellationToken cancellationToken)
    {
        var plants = new List<(long PlantId, int Number)>();
        await using (var select = work.Command($"SELECT p.plant_id, p.number FROM ({NumberedPlants}) AS p WHERE {NeedsOwnPod} ORDER BY p.number;"))
        {
            select.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
            await using var reader = await select.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                plants.Add((reader.GetInt64(0), (int)reader.GetInt64(1)));
            }
        }

        foreach (var (plantId, number) in plants)
        {
            var endedAt = (await ReadFlowersAsync(work, plantId, cancellationToken))!.Value.ClosedAt!.Value;
            await PollinateItselfAsync(work, plantId, endedAt, insects.PodSeed(endedAt, number), cancellationToken);
        }
    }

    // Insects come from the hour on in which a garden is first worked out. Never sooner, because pods can't appear in the past.
    private static async Task<(long Seed, DateTimeOffset InsectsUntil)> EnsureGardenAsync(
        Work work, long gardenerId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var ensure = work.Command("""
            INSERT dbo.garden (gardener_id, random_seed, insects_until)
            SELECT @gardener_id, @random_seed, @now WHERE NOT EXISTS (SELECT 1 FROM dbo.garden WHERE gardener_id = @gardener_id);

            SELECT random_seed, insects_until FROM dbo.garden WHERE gardener_id = @gardener_id;
            """);
        ensure.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        ensure.Parameters.Add("@random_seed", SqlDbType.BigInt).Value = BitConverter.ToInt64(RandomNumberGenerator.GetBytes(sizeof(long)));
        Work.AddTime(ensure, "@now", StepGrid.AtOrBefore(now));
        await using var reader = await ensure.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return (reader.GetInt64(0), reader.GetDateTimeOffset(1));
    }

    // A garden's plants, those that are gone included, by the order they were planted in.
    private const string NumberedPlants =
        $"SELECT *, ROW_NUMBER() OVER (ORDER BY plant_id) AS number FROM dbo.plant {OfGardener} WHERE gardener_id = @gardener_id";

    private const string NeedsOwnPod = """
        p.place_code IS NOT NULL AND p.stage IN ('seeding', 'senescent')
        AND NOT EXISTS (SELECT 1 FROM dbo.pollination AS o WITH (FORCESEEK) WHERE o.plant_id = p.plant_id AND o.pod_number IS NOT NULL)
        AND NOT EXISTS (
            SELECT 1 FROM dbo.pollination AS o WITH (FORCESEEK) WHERE o.plant_id = p.plant_id AND o.pod_number IS NULL AND o.way_code = 'by_itself')
        """;

    // A plant while insects are worked out.
    private sealed record FloweringPlant(long PlantId, Guid PublicId, int Number, bool HasSport, DateTimeOffset OpenedAt, DateTimeOffset ClosedAt)
    {
        public List<(DateTimeOffset Since, string? Zone)> Stays { get; init; } = [];

        public HashSet<DateTimeOffset> BranchHours { get; init; } = [];

        public int Pods { get; set; }

        /// <summary>Whether it had a flower outdoors for the whole of an hour.</summary>
        public bool IsOpen(DateTimeOffset hour) => hour >= OpenedAt && hour + StepGrid.Step <= ClosedAt && ZoneAt(hour) is not null;

        public string? ZoneAt(DateTimeOffset hour) => Stays.LastOrDefault(stay => stay.Since <= hour).Zone;

        public OpenPlant At(DateTimeOffset hour) => new(Number, BranchHours.Contains(hour));
    }
}
