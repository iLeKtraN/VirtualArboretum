using Microsoft.Data.SqlClient;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// What kind of plant one is: a founder's, or a cross (docs/spec/phase-3.md, F24). It comes from its parents alone and says nothing about
/// its genes.
/// </summary>
/// <param name="Generation">0 for one from the seed shelf or the wild, and otherwise one more than its older parent's.</param>
/// <param name="Pure">The founder whose kind it is, or null if it is a cross.</param>
/// <param name="Cross">The cross that it is, or null.</param>
/// <param name="Variety">The variety within that, or null (F27).</param>
public sealed record PlantKind(int Generation, KindName? Pure, CrossName? Cross, VarietyName? Variety = null)
{
    /// <summary>The columns that <see cref="Read"/> takes, for a query with <see cref="JoinsOf"/>.</summary>
    internal static string ColumnsOf(string plant) => $"""
        ISNULL({plant}_pod.generation, 0), {plant}_kind.code, {plant}_kind.name, {plant}_cross.public_id, {plant}_cross.name,
        ISNULL({plant}_seed_kind.name, {plant}_seed_cross.name),
        IIF({plant}_cross.identified_at IS NULL, NULL, ISNULL({plant}_pollen_kind.name, {plant}_pollen_cross.name)),
        IIF({plant}_cross.identified_at IS NULL, 0, 1), {plant}_variety.public_id, {plant}_variety.name
        """;

    /// <summary>
    /// Joins what a plant's kind follows from. Not a view, because that would read the plant's table a second time, and could then wait
    /// for plants that other transactions have locked.
    /// </summary>
    /// <param name="plant">What the query calls the plant.</param>
    internal static string JoinsOf(string plant) => $"""
        LEFT JOIN dbo.pollination AS {plant}_pod ON {plant}_pod.pollination_id = {plant}.pollination_id
        LEFT JOIN dbo.wild_find AS {plant}_find WITH (FORCESEEK) ON {plant}_find.wild_find_id = {plant}.wild_find_id
        LEFT JOIN dbo.founder AS {plant}_own ON {plant}.pollination_id IS NULL AND {plant}_own.genome_id = {plant}.genome_id
        LEFT JOIN dbo.variety AS {plant}_variety ON {plant}_variety.variety_id = {plant}.variety_id
        {JoinsOfSeeds(plant, $"COALESCE({plant}_find.kind_code, {plant}_own.code, {plant}_pod.kind_code)")}
        """;

    /// <summary>The same for the seeds of a pollination, which the query calls the name with <c>_pod</c> behind it.</summary>
    internal static string JoinsOfSeeds(string seeds) => $"""
        LEFT JOIN dbo.plant AS {seeds}_bearer WITH (FORCESEEK) ON {seeds}_bearer.plant_id = {seeds}_pod.plant_id
        LEFT JOIN dbo.plant AS {seeds}_giver WITH (FORCESEEK) ON {seeds}_giver.plant_id = {seeds}_pod.pollen_plant_id
        LEFT JOIN dbo.variety AS {seeds}_variety ON {seeds}_variety.variety_id = {VarietyOf($"{seeds}_pod", $"{seeds}_bearer", $"{seeds}_giver")}
        {JoinsOfSeeds(seeds, $"{seeds}_pod.kind_code")}
        """;

    /// <summary>
    /// The variety of the seeds of a pollination: that of both its parents, if they are of the same one. The flowers of a mutated branch are
    /// something else.
    /// </summary>
    internal static string VarietyOf(string pollination, string bearer, string giver) =>
        $"IIF({bearer}.variety_id = {giver}.variety_id AND {pollination}.branch_key IS NULL AND {pollination}.pollen_branch_key IS NULL, {bearer}.variety_id, NULL)";

    /// <summary>
    /// Whether the gardener doesn't know yet where the pollen came from: insects brought it from another plant, and the cross isn't identified.
    /// </summary>
    internal bool HidesPollenOf(Guid pollenPlant, Guid seedPlant) => Cross is { IsIdentified: false } && pollenPlant != seedPlant;

    /// <summary>Its name, or null for a plant from a genome that is no founder's.</summary>
    public string? Name => (Pure?.Name ?? Cross?.Name) is { } name && Variety is not null ? $"{name} '{Variety.Name}'" : Pure?.Name ?? Cross?.Name;

    internal static PlantKind Read(SqlDataReader reader, int first) => new(
        Convert.ToInt32(reader.GetValue(first), null),
        reader.IsDBNull(first + 1) ? null : new KindName(reader.GetString(first + 1), reader.GetString(first + 2)),
        reader.IsDBNull(first + 3)
            ? null
            : new CrossName(reader.GetGuid(first + 3), reader.GetString(first + 4), reader.GetString(first + 5), Work.TextOrNull(reader, first + 6),
                reader.GetInt32(first + 7) == 1),
        reader.IsDBNull(first + 8) ? null : new VarietyName(reader.GetGuid(first + 8), reader.GetString(first + 9)));

    // Crosses are looked up by index, for the same reason as in Pods.
    private static string JoinsOfSeeds(string seeds, string kindCode) => $"""
        LEFT JOIN dbo.founder AS {seeds}_kind ON {seeds}_kind.code = {kindCode}
        LEFT JOIN dbo.bred_cross AS {seeds}_cross WITH (FORCESEEK) ON {seeds}_cross.bred_cross_id = {seeds}_pod.bred_cross_id
        LEFT JOIN dbo.founder AS {seeds}_seed_kind ON {seeds}_seed_kind.code = {seeds}_cross.seed_kind_code
        LEFT JOIN dbo.bred_cross AS {seeds}_seed_cross WITH (FORCESEEK) ON {seeds}_seed_cross.bred_cross_id = {seeds}_cross.seed_cross_id
        LEFT JOIN dbo.founder AS {seeds}_pollen_kind ON {seeds}_pollen_kind.code = {seeds}_cross.pollen_kind_code
        LEFT JOIN dbo.bred_cross AS {seeds}_pollen_cross WITH (FORCESEEK) ON {seeds}_pollen_cross.bred_cross_id = {seeds}_cross.pollen_cross_id
        """;
}

/// <summary>A cross as it is called now.</summary>
/// <param name="Id">Names it outside the database.</param>
/// <param name="Name">What the gardener calls it, or a made-up name.</param>
/// <param name="SeedParent">The kind or cross that bore its first seeds.</param>
/// <param name="PollenParent">The kind or cross that the pollen came from then. Null until the cross is identified (ADR 0036, B19).</param>
/// <param name="IsIdentified">Whether the gardener made or identified it. Otherwise only insects did, and it can't be named yet.</param>
public sealed record CrossName(Guid Id, string Name, string SeedParent, string? PollenParent, bool IsIdentified);

/// <summary>A variety that the gardener named.</summary>
/// <param name="Id">Names it outside the database.</param>
/// <param name="Name">What the gardener calls it.</param>
public sealed record VarietyName(Guid Id, string Name);

/// <summary>One of the kinds from the seed shelf.</summary>
/// <param name="Code">The founder's code.</param>
/// <param name="Name">Its common name.</param>
public sealed record KindName(string Code, string Name);

/// <summary>A plant as another one's journal or a seed names it.</summary>
/// <param name="Id">Names it outside the database.</param>
/// <param name="Name">What the gardener calls it, or its kind if they gave it no name.</param>
public sealed record PlantLabel(Guid Id, string? Name);
