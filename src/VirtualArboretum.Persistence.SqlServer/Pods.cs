using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core.Genetics;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>Reads and writes pods and the seeds in them (ADR 0036). Whoever writes has the garden locked.</summary>
/// <remarks>
/// Rows are looked up by index, even while the tables are small. Reading past other plants' rows could wait for a transaction that waits
/// for this one.
/// </remarks>
internal static class Pods
{
    /// <summary>As in F16 and F17. A plant that flowers again bears as many each time (ADR 0037, P1).</summary>
    public const int Most = 4;
    public const int SeedsInEach = 3;

    /// <summary>Every way's code, for comparing with <c>pollination_way</c>.</summary>
    public static IEnumerable<string> Ways => Enum.GetValues<PollinationWay>().Select(ToCode);

    public static string ToCode(PollinationWay way) => way switch
    {
        PollinationWay.ByHand => "by_hand",
        PollinationWay.ByItself => "by_itself",
        PollinationWay.ByInsects => "by_insects",
        _ => throw new ArgumentOutOfRangeException(nameof(way), way, "No code is known for it."),
    };

    public static PollinationWay WayOf(string code) => Enum.GetValues<PollinationWay>().First(way => ToCode(way) == code);

    /// <summary>The pods of one flowering.</summary>
    public static async Task<List<PodSite>> ReadSitesAsync(Work work, long plantId, int flowering, CancellationToken cancellationToken)
    {
        await using var select = work.Command(
            "SELECT branch_key, head_number FROM dbo.pollination WITH (FORCESEEK) WHERE plant_id = @plant_id AND flowering = @flowering AND pod_number IS NOT NULL;");
        select.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
        select.Parameters.Add("@flowering", SqlDbType.SmallInt).Value = (short)flowering;
        var pods = new List<PodSite>();
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            pods.Add(new PodSite(!reader.IsDBNull(0), reader.IsDBNull(1) ? null : reader.GetInt16(1)));
        }

        return pods;
    }

    /// <summary>Records pollen on a flower. It becomes the pod with this number, or nothing if the plant rejects it or it is of another genus.</summary>
    /// <returns>The pollination's row.</returns>
    public static async Task<long> AddAsync(
        Work work, Flower seed, int flowering, Flower pollen, PollinationWay way, DateTimeOffset at, int? podNumber, long podSeed, Guid? requestId,
        CancellationToken cancellationToken)
    {
        // Pollen of another genus makes nothing that would need a name.
        var (kind, cross) = podNumber is null && seed.PlantId != pollen.PlantId ? (null, null) : await Crosses.FindOrAddAsync(work, seed.PlantId, pollen.PlantId, identifiedAt: way == PollinationWay.ByHand ? at : null, cancellationToken);
        await using var insert = work.Command("""
            INSERT dbo.pollination
                (plant_id, branch_key, head_number, pollen_plant_id, pollen_branch_key, way_code, pollinated_at, flowering, pod_number, generation,
                 kind_code, bred_cross_id, random_seed, client_request_id)
            SELECT s.plant_id, @branch_key, @head_number, o.plant_id, @pollen_branch_key, @way, @at, @flowering, @pod_number,
                   GREATEST(s_pod.generation, s_gift.generation, o_pod.generation, o_gift.generation, 0) + 1, @kind_code, @bred_cross_id, @random_seed, @request_id
            FROM dbo.plant AS s
            LEFT JOIN dbo.pollination AS s_pod ON s_pod.pollination_id = s.pollination_id
            LEFT JOIN dbo.seed_gift AS s_gift ON s_gift.seed_gift_id = s.seed_gift_id
            CROSS JOIN dbo.plant AS o
            LEFT JOIN dbo.pollination AS o_pod ON o_pod.pollination_id = o.pollination_id
            LEFT JOIN dbo.seed_gift AS o_gift ON o_gift.seed_gift_id = o.seed_gift_id
            WHERE s.plant_id = @plant_id AND o.plant_id = @pollen_plant_id;

            SELECT CAST(SCOPE_IDENTITY() AS bigint);
            """);
        insert.Parameters.Add("@kind_code", SqlDbType.VarChar, 32).Value = (object?)kind ?? DBNull.Value;
        insert.Parameters.Add("@bred_cross_id", SqlDbType.BigInt).Value = (object?)cross ?? DBNull.Value;
        insert.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = seed.PlantId;
        AddBranch(insert, "@branch_key", seed.Branch);
        insert.Parameters.Add("@head_number", SqlDbType.SmallInt).Value = (object?)(short?)seed.Head ?? DBNull.Value;
        insert.Parameters.Add("@pollen_plant_id", SqlDbType.BigInt).Value = pollen.PlantId;
        AddBranch(insert, "@pollen_branch_key", pollen.Branch);
        insert.Parameters.Add("@way", SqlDbType.VarChar, 32).Value = ToCode(way);
        Work.AddTime(insert, "@at", at);
        insert.Parameters.Add("@flowering", SqlDbType.SmallInt).Value = (short)flowering;
        insert.Parameters.Add("@pod_number", SqlDbType.TinyInt).Value = (object?)(byte?)podNumber ?? DBNull.Value;
        insert.Parameters.Add("@random_seed", SqlDbType.BigInt).Value = podSeed;
        insert.Parameters.Add("@request_id", SqlDbType.UniqueIdentifier).Value = (object?)requestId ?? DBNull.Value;
        return (long)(await insert.ExecuteScalarAsync(cancellationToken))!;
    }

    /// <summary>Records pollen that an insect brought from a wild plant or the living park. It always becomes a pod.</summary>
    public static async Task AddFromOutsideAsync(
        Work work, long gardenerId, Flower seed, int flowering, OutsideFlower pollen, DateTimeOffset at, int podNumber, long podSeed, CancellationToken cancellationToken)
    {
        long? pollenCross = pollen.Cross is { } theirs ? await Crosses.GiveAsync(work, theirs, gardenerId, cancellationToken) : null;
        var (kind, cross) = await Crosses.FindOrAddFromOutsideAsync(work, seed.PlantId, (pollen.Kind, pollenCross), cancellationToken);
        await using var insert = work.Command("""
            INSERT dbo.pollination
                (plant_id, branch_key, head_number, way_code, pollinated_at, flowering, pod_number, generation, kind_code, bred_cross_id, random_seed)
            SELECT s.plant_id, @branch_key, @head_number, @way, @at, @flowering, @pod_number, COALESCE(s_pod.generation, s_gift.generation, 0) + 1, @kind_code, @bred_cross_id, @random_seed
            FROM dbo.plant AS s
            LEFT JOIN dbo.pollination AS s_pod ON s_pod.pollination_id = s.pollination_id
            LEFT JOIN dbo.seed_gift AS s_gift ON s_gift.seed_gift_id = s.seed_gift_id
            WHERE s.plant_id = @plant_id;

            INSERT dbo.outside_pollen (pollination_id, kind_code, bred_cross_id, kind_codes, genome, catalogue_version, region_code, region_name, week_start, plant_number)
            VALUES (SCOPE_IDENTITY(), @pollen_kind, @pollen_cross, @pollen_kinds, @genome, @catalogue_version, @region_code, @region_name, @week, @number);
            """);
        insert.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = seed.PlantId;
        AddBranch(insert, "@branch_key", seed.Branch);
        insert.Parameters.Add("@head_number", SqlDbType.SmallInt).Value = (object?)(short?)seed.Head ?? DBNull.Value;
        insert.Parameters.Add("@way", SqlDbType.VarChar, 32).Value = ToCode(PollinationWay.ByInsects);
        Work.AddTime(insert, "@at", at);
        insert.Parameters.Add("@flowering", SqlDbType.SmallInt).Value = (short)flowering;
        insert.Parameters.Add("@pod_number", SqlDbType.TinyInt).Value = (byte)podNumber;
        insert.Parameters.Add("@kind_code", SqlDbType.VarChar, 32).Value = (object?)kind ?? DBNull.Value;
        insert.Parameters.Add("@bred_cross_id", SqlDbType.BigInt).Value = (object?)cross ?? DBNull.Value;
        insert.Parameters.Add("@random_seed", SqlDbType.BigInt).Value = podSeed;
        insert.Parameters.Add("@pollen_kind", SqlDbType.VarChar, 32).Value = (object?)pollen.Kind ?? DBNull.Value;
        insert.Parameters.Add("@pollen_cross", SqlDbType.BigInt).Value = (object?)pollenCross ?? DBNull.Value;
        insert.Parameters.Add("@pollen_kinds", SqlDbType.NVarChar, 400).Value = pollen.Cross is null ? DBNull.Value : JsonSerializer.Serialize(pollen.Kinds);
        insert.Parameters.Add("@genome", SqlDbType.NVarChar, -1).Value = pollen.Genome.CanonicalText;
        insert.Parameters.Add("@catalogue_version", SqlDbType.Int).Value = pollen.Genome.Catalogue.Version;
        insert.Parameters.Add("@region_code", SqlDbType.Char, 15).Value = pollen.Region.Region.Code;
        insert.Parameters.Add("@region_name", SqlDbType.NVarChar, 100).Value = pollen.Region.Name;
        insert.Parameters.Add("@week", SqlDbType.Date).Value = pollen.Week.ToDateTime(TimeOnly.MinValue);
        insert.Parameters.Add("@number", SqlDbType.SmallInt).Value = (object?)(short?)pollen.Number ?? DBNull.Value;
        await insert.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>The genes that a flower passes on: those of its branch, or else of its plant (F18).</summary>
    public static async Task<Genome> ReadGenomeAsync(Work work, Flower flower, PlantWorld world, CancellationToken cancellationToken)
    {
        await using var select = work.Command("""
            SELECT g.sequence, g.catalogue_version
            FROM dbo.plant AS p
            LEFT JOIN dbo.plant_sport AS s ON s.plant_id = p.plant_id AND s.branch_key = @branch_key
            JOIN dbo.genome AS g ON g.genome_id = IIF(@branch_key IS NULL, p.genome_id, s.genome_id)
            WHERE p.plant_id = @plant_id;
            """);
        select.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = flower.PlantId;
        AddBranch(select, "@branch_key", flower.Branch);
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken)
            ? Genome.Parse(reader.GetString(0), world.GetCatalogue(reader.GetInt32(1)))
            : throw new InvalidOperationException("A flower's genome is missing.");
    }

    /// <summary>Puts seeds of a pod in the drawer. Those that were kept before stay as they are.</summary>
    public static async Task KeepAsync(
        Work work, long pollinationId, IEnumerable<int> numbers, PlantWorld world, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var (seedParent, pollenParent, randomSeed) = await ReadParentsAsync(work, pollinationId, world, cancellationToken);
        foreach (var number in numbers)
        {
            // Two seeds can have the same genes, so looking and adding are one locked step.
            var genome = Inheritance.Cross(seedParent, pollenParent, world.NewestCatalogue, SeedOf(randomSeed, number));
            await using var insert = work.Command("""
                INSERT dbo.genome (hash, format_version, sequence, catalogue_version)
                SELECT @hash, @format_version, @sequence, @catalogue_version
                WHERE NOT EXISTS (SELECT 1 FROM dbo.genome WITH (UPDLOCK, HOLDLOCK) WHERE hash = @hash);

                INSERT dbo.bred_seed (pollination_id, seed_number, genome_id, kept_at)
                SELECT @id, @number, genome_id, @now
                FROM dbo.genome
                WHERE hash = @hash AND NOT EXISTS (SELECT 1 FROM dbo.bred_seed WITH (FORCESEEK) WHERE pollination_id = @id AND seed_number = @number);
                """);
            insert.Parameters.Add("@hash", SqlDbType.Binary, 32).Value = genome.Hash.ToArray();
            insert.Parameters.Add("@format_version", SqlDbType.SmallInt).Value = (short)Genome.FormatVersion;
            insert.Parameters.Add("@sequence", SqlDbType.NVarChar, -1).Value = genome.CanonicalText;
            insert.Parameters.Add("@catalogue_version", SqlDbType.Int).Value = genome.Catalogue.Version;
            insert.Parameters.Add("@id", SqlDbType.BigInt).Value = pollinationId;
            insert.Parameters.Add("@number", SqlDbType.TinyInt).Value = (byte)number;
            Work.AddTime(insert, "@now", now);
            await insert.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    /// <summary>The genes of both parents of a pod's seeds, and its hidden number.</summary>
    public static async Task<(Genome Seed, Genome Pollen, long RandomSeed)> ReadParentsAsync(Work work, long pollinationId, PlantWorld world, CancellationToken cancellationToken)
    {
        Flower seed;
        Flower? pollen;
        Genome? outside;
        long randomSeed;
        await using (var select = work.Command(
            """
            SELECT o.plant_id, o.branch_key, o.pollen_plant_id, o.pollen_branch_key, o.random_seed, x.genome, x.catalogue_version
            FROM dbo.pollination AS o
            LEFT JOIN dbo.outside_pollen AS x WITH (FORCESEEK) ON x.pollination_id = o.pollination_id
            WHERE o.pollination_id = @id AND o.pod_number IS NOT NULL;
            """))
        {
            select.Parameters.Add("@id", SqlDbType.BigInt).Value = pollinationId;
            await using var reader = await select.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                throw new InvalidOperationException("There is no such pod.");
            }

            seed = new Flower(reader.GetInt64(0), Work.TextOrNull(reader, 1));
            pollen = reader.IsDBNull(2) ? null : new Flower(reader.GetInt64(2), Work.TextOrNull(reader, 3));
            outside = reader.IsDBNull(5) ? null : Genome.Parse(reader.GetString(5), world.GetCatalogue(reader.GetInt32(6)));
            randomSeed = reader.GetInt64(4);
        }

        return (await ReadGenomeAsync(work, seed, world, cancellationToken), outside ?? await ReadGenomeAsync(work, pollen!, world, cancellationToken), randomSeed);
    }

    /// <summary>A kept seed becomes a plant. The garden is locked, so nobody else can use the same one.</summary>
    public static async Task UseSeedAsync(Work work, long bredSeedId, long plantId, CancellationToken cancellationToken)
    {
        await using var use = work.Command("UPDATE dbo.bred_seed SET plant_id = @plant_id WHERE bred_seed_id = @bred_seed_id;");
        use.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
        use.Parameters.Add("@bred_seed_id", SqlDbType.BigInt).Value = bredSeedId;
        await use.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>The random seed of one seed in a pod. Neighbouring numbers draw nothing alike (<c>RandomSource</c>).</summary>
    public static long SeedOf(long podSeed, int number) => unchecked(podSeed + number);

    private static void AddBranch(SqlCommand command, string name, string? key) =>
        command.Parameters.Add(name, SqlDbType.VarChar, 32).Value = (object?)key ?? DBNull.Value;
}

/// <summary>How pollen got to a flower.</summary>
public enum PollinationWay
{
    /// <summary>The gardener put it there.</summary>
    ByHand,

    /// <summary>The plant had no pod when its flowers ended, so it used its own.</summary>
    ByItself,

    /// <summary>An insect brought it.</summary>
    ByInsects,
}

/// <summary>A plant in flower outside the garden.</summary>
/// <param name="Region">Where it grows.</param>
/// <param name="Week">The Monday on which its week began.</param>
/// <param name="Number">Which of the week's wild plants it is, or null if it stands in the region's living park.</param>
/// <param name="Kind">The code of its kind, or null if it is a cross.</param>
/// <param name="Cross">The park's row of its cross, or null.</param>
/// <param name="Kinds">The codes of the kinds that the cross goes back to.</param>
/// <param name="Genome">Its genes.</param>
internal sealed record OutsideFlower(RegionParks Region, DateOnly Week, int? Number, string? Kind, long? Cross, IReadOnlyList<string> Kinds, Genome Genome);

/// <summary>Where pollen comes from or goes to: a plant, or the mutated branch on it.</summary>
/// <param name="Head">The flower's number, for one that gets pollen. All of a plant or branch pass on the same genes, so it isn't kept for the giver (T2).</param>
internal sealed record Flower(long PlantId, string? Branch = null, int? Head = null);
