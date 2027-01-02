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
    /// <summary>How many columns <see cref="Read"/> takes.</summary>
    internal const int Columns = 14;

    /// <summary>The columns that <see cref="Read"/> takes, for a query with <see cref="JoinsOf"/>.</summary>
    internal static string ColumnsOf(string plant) => ColumnsOf(plant, $"COALESCE({plant}_pod.generation, {plant}_gift.generation, 0)");

    /// <summary>The same for a query with <see cref="JoinsOfSeeds(string)"/>.</summary>
    internal static string ColumnsOfSeeds(string seeds) => ColumnsOf(seeds, $"{seeds}_pod.generation");

    /// <summary>The same for a query with <see cref="JoinsOfGift"/>.</summary>
    internal static string ColumnsOfGift(string gift) => ColumnsOf(gift, $"{gift}_gift.generation");

    private static string ColumnsOf(string plant, string generation) => $"""
        {generation}, {plant}_kind.code, {plant}_kind.name, {plant}_cross.public_id, {plant}_cross.name,
        COALESCE({plant}_cross.seed_parent_name, {plant}_seed_kind.name, {plant}_seed_cross.name),
        IIF({plant}_cross.identified_at IS NULL, NULL, COALESCE({plant}_cross.pollen_parent_name, {plant}_pollen_kind.name, {plant}_pollen_cross.name)),
        IIF({plant}_cross.identified_at IS NULL, 0, 1), {plant}_variety.public_id, {plant}_variety.name,
        IIF({plant}_cross.origin_id IS NULL, 0, 1), (SELECT a.name FROM dbo.account AS a WITH (FORCESEEK) WHERE a.gardener_id = {plant}_cross.named_by_id),
        IIF({plant}_variety.origin_id IS NULL, 0, 1), (SELECT a.name FROM dbo.account AS a WITH (FORCESEEK) WHERE a.gardener_id = {plant}_variety.named_by_id)
        """;

    /// <summary>
    /// Joins what a plant's kind follows from. Not a view, because that would read the plant's table a second time, and could then wait
    /// for plants that other transactions have locked.
    /// </summary>
    /// <param name="plant">What the query calls the plant.</param>
    internal static string JoinsOf(string plant) => $"""
        LEFT JOIN dbo.pollination AS {plant}_pod ON {plant}_pod.pollination_id = {plant}.pollination_id
        LEFT JOIN dbo.wild_find AS {plant}_find WITH (FORCESEEK) ON {plant}_find.wild_find_id = {plant}.wild_find_id
        LEFT JOIN dbo.seed_gift AS {plant}_gift WITH (FORCESEEK) ON {plant}_gift.seed_gift_id = {plant}.seed_gift_id
        LEFT JOIN dbo.founder AS {plant}_own ON {plant}.pollination_id IS NULL AND {plant}_own.genome_id = {plant}.genome_id
        LEFT JOIN dbo.variety AS {plant}_variety ON {plant}_variety.variety_id = {plant}.variety_id
        {JoinsOfKind(plant, $"COALESCE({plant}_find.kind_code, {plant}_own.code, {plant}_pod.kind_code, {plant}_gift.kind_code)", $"COALESCE({plant}_find.bred_cross_id, {plant}_pod.bred_cross_id, {plant}_gift.bred_cross_id)")}
        """;

    /// <summary>The same for seeds that were given, which the query calls the name with <c>_gift</c> behind it.</summary>
    internal static string JoinsOfGift(string gift) => $"""
        LEFT JOIN dbo.variety AS {gift}_variety ON {gift}_variety.variety_id = {gift}_gift.variety_id
        {JoinsOfKind(gift, $"{gift}_gift.kind_code", $"{gift}_gift.bred_cross_id")}
        """;

    /// <summary>The same for the seeds of a pollination, which the query calls the name with <c>_pod</c> behind it.</summary>
    internal static string JoinsOfSeeds(string seeds) => $"""
        LEFT JOIN dbo.plant AS {seeds}_bearer WITH (FORCESEEK) ON {seeds}_bearer.plant_id = {seeds}_pod.plant_id
        LEFT JOIN dbo.plant AS {seeds}_giver WITH (FORCESEEK) ON {seeds}_giver.plant_id = {seeds}_pod.pollen_plant_id
        LEFT JOIN dbo.variety AS {seeds}_variety ON {seeds}_variety.variety_id = {VarietyOf($"{seeds}_pod", $"{seeds}_bearer", $"{seeds}_giver")}
        {JoinsOfKind(seeds, $"{seeds}_pod.kind_code", $"{seeds}_pod.bred_cross_id")}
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

    /// <summary>The columns that <see cref="ReadOutside"/> takes, for a query with <see cref="JoinOfOutside"/>.</summary>
    internal static string ColumnsOfOutside(string seeds) =>
        $"{seeds}_outside.region_name, {seeds}_outside.kind_code, {seeds}_outside_kind.name, {seeds}_outside_cross.name, {seeds}_outside.plant_number";

    /// <summary>How many those are.</summary>
    internal const int OutsideColumns = 5;

    /// <summary>Joins what is known of pollen from outside the garden to a pollination, which the query calls the name with <c>_pod</c> behind it.</summary>
    internal static string JoinOfOutside(string seeds) => JoinOfOutside(seeds, $"{seeds}_pod");

    /// <summary>The same for a pollination that the query calls something else.</summary>
    internal static string JoinOfOutside(string seeds, string pollination) => $"""
        LEFT JOIN dbo.outside_pollen AS {seeds}_outside WITH (FORCESEEK) ON {seeds}_outside.pollination_id = {pollination}.pollination_id
        LEFT JOIN dbo.founder AS {seeds}_outside_kind ON {seeds}_outside_kind.code = {seeds}_outside.kind_code
        LEFT JOIN dbo.bred_cross AS {seeds}_outside_cross WITH (FORCESEEK) ON {seeds}_outside_cross.bred_cross_id = {seeds}_outside.bred_cross_id
        """;

    /// <summary>Where the pollen for seeds of this kind came from, if from outside. Nothing else is told before the cross is identified (ADR 0049, P3).</summary>
    internal OutsidePollen? ReadOutside(SqlDataReader reader, int first) => OutsidePollen.Read(reader, first, isHidden: Cross is { IsIdentified: false });

    /// <summary>Its name, or null for a plant from a genome that is no founder's.</summary>
    public string? Name => (Pure?.Name ?? Cross?.Name) is { } name && Variety is not null ? $"{name} '{Variety.Name}'" : Pure?.Name ?? Cross?.Name;

    internal static PlantKind Read(SqlDataReader reader, int first) => new(
        Convert.ToInt32(reader.GetValue(first), null),
        reader.IsDBNull(first + 1) ? null : new KindName(reader.GetString(first + 1), reader.GetString(first + 2)),
        reader.IsDBNull(first + 3)
            ? null
            : new CrossName(reader.GetGuid(first + 3), reader.GetString(first + 4), reader.GetString(first + 5), Work.TextOrNull(reader, first + 6),
                reader.GetInt32(first + 7) == 1, reader.GetInt32(first + 10) == 1, Work.TextOrNull(reader, first + 11)),
        reader.IsDBNull(first + 8)
            ? null
            : new VarietyName(reader.GetGuid(first + 8), reader.GetString(first + 9), reader.GetInt32(first + 12) == 1, Work.TextOrNull(reader, first + 13)));

    // Crosses are looked up by index, for the same reason as in Pods.
    private static string JoinsOfKind(string seeds, string kindCode, string crossId) => $"""
        LEFT JOIN dbo.founder AS {seeds}_kind ON {seeds}_kind.code = {kindCode}
        LEFT JOIN dbo.bred_cross AS {seeds}_cross WITH (FORCESEEK) ON {seeds}_cross.bred_cross_id = {crossId}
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
/// <param name="IsGiven">Whether it came with a gift. Then its name stays as it is (ADR 0048, 3A).</param>
/// <param name="NamedBy">Who named it, if it came with a gift, somebody did, and they haven't left.</param>
public sealed record CrossName(Guid Id, string Name, string SeedParent, string? PollenParent, bool IsIdentified, bool IsGiven = false, string? NamedBy = null);

/// <summary>A variety that the gardener named, or that came with a gift.</summary>
/// <param name="Id">Names it outside the database.</param>
/// <param name="Name">What the gardener calls it.</param>
/// <param name="IsGiven">Whether it came with a gift, as for a cross.</param>
/// <param name="NamedBy">Who named it, as for a cross.</param>
public sealed record VarietyName(Guid Id, string Name, bool IsGiven = false, string? NamedBy = null);

/// <summary>One of the kinds from the seed shelf.</summary>
/// <param name="Code">The founder's code.</param>
/// <param name="Name">Its common name.</param>
public sealed record KindName(string Code, string Name);

/// <summary>Pollen that an insect brought from outside the garden (docs/spec/phase-4.md, M33).</summary>
/// <param name="Kind">The kind of the plant that it came from. Null while the cross isn't identified, or if that was a cross itself.</param>
/// <param name="Region">The region where that grew. Null while the cross isn't identified. It tells where the gardener lives, so nobody else may see it.</param>
/// <param name="Cross">What the plant was called that it came from, if that was a cross. Null like the region.</param>
/// <param name="IsFromPark">Whether that grew in the region's living park, and not wild. False while the cross isn't identified.</param>
public sealed record OutsidePollen(KindName? Kind, string? Region, string? Cross = null, bool IsFromPark = false)
{
    /// <summary>What the plant was called that it came from. Null while that is unknown.</summary>
    public string? Name => Kind?.Name ?? Cross;

    /// <summary>Reads the columns of <see cref="PlantKind.ColumnsOfOutside"/>. Null for pollen from the garden itself.</summary>
    internal static OutsidePollen? Read(SqlDataReader reader, int first, bool isHidden) =>
        reader.IsDBNull(first) ? null
        : isHidden ? new OutsidePollen(null, null)
        : new OutsidePollen(
            reader.IsDBNull(first + 1) ? null : new KindName(reader.GetString(first + 1), reader.GetString(first + 2)), reader.GetString(first),
            Work.TextOrNull(reader, first + 3), IsFromPark: reader.IsDBNull(first + 4));
}

/// <summary>A plant as another one's journal or a seed names it.</summary>
/// <param name="Id">Names it outside the database.</param>
/// <param name="Name">What the gardener calls it, or its kind if they gave it no name.</param>
public sealed record PlantLabel(Guid Id, string? Name);
