using Microsoft.Data.SqlClient;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// What kind of plant one is, by the founders behind it (docs/spec/phase-3.md, F24). It comes from its parents alone and says
/// nothing about its genes.
/// </summary>
/// <param name="Generation">0 for one from the seed shelf, and otherwise one more than its older parent's.</param>
/// <param name="Seed">The founder whose kind its seed parent is, or null if that was a cross itself.</param>
/// <param name="Pollen">The same for its pollen parent. Both are the same for a plant from the shelf.</param>
public sealed record PlantKind(int Generation, KindName? Seed, KindName? Pollen)
{
    /// <summary>What any cross is called that isn't one of two kinds.</summary>
    public const string Hybrid = "Horanthus hybrid";

    /// <summary>The columns that <see cref="Read"/> takes, for a query with <see cref="JoinsOf"/>.</summary>
    internal static string ColumnsOf(string plant) =>
        $"ISNULL({plant}_pod.generation, 0), {plant}_seed.code, {plant}_seed.name, {plant}_pollen.code, {plant}_pollen.name";

    /// <summary>
    /// Joins what a plant's kind follows from. Not a view, because that would read the plant's table a second time, and could then wait
    /// for plants that other transactions have locked.
    /// </summary>
    /// <param name="plant">What the query calls the plant.</param>
    internal static string JoinsOf(string plant) => $"""
        LEFT JOIN dbo.pollination AS {plant}_pod ON {plant}_pod.pollination_id = {plant}.pollination_id
        LEFT JOIN dbo.founder AS {plant}_own ON {plant}.pollination_id IS NULL AND {plant}_own.genome_id = {plant}.genome_id
        LEFT JOIN dbo.founder AS {plant}_seed ON {plant}_seed.code = ISNULL({plant}_own.code, {plant}_pod.seed_kind_code)
        LEFT JOIN dbo.founder AS {plant}_pollen ON {plant}_pollen.code = ISNULL({plant}_own.code, {plant}_pod.pollen_kind_code)
        """;

    /// <summary>The kind that it is, or null if it is a cross.</summary>
    public KindName? Pure => Seed == Pollen ? Seed : null;

    /// <summary>Its common name, or null for a plant from a genome that is no founder's.</summary>
    public string? Name => Pure is { } pure ? pure.Name
        : Seed is not null && Pollen is not null ? $"{Seed.Name} × {Pollen.Name}"
        : Generation > 0 ? Hybrid
        : null;

    internal static PlantKind Read(SqlDataReader reader, int first)
    {
        return new PlantKind(Convert.ToInt32(reader.GetValue(first), null), KindAt(first + 1), KindAt(first + 3));

        KindName? KindAt(int column) => reader.IsDBNull(column) ? null : new KindName(reader.GetString(column), reader.GetString(column + 1));
    }
}

/// <summary>One of the kinds from the seed shelf.</summary>
/// <param name="Code">The founder's code.</param>
/// <param name="Name">Its common name.</param>
public sealed record KindName(string Code, string Name);

/// <summary>A plant as another one's journal or a seed names it.</summary>
/// <param name="Id">Names it outside the database.</param>
/// <param name="Name">What the gardener calls it, or its kind if they gave it no name.</param>
public sealed record PlantLabel(Guid Id, string? Name);
