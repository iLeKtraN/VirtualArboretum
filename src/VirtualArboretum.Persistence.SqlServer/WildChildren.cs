using System.Data;
using System.Text.Json;
using VirtualArboretum.Plant.Core.Genetics;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// The living park's children among the wild plants of a week (docs/spec/phase-4.md, M41; ADR 0051, J1 to J4). They are settled once, before the week
/// begins, and never change.
/// </summary>
internal static class WildChildren
{
    /// <summary>
    /// What grew from seeds of a region's park in a week. Empty before its first week with children.
    /// </summary>
    /// <exception cref="InvalidOperationException">The park hasn't been brought up to date, so the week isn't settled.</exception>
    public static async Task<IReadOnlyList<WildChild>> ReadAsync(Work work, PlantWorld world, string region, DateOnly week, CancellationToken cancellationToken)
    {
        await using var select = work.Command("""
            SELECT IIF(k.children_from <= @week AND NOT EXISTS (SELECT 1 FROM dbo.park_week AS w WHERE w.region_code = k.region_code AND w.week_start = @week), 1, 0)
            FROM dbo.park AS k WHERE k.region_code = @region;

            SELECT c.kind_code, c.bred_cross_id, x.name, c.kind_codes, c.season_kind_code, c.genome, c.catalogue_version
            FROM dbo.wild_child AS c
            LEFT JOIN dbo.bred_cross AS x WITH (FORCESEEK) ON x.bred_cross_id = c.bred_cross_id
            WHERE c.region_code = @region AND c.week_start = @week
            ORDER BY c.child_number;
            """);
        select.Parameters.Add("@region", SqlDbType.Char, 15).Value = region;
        select.Parameters.Add("@week", SqlDbType.Date).Value = week;
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        if (await reader.ReadAsync(cancellationToken) && reader.GetInt32(0) == 1)
        {
            throw new InvalidOperationException($"The week of {week:yyyy-MM-dd} in region {region} isn't settled. Its living park has to be brought up to date first.");
        }

        await reader.NextResultAsync(cancellationToken);
        var children = new List<WildChild>();
        while (await reader.ReadAsync(cancellationToken))
        {
            children.Add(new WildChild(
                Work.TextOrNull(reader, 0), reader.IsDBNull(1) ? null : reader.GetInt64(1), Work.TextOrNull(reader, 2),
                Work.TextOrNull(reader, 3) is { } kinds ? JsonSerializer.Deserialize<List<string>>(kinds)! : [], reader.GetString(4),
                Genome.Parse(reader.GetString(5), world.GetCatalogue(reader.GetInt32(6)))));
        }

        return children;
    }

    /// <summary>Keeps a week's children. The park is locked, and the week isn't settled yet.</summary>
    public static async Task SettleAsync(
        Work work, string region, DateOnly week, IReadOnlyList<WildChild> children, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using (var settle = work.Command("INSERT dbo.park_week (region_code, week_start, settled_at) VALUES (@region, @week, @now);"))
        {
            settle.Parameters.Add("@region", SqlDbType.Char, 15).Value = region;
            settle.Parameters.Add("@week", SqlDbType.Date).Value = week;
            Work.AddTime(settle, "@now", now);
            await settle.ExecuteNonQueryAsync(cancellationToken);
        }

        foreach (var (index, child) in children.Index())
        {
            await using var insert = work.Command("""
                INSERT dbo.wild_child (region_code, week_start, child_number, kind_code, bred_cross_id, kind_codes, season_kind_code, genome, catalogue_version)
                VALUES (@region, @week, @number, @kind, @cross, @kinds, @season_kind, @genome, @catalogue);
                """);
            insert.Parameters.Add("@region", SqlDbType.Char, 15).Value = region;
            insert.Parameters.Add("@week", SqlDbType.Date).Value = week;
            insert.Parameters.Add("@number", SqlDbType.TinyInt).Value = (byte)(index + 1);
            insert.Parameters.Add("@kind", SqlDbType.VarChar, 32).Value = (object?)child.Kind ?? DBNull.Value;
            insert.Parameters.Add("@cross", SqlDbType.BigInt).Value = (object?)child.Cross ?? DBNull.Value;
            insert.Parameters.Add("@kinds", SqlDbType.NVarChar, 400).Value = child.Cross is null ? DBNull.Value : JsonSerializer.Serialize(child.Kinds);
            insert.Parameters.Add("@season_kind", SqlDbType.VarChar, 32).Value = child.SeasonKind;
            insert.Parameters.Add("@genome", SqlDbType.NVarChar, -1).Value = child.Genome.CanonicalText;
            insert.Parameters.Add("@catalogue", SqlDbType.Int).Value = child.Genome.Catalogue.Version;
            await insert.ExecuteNonQueryAsync(cancellationToken);
        }
    }
}

/// <summary>A wild plant that grew from a seed of the region's living park.</summary>
/// <param name="Kind">The code of its kind, or null if it is a cross.</param>
/// <param name="Cross">The park's row of its cross, or null.</param>
/// <param name="CrossName">What the cross is called.</param>
/// <param name="Kinds">The codes of the kinds that the cross goes back to. Empty if it is none.</param>
/// <param name="SeasonKind">The code of the kind whose seasons it keeps (J4).</param>
/// <param name="Genome">Its genes.</param>
internal sealed record WildChild(string? Kind, long? Cross, string? CrossName, IReadOnlyList<string> Kinds, string SeasonKind, Genome Genome);
