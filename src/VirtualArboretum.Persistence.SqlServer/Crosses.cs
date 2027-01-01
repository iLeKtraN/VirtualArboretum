using System.Data;
using System.Globalization;
using System.Security.Cryptography;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>Finds what the seeds of two plants are, and makes a new cross if there was none like it (docs/spec/phase-3.md, F24).</summary>
internal static class Crosses
{
    // Any two make a name. None tells of a colour, a hidden trait or one of the seven kinds, because the name is no hint.
    private static readonly string[] First =
    [
        "Quiet", "Distant", "Patient", "Wandering", "Gentle", "Early", "Hidden", "Northern", "Restless", "Humble", "Sudden", "Little",
        "Faithful", "Drifting", "Merry", "Solemn", "Lucky", "Idle", "Southern", "Bold", "Homeward", "Secret", "Curious", "Kindly",
        "Eastern", "Hopeful", "Lonely", "Steady", "Western", "Playful", "Noble", "Dreaming",
    ];

    private static readonly string[] Second =
    [
        "Harbour", "Meadow", "Traveller", "Morning", "Whisper", "Orchard", "Promise", "Valley", "Sparrow", "Letter", "Garden", "Evening",
        "Shepherd", "River", "Melody", "Island", "Stranger", "Cottage", "Voyage", "Feather", "Bridge", "Fable", "Thicket", "Neighbour",
        "Ribbon", "Hollow", "Pilgrim", "Clearing", "Riddle", "Lullaby", "Pathway", "Reunion",
    ];

    /// <summary>
    /// What the seeds of two plants are. Whoever calls has both plants locked, and their garden too if they are two, so that a new cross is
    /// made only once.
    /// </summary>
    /// <param name="work">The transaction.</param>
    /// <param name="seedPlant">The plant that bears them.</param>
    /// <param name="pollenPlant">The plant that the pollen came from.</param>
    /// <param name="identifiedAt">When the gardener made the cross, or null if insects did. A cross made by hand is known to the gardener.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The code of a founder whose kind they are, or else the row of their cross.</returns>
    public static async Task<(string? Kind, long? Cross)> FindOrAddAsync(Work work, long seedPlant, long pollenPlant, DateTimeOffset? identifiedAt, CancellationToken cancellationToken)
    {
        var (gardener, seed) = await ReadAsync(work, seedPlant, cancellationToken);
        var pollen = pollenPlant == seedPlant ? seed : (await ReadAsync(work, pollenPlant, cancellationToken)).Kind;
        if (seed == pollen)
        {
            return seed;
        }

        await using var select = work.Command("""
            SELECT bred_cross_id FROM dbo.bred_cross WITH (FORCESEEK)
            WHERE gardener_id = @gardener_id
              AND ((lower_parent = @seed AND higher_parent = @pollen) OR (lower_parent = @pollen AND higher_parent = @seed));
            """);
        select.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardener;
        select.Parameters.Add("@seed", SqlDbType.VarChar, 32).Value = KeyOf(seed);
        select.Parameters.Add("@pollen", SqlDbType.VarChar, 32).Value = KeyOf(pollen);
        if (await select.ExecuteScalarAsync(cancellationToken) is long known)
        {
            await using var identify = work.Command(
                "UPDATE dbo.bred_cross SET identified_at = @at WHERE bred_cross_id = @id AND identified_at IS NULL AND @at IS NOT NULL;");
            identify.Parameters.Add("@id", SqlDbType.BigInt).Value = known;
            Work.AddTime(identify, "@at", identifiedAt);
            await identify.ExecuteNonQueryAsync(cancellationToken);
            return (null, known);
        }

        await using var insert = work.Command("""
            INSERT dbo.bred_cross (gardener_id, seed_kind_code, seed_cross_id, pollen_kind_code, pollen_cross_id, made_up_name, name, identified_at)
            VALUES (@gardener_id, @seed_kind, @seed_cross, @pollen_kind, @pollen_cross, @name, @name, @identified_at);
            SELECT CAST(SCOPE_IDENTITY() AS bigint);
            """);
        insert.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardener;
        insert.Parameters.Add("@seed_kind", SqlDbType.VarChar, 32).Value = (object?)seed.Kind ?? DBNull.Value;
        insert.Parameters.Add("@seed_cross", SqlDbType.BigInt).Value = (object?)seed.Cross ?? DBNull.Value;
        insert.Parameters.Add("@pollen_kind", SqlDbType.VarChar, 32).Value = (object?)pollen.Kind ?? DBNull.Value;
        insert.Parameters.Add("@pollen_cross", SqlDbType.BigInt).Value = (object?)pollen.Cross ?? DBNull.Value;
        insert.Parameters.Add("@name", SqlDbType.NVarChar, 40).Value = await MakeUpNameAsync(work, gardener, cancellationToken);
        Work.AddTime(insert, "@identified_at", identifiedAt);
        return (null, (long)(await insert.ExecuteScalarAsync(cancellationToken))!);
    }

    /// <summary>Whether another cross of the gardener or a founder has this name, or a cross would get it back.</summary>
    /// <param name="work">The transaction, with the garden locked.</param>
    /// <param name="gardener">Whose crosses.</param>
    /// <param name="name">The name.</param>
    /// <param name="cross">The cross that may have it, if any.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public static async Task<bool> IsTakenAsync(Work work, long gardener, string name, Guid? cross, CancellationToken cancellationToken)
    {
        await using var select = work.Command("""
            SELECT IIF(
                EXISTS (
                    SELECT 1 FROM dbo.bred_cross WITH (FORCESEEK)
                    WHERE gardener_id = @gardener_id AND @name IN (name, made_up_name) AND (@cross IS NULL OR public_id <> @cross))
                OR EXISTS (SELECT 1 FROM dbo.founder WHERE name = @name), 1, 0);
            """);
        select.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardener;
        select.Parameters.Add("@name", SqlDbType.NVarChar, 40).Value = name;
        select.Parameters.Add("@cross", SqlDbType.UniqueIdentifier).Value = (object?)cross ?? DBNull.Value;
        return (int)(await select.ExecuteScalarAsync(cancellationToken))! == 1;
    }

    /// <summary>The made-up names in an order that never ends: every pair of words once, then all again with a number.</summary>
    internal static IEnumerable<string> NamesFrom(int start)
    {
        var pairs = First.Length * Second.Length;
        for (var count = 0; ; count++)
        {
            var pair = (start + count) % pairs;
            var round = count / pairs;

            // Both words change from one name to the next, so that names from neighbouring starts look nothing alike.
            var first = pair % First.Length;
            var name = $"{First[first]} {Second[((pair / First.Length) + first) % Second.Length]}";
            yield return round == 0 ? name : string.Create(CultureInfo.InvariantCulture, $"{name} {round + 1}");
        }
    }

    internal static int Pairs => First.Length * Second.Length;

    private static async Task<string> MakeUpNameAsync(Work work, long gardener, CancellationToken cancellationToken)
    {
        foreach (var name in NamesFrom(RandomNumberGenerator.GetInt32(Pairs)))
        {
            if (!await IsTakenAsync(work, gardener, name, cross: null, cancellationToken))
            {
                return name;
            }
        }

        throw new InvalidOperationException("The names never end.");
    }

    private static async Task<(long Gardener, (string? Kind, long? Cross) Kind)> ReadAsync(Work work, long plant, CancellationToken cancellationToken)
    {
        await using var select = work.Command("""
            SELECT p.gardener_id, COALESCE(w.kind_code, f.code, o.kind_code), o.bred_cross_id
            FROM dbo.plant AS p
            LEFT JOIN dbo.pollination AS o ON o.pollination_id = p.pollination_id
            LEFT JOIN dbo.wild_find AS w WITH (FORCESEEK) ON w.wild_find_id = p.wild_find_id
            LEFT JOIN dbo.founder AS f ON p.pollination_id IS NULL AND f.genome_id = p.genome_id
            WHERE p.plant_id = @plant_id;
            """);
        select.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plant;
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return (reader.GetInt64(0), (Work.TextOrNull(reader, 1), reader.IsDBNull(2) ? null : reader.GetInt64(2)));
    }

    // As in the table's computed columns.
    private static string KeyOf((string? Kind, long? Cross) parent) => parent.Kind ?? string.Create(CultureInfo.InvariantCulture, $"#{parent.Cross}");
}
