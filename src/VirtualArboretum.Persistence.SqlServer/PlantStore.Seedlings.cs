using System.Data;
using System.Text.Json;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.State;

namespace VirtualArboretum.Persistence.SqlServer;

// Dead plants that rot away outdoors, and the seeds on the ground (ADR 0044, Decisions 7 to 9). The garden is locked for all of it.
public sealed partial class PlantStore
{
    /// <summary>Picks up seeds of a fallen pod and puts them in the drawer. Doing it again changes nothing.</summary>
    /// <param name="gardenerId">Whose garden.</param>
    /// <param name="podId">The pod that they came from.</param>
    /// <param name="numbers">Which seeds, from 1 to 3. One that has come up or rotted meanwhile is passed over.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>False if none of them lies there or is in the drawer.</returns>
    public async Task<bool> PickUpSeedsAsync(long gardenerId, Guid podId, IReadOnlyCollection<int> numbers, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(numbers);
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        var garden = await LockGardenAsync(work, gardenerId, cancellationToken);
        var now = Now();
        await TurnDaysAsync(work, gardenerId, garden, now, cancellationToken);

        long? pod = null;
        var (lying, inDrawer) = (new List<int>(), new List<int>());
        await using (var select = work.Command("""
            SELECT s.pollination_id, s.seed_number, IIF(s.gone_at IS NULL, 1, 0), IIF(b.bred_seed_id IS NOT NULL AND b.plant_id IS NULL AND b.gone_at IS NULL, 1, 0)
            FROM dbo.pollination AS o WITH (FORCESEEK)
            JOIN dbo.ground_seed AS s WITH (FORCESEEK) ON s.pollination_id = o.pollination_id
            LEFT JOIN dbo.bred_seed AS b WITH (FORCESEEK) ON b.pollination_id = s.pollination_id AND b.seed_number = s.seed_number
            WHERE o.public_id = @pod AND s.gardener_id = @gardener_id;
            """))
        {
            select.Parameters.Add("@pod", SqlDbType.UniqueIdentifier).Value = podId;
            select.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
            await using var reader = await select.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                pod = reader.GetInt64(0);
                lying.AddRange(reader.GetInt32(2) == 1 ? [reader.GetByte(1)] : []);
                inDrawer.AddRange(reader.GetInt32(3) == 1 ? [reader.GetByte(1)] : []);
            }
        }

        var found = lying.Intersect(numbers).ToList();
        if (pod is { } id && found.Count > 0)
        {
            await Pods.KeepAsync(work, id, found, _world, now, cancellationToken);
            await LeaveGroundAsync(work, [.. found.Select(number => new GroundSeed(id, number, now))], now, cancellationToken);
        }

        await CommitAsync(work, cancellationToken);
        return found.Count > 0 || inDrawer.Intersect(numbers).Any();
    }

    /// <summary>Says whether seeds may come up in a place outdoors from the next day on (Decision 8).</summary>
    /// <returns>False if the gardener has set no place on the map, so there is no soil yet.</returns>
    public async Task<bool> LetSeedsComeUpAsync(long gardenerId, int number, bool mayComeUp, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        var garden = await LockGardenAsync(work, gardenerId, cancellationToken);
        await TurnDaysAsync(work, gardenerId, garden, Now(), cancellationToken); // the days until now go by what was so then
        await using var update = work.Command("UPDATE dbo.garden_soil SET seeds_come_up = @may WHERE gardener_id = @gardener_id AND place_code = @place;");
        update.Parameters.Add("@may", SqlDbType.Bit).Value = mayComeUp;
        update.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        update.Parameters.Add("@place", SqlDbType.VarChar, 32).Value = OutdoorPlaces[number - 1].Code;
        var isFound = await update.ExecuteNonQueryAsync(cancellationToken) == 1;
        await CommitAsync(work, cancellationToken);
        return isFound;
    }

    // What there is to do in the garden before a day begins. It is decided by how things stand, and done once that is saved.
    private List<Func<Task>> FindChanges(
        Work work, long gardenerId, Plot plot, Dictionary<GardenPlace, Guid> garden, Seedlings seedlings, IEnumerable<GroundSeed> ground, IReadOnlyList<SoilPlace> soil,
        LivedDays?[] plants, DateTimeOffset day, OutdoorEnvironment outdoors, CancellationToken cancellationToken)
    {
        var (changes, lying) = (new List<Func<Task>>(), ground.ToList());
        for (var index = 0; index < plants.Length; index++)
        {
            var (place, earth) = (plot.Places[index], soil[index]);
            if (plants[index] is { } plant)
            {
                if (seedlings.HasRotted(plant.Now, day))
                {
                    changes.Add(() => RotAsync(work, garden, place, plant, day, cancellationToken));
                }
            }
            else if (earth.SeedsComeUp && outdoors.Sample(day).SeedsMaySprout && seedlings.ComesUp(index, day, lying.Count, Moisture) is { } which)
            {
                var (seed, water, randomSeed) = (lying[which], Moisture(), seedlings.PlantSeed(index, day));
                lying.RemoveAt(which);
                changes.Add(() => ComeUpAsync(work, gardenerId, plot, garden, place, seed, water, randomSeed, day, cancellationToken));
            }

            double Moisture() => Soil.DryOut(earth, day, outdoors).Moisture;
        }

        if (plot.Region is { } region && OutdoorEnvironment.DateAt(plot.Middle!, day) is { DayOfWeek: DayOfWeek.Monday } monday)
        {
            changes.Add(() => BlowInAsync(work, gardenerId, region, monday, seedlings, day, cancellationToken));
            changes.Add(() => LetStreamFlowAsync(work, gardenerId, plot, soil, plants, day, outdoors, cancellationToken));
        }

        return changes;
    }

    // All of its pods have to be there before they fall.
    private async Task RotAsync(
        Work work, Dictionary<GardenPlace, Guid> garden, GardenPlace place, LivedDays plant, DateTimeOffset day, CancellationToken cancellationToken)
    {
        var (gardenerId, plantId) = (plant.Plant.GardenerId, plant.Plant.PlantId);
        await MakePodsUntilAsync(work, gardenerId, day, cancellationToken);
        await LetSeedsFallAsync(work, gardenerId, plantId, plant.Now, day, cancellationToken);
        await TakeAwayAsync(work, plantId, day, hasRotted: true, cancellationToken);
        garden.Remove(place);
    }

    private async Task MakePodsUntilAsync(Work work, long gardenerId, DateTimeOffset day, CancellationToken cancellationToken)
    {
        var (seed, from, outside, _, _) = await EnsureGardenAsync(work, gardenerId, day, cancellationToken);
        await MakePodsAsync(work, gardenerId, new Insects(seed, _world.GardenRules.Insects), from, day, outside, cancellationToken);
    }

    // The seeds left in the ripe pods of its last flowering, as many as may fall.
    private async Task LetSeedsFallAsync(Work work, long gardenerId, long plantId, PlantCheckpoint plant, DateTimeOffset at, CancellationToken cancellationToken)
    {
        await using var insert = work.Command($"""
            INSERT dbo.ground_seed (gardener_id, pollination_id, seed_number, fell_at)
            SELECT TOP (@most) @gardener_id, o.pollination_id, seed.number, @at
            FROM dbo.pollination AS o WITH (FORCESEEK)
            CROSS JOIN (VALUES ({string.Join("), (", Enumerable.Range(1, Pods.SeedsInEach))})) AS seed (number)
            WHERE o.plant_id = @plant_id AND o.pod_number IS NOT NULL
                AND o.flowering = (
                    SELECT MAX(last.flowering) FROM dbo.pollination AS last WITH (FORCESEEK)
                    WHERE last.plant_id = @plant_id AND last.pod_number IS NOT NULL AND last.flowering <= @ripe)
                AND NOT EXISTS (SELECT 1 FROM dbo.bred_seed AS b WITH (FORCESEEK) WHERE b.pollination_id = o.pollination_id AND b.seed_number = seed.number)
            ORDER BY o.pod_number, seed.number
            OPTION (LOOP JOIN); -- or it could read other gardeners' rows, as for plant_day
            """);
        insert.Parameters.Add("@most", SqlDbType.Int).Value = _world.GardenRules.Seedlings.MostFromOnePlant;
        insert.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        insert.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
        insert.Parameters.Add("@ripe", SqlDbType.SmallInt).Value = (short)PlantVisit.LastRipeFlowering(plant);
        Work.AddTime(insert, "@at", at);
        await insert.ExecuteNonQueryAsync(cancellationToken);
    }

    // It is a bred seed like one from the drawer, only that nobody planted it (E9).
    private async Task ComeUpAsync(
        Work work, long gardenerId, Plot plot, Dictionary<GardenPlace, Guid> garden, GardenPlace place, GroundSeed seed, double water, long randomSeed, DateTimeOffset day,
        CancellationToken cancellationToken)
    {
        if (!seed.IsWild)
        {
            await Pods.KeepAsync(work, seed.Pod, [seed.Number], _world, day, cancellationToken);
        }

        long genomeId, bredSeedId;
        long? varietyId;
        Genome genome;
        string zone;
        await using (var find = work.Command(seed.IsWild
            ? """
            SELECT g.genome_id, g.sequence, g.catalogue_version, CAST(0 AS bigint), NULL, owner.zone_code
            FROM dbo.wild_find AS w
            JOIN dbo.genome AS g ON g.genome_id = w.genome_id
            JOIN dbo.gardener AS owner ON owner.gardener_id = w.gardener_id
            WHERE w.wild_find_id = @pod;
            """
            : $"""
            SELECT g.genome_id, g.sequence, g.catalogue_version, b.bred_seed_id, {PlantKind.VarietyOf("o", "bearer", "giver")}, owner.zone_code
            FROM dbo.pollination AS o
            JOIN dbo.plant AS bearer WITH (FORCESEEK) ON bearer.plant_id = o.plant_id
            LEFT JOIN dbo.plant AS giver WITH (FORCESEEK) ON giver.plant_id = o.pollen_plant_id
            JOIN dbo.bred_seed AS b WITH (FORCESEEK) ON b.pollination_id = o.pollination_id AND b.seed_number = @number
            JOIN dbo.genome AS g ON g.genome_id = b.genome_id
            JOIN dbo.gardener AS owner ON owner.gardener_id = @gardener_id
            WHERE o.pollination_id = @pod;
            """))
        {
            find.Parameters.Add("@pod", SqlDbType.BigInt).Value = seed.Pod;
            find.Parameters.Add("@number", SqlDbType.TinyInt).Value = (byte)seed.Number;
            find.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
            await using var reader = await find.ExecuteReaderAsync(cancellationToken);
            await reader.ReadAsync(cancellationToken);
            (genomeId, bredSeedId, zone) = (reader.GetInt64(0), reader.GetInt64(3), reader.GetString(5));
            genome = Genome.Parse(reader.GetString(1), _world.GetCatalogue(reader.GetInt32(2)));
            varietyId = reader.IsDBNull(4) ? null : Convert.ToInt64(reader.GetValue(4), null);
        }

        // In a park shrubs and trees would take every place (ADR 0050, R4). The seed stays on the ground.
        if (plot.IsPark && IsWoody(_world.CreateLife(genome, randomSeed, day, _world.CurrentRules.Version))
            && !await HasRoomForWoodAsync(work, garden, place.Bed, cancellationToken))
        {
            return;
        }

        var (publicId, plantId) = await InsertPlantAsync(
            work,
            new NewPlant(
                gardenerId, place, genomeId, genome, Name: null, randomSeed, day, PlantStart.Seed, seed.IsWild ? null : seed.Pod, varietyId, PlantState.Round(water),
                WildFindId: seed.IsWild ? seed.Pod : null),
            cancellationToken);
        if (!seed.IsWild)
        {
            await Pods.UseSeedAsync(work, bredSeedId, plantId, cancellationToken);
        }

        await PutAsync(work, plantId, day, zone, day, cancellationToken);
        await LeaveGroundAsync(work, [seed], day, cancellationToken);
        garden.Add(place, publicId);
    }

    // The newest first. All that fell at once are in an order that doesn't depend on when anyone looked.
    private static async Task<List<GroundSeed>> ReadGroundAsync(Work work, long gardenerId, Plot plot, CancellationToken cancellationToken)
    {
        await using var select = work.Command("""
            SELECT s.pollination_id, s.seed_number, s.fell_at
            FROM dbo.ground_seed AS s WITH (FORCESEEK(ix_ground_seed_garden (gardener_id)))
            JOIN dbo.pollination AS o WITH (FORCESEEK) ON o.pollination_id = s.pollination_id
            WHERE s.gardener_id = @gardener_id AND s.gone_at IS NULL
            ORDER BY s.fell_at DESC, o.plant_id DESC, o.pod_number, s.seed_number;
            """);
        select.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        var ground = new List<GroundSeed>();
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            ground.Add(new GroundSeed(reader.GetInt64(0), reader.GetByte(1), reader.GetDateTimeOffset(2)));
        }

        await reader.DisposeAsync();
        return plot.IsPark ? [.. ground.Concat(await ReadBlownInAsync(work, gardenerId, cancellationToken)).OrderByDescending(seed => seed.FellAt)] : ground;
    }

    // Seeds that lay there for too long become food.
    private async Task<List<SoilPlace>> RotSeedsAsync(
        Work work, Seedlings seedlings, List<GroundSeed> ground, List<SoilPlace> soil, DateTimeOffset day, CancellationToken cancellationToken)
    {
        var rotted = ground.Where(seed => seedlings.HasSeedRotted(seed.FellAt, day)).ToList();
        if (rotted.Count == 0)
        {
            return soil;
        }

        await LeaveGroundAsync(work, rotted, day, cancellationToken);
        ground.RemoveAll(rotted.Contains);
        return [.. SoilDays.RotSeeds(soil, rotted.Count * _world.GardenRules.Seedlings.FoodOfSeed)];
    }

    private static async Task LeaveGroundAsync(Work work, IReadOnlyCollection<GroundSeed> seeds, DateTimeOffset at, CancellationToken cancellationToken)
    {
        await using var update = work.Command("""
            UPDATE s SET gone_at = @at
            FROM OPENJSON(@seeds) WITH (pod bigint, number tinyint, wild bit) AS gone
            JOIN dbo.ground_seed AS s WITH (FORCESEEK) ON s.pollination_id = gone.pod AND s.seed_number = gone.number
            WHERE gone.wild = 0;

            -- One that came up is known by its plant.
            UPDATE w SET gone_at = @at
            FROM OPENJSON(@seeds) WITH (pod bigint, wild bit) AS gone
            JOIN dbo.wild_find AS w WITH (FORCESEEK) ON w.wild_find_id = gone.pod
            WHERE gone.wild = 1 AND NOT EXISTS (SELECT 1 FROM dbo.plant AS p WITH (FORCESEEK) WHERE p.wild_find_id = w.wild_find_id);
            """);
        update.Parameters.Add("@seeds", SqlDbType.NVarChar, -1).Value = JsonSerializer.Serialize(seeds.Select(seed => new { pod = seed.Pod, number = seed.Number, wild = seed.IsWild }));
        Work.AddTime(update, "@at", at);
        await update.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>A seed that lies in the garden.</summary>
    /// <param name="Pod">The pollination it came from, or the row in <c>dbo.wild_find</c> of one that blew into a park.</param>
    /// <param name="Number">Which seed of its pod.</param>
    /// <param name="FellAt">When it fell.</param>
    /// <param name="IsWild">Whether it blew in.</param>
    private sealed record GroundSeed(long Pod, int Number, DateTimeOffset FellAt, bool IsWild = false);
}
