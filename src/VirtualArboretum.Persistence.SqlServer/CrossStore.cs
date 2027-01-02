using System.Data;
using System.Text.Json;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>The gardener's crosses and what they are called (docs/spec/phase-3.md, F24).</summary>
public sealed class CrossStore
{
    private readonly string _connectionString;

    /// <summary>Uses a database that has every migration applied.</summary>
    public CrossStore(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
    }

    /// <summary>
    /// The cross that a pollination by hand made known to the gardener, or null if they knew it, or none came of it. One that only insects had
    /// made before counts as new.
    /// </summary>
    /// <param name="plantId">The plant that got the pollen.</param>
    /// <param name="requestId">The request, as it was given to <see cref="PlantStore.PollinateAsync"/>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<CrossName?> FindNewAsync(Guid plantId, Guid requestId, CancellationToken cancellationToken = default) => (await Work.ReadAsync(
        _connectionString,
        $"""
        SELECT {PlantKind.ColumnsOfSeeds("new")}
        FROM dbo.plant AS p
        JOIN dbo.pollination AS new_pod ON new_pod.plant_id = p.plant_id AND new_pod.client_request_id = @request_id
        {PlantKind.JoinsOfSeeds("new")}
        WHERE p.public_id = @plant_id
          AND new_cross.identified_at = new_pod.pollinated_at
          -- Two at the same moment: the first one made it known.
          AND NOT EXISTS (
              SELECT 1 FROM dbo.pollination AS o
              WHERE o.bred_cross_id = new_pod.bred_cross_id AND o.pollinated_at = new_pod.pollinated_at AND o.way_code = 'by_hand'
                  AND o.pollination_id < new_pod.pollination_id);
        """,
        reader => PlantKind.Read(reader, 0).Cross,
        cancellationToken,
        ("@plant_id", plantId),
        ("@request_id", requestId))).FirstOrDefault();

    /// <summary>Whether the gardener has neither grown nor found a plant of this kind, nor looked at one (M33).</summary>
    internal static string IsUnknownKind(string code) => $"""
        (NOT EXISTS (SELECT 1 FROM dbo.seen_kind AS s WHERE s.gardener_id = @gardener_id AND s.kind_code = {code})
         AND NOT EXISTS (SELECT 1 FROM dbo.wild_find AS w WHERE w.gardener_id = @gardener_id AND w.kind_code = {code})
         AND NOT EXISTS (
             SELECT 1 FROM dbo.plant AS own {PlantStore.OfGardener}
             LEFT JOIN dbo.founder AS f ON own.pollination_id IS NULL AND f.genome_id = own.genome_id
             LEFT JOIN dbo.pollination AS own_pod ON own_pod.pollination_id = own.pollination_id
             LEFT JOIN dbo.seed_gift AS t WITH (FORCESEEK) ON t.seed_gift_id = own.seed_gift_id
             WHERE own.gardener_id = @gardener_id AND {code} IN (f.code, own_pod.kind_code, t.kind_code)))
        """;

    /// <summary>
    /// Identifies the cross that a plant in the garden is (F24). The plant has to be in flower, which the caller knows. Null if there is
    /// nothing to identify, or if an insect brought the pollen from a kind that the gardener doesn't know, or from a cross of one (docs/spec/phase-4.md, M33).
    /// </summary>
    public async Task<(CrossName? Cross, bool IsKindUnknown)> IdentifyAsync(long gardenerId, Guid plantId, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var isUnknown = await Work.ReadAsync(
            _connectionString,
            $"""
            SELECT TOP (1) 1
            FROM dbo.plant AS p
            JOIN dbo.pollination AS o ON o.pollination_id = p.pollination_id
            JOIN dbo.bred_cross AS c ON c.bred_cross_id = o.bred_cross_id
            JOIN dbo.outside_pollen AS x WITH (FORCESEEK) ON x.pollination_id = o.pollination_id
            CROSS APPLY (SELECT x.kind_code WHERE x.kind_code IS NOT NULL UNION ALL SELECT CAST(k.value AS varchar(32)) FROM OPENJSON(x.kind_codes) AS k) AS of_it (kind_code)
            WHERE p.public_id = @plant_id AND p.gardener_id = @gardener_id AND c.identified_at IS NULL AND {IsUnknownKind("of_it.kind_code")};
            """,
            reader => reader.GetInt32(0),
            cancellationToken,
            ("@plant_id", plantId),
            ("@gardener_id", gardenerId));
        if (isUnknown.Count > 0)
        {
            return (null, true);
        }

        var identified = await Work.ReadAsync(
            _connectionString,
            """
            UPDATE c
            SET identified_at = @now
            OUTPUT inserted.bred_cross_id
            FROM dbo.plant AS p
            LEFT JOIN dbo.pollination AS o ON o.pollination_id = p.pollination_id
            LEFT JOIN dbo.seed_gift AS t ON t.seed_gift_id = p.seed_gift_id
            LEFT JOIN dbo.wild_find AS w WITH (FORCESEEK) ON w.wild_find_id = p.wild_find_id
            JOIN dbo.bred_cross AS c ON c.bred_cross_id = COALESCE(o.bred_cross_id, t.bred_cross_id, w.bred_cross_id)
            WHERE p.public_id = @plant_id AND p.gardener_id = @gardener_id AND p.place_code IS NOT NULL AND c.identified_at IS NULL;
            """,
            reader => reader.GetInt64(0),
            cancellationToken,
            ("@now", now),
            ("@plant_id", plantId),
            ("@gardener_id", gardenerId));
        return (identified.Count == 0 ? null : (await Work.ReadAsync(
            _connectionString,
            $"SELECT {PlantKind.ColumnsOf("p")} FROM dbo.plant AS p {PlantKind.JoinsOf("p")} WHERE p.public_id = @plant_id;",
            reader => PlantKind.Read(reader, 0).Cross,
            cancellationToken,
            ("@plant_id", plantId)))[0], false);
    }

    /// <summary>Notes that the gardener has looked at plants of these kinds, in the wild or in somebody's garden. Codes of no kind are passed over.</summary>
    public async Task SeeKindsAsync(long gardenerId, IEnumerable<string> kinds, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var insert = work.Command("""
            INSERT dbo.seen_kind (gardener_id, kind_code)
            SELECT @gardener_id, f.code FROM dbo.founder AS f
            WHERE f.code IN (SELECT value FROM OPENJSON(@kinds))
                AND NOT EXISTS (SELECT 1 FROM dbo.seen_kind AS s WITH (UPDLOCK, HOLDLOCK) WHERE s.gardener_id = @gardener_id AND s.kind_code = f.code);
            """);
        insert.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        insert.Parameters.Add("@kinds", SqlDbType.NVarChar, -1).Value = JsonSerializer.Serialize(kinds);
        await insert.ExecuteNonQueryAsync(cancellationToken);
        await work.CommitAsync(cancellationToken);
    }

    /// <summary>Gives a cross that the gardener has identified a name, at any time.</summary>
    /// <param name="gardenerId">Whose cross.</param>
    /// <param name="crossId">Which.</param>
    /// <param name="name">Its name, or null to give it back its made-up one.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<NamingOutcome> RenameAsync(long gardenerId, Guid crossId, string? name, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using (var garden = work.Command("SELECT gardener_id FROM dbo.gardener WITH (UPDLOCK, ROWLOCK) WHERE gardener_id = @gardener_id;"))
        {
            garden.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
            await garden.ExecuteScalarAsync(cancellationToken);
        }

        if (name is not null && await Crosses.IsTakenAsync(work, gardenerId, name, crossId, cancellationToken))
        {
            return NamingOutcome.NameIsTaken;
        }

        await using var update = work.Command("""
            UPDATE dbo.bred_cross SET name = ISNULL(@name, made_up_name)
            WHERE public_id = @public_id AND gardener_id = @gardener_id AND identified_at IS NOT NULL AND origin_id IS NULL;
            """);
        update.Parameters.Add("@name", SqlDbType.NVarChar, 40).Value = (object?)name ?? DBNull.Value;
        update.Parameters.Add("@public_id", SqlDbType.UniqueIdentifier).Value = crossId;
        update.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        var isFound = await update.ExecuteNonQueryAsync(cancellationToken) == 1;
        if (!isFound && await IsGivenAsync(work, gardenerId, crossId, cancellationToken))
        {
            return NamingOutcome.CameWithAGift;
        }

        await work.CommitAsync(cancellationToken);
        return isFound ? NamingOutcome.Named : NamingOutcome.NoSuchCross;
    }

    private static async Task<bool> IsGivenAsync(Work work, long gardenerId, Guid crossId, CancellationToken cancellationToken)
    {
        await using var find = work.Command("SELECT 1 FROM dbo.bred_cross WHERE public_id = @public_id AND gardener_id = @gardener_id AND origin_id IS NOT NULL;");
        find.Parameters.Add("@public_id", SqlDbType.UniqueIdentifier).Value = crossId;
        find.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        return await find.ExecuteScalarAsync(cancellationToken) is not null;
    }
}

/// <summary>Whether a cross got its name, and why not.</summary>
public enum NamingOutcome
{
    /// <summary>It has the name.</summary>
    Named,

    /// <summary>Another cross or one of the kinds is called that.</summary>
    NameIsTaken,

    /// <summary>The gardener has no such cross, or hasn't identified it.</summary>
    NoSuchCross,

    /// <summary>It came with a gift, and keeps the name that it came with (ADR 0048, 3A).</summary>
    CameWithAGift,

    /// <summary>The keeper took off the name that it had in a living park, and it keeps its made-up one (ADR 0053, K6).</summary>
    WasTakenOff,
}
