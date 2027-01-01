using System.Text.Json.Serialization;

namespace VirtualArboretum.Plant.Core.Life;

/// <summary>
/// The genes of a plant that show and how far it has grown, from which the page builds it (contract/plant-language.md, section 1).
/// Like the looks, it must never hold a gene that hasn't shown.
/// </summary>
public sealed record PlantDna
{
    /// <summary>The version of the plant language that this is written in.</summary>
    public int Language { get; } = 1;

    /// <summary>
    /// Every gene of the language that shows, by its code: a number, a word, or true for a trait without a strength. Null is not
    /// seen yet. The same genes are always there.
    /// </summary>
    public required IReadOnlyDictionary<string, object?> Genes { get; init; }

    /// <summary>How far the plant is now.</summary>
    public required DnaState State { get; init; }

    /// <summary>The mutated branch, or null if there never was one.</summary>
    public required DnaBranch? Branch { get; init; }

    /// <summary>Whether it ever had a bud. Until then nobody can know the flowers of a bred plant.</summary>
    [JsonIgnore]
    public bool HasBudded { get; init; }

    /// <summary>The same with no more of its flowers than their buds tell: where they are, and how large.</summary>
    internal PlantDna WithBudsOnly() => this with
    {
        Genes = ShownGenes.WithPodsOnly(Genes),
        Branch = Branch is { Genes: { } genes } ? Branch with { Genes = ShownGenes.WithPodsOnly(genes) } : Branch,
    };

    /// <summary>The same without what only its flowers tell.</summary>
    public PlantDna WithoutFlowers() => this with
    {
        Genes = ShownGenes.WithoutFlowers(Genes),
        Branch = Branch is { Genes: { } genes } ? Branch with { Genes = ShownGenes.WithoutFlowers(genes) } : Branch,
    };
}

/// <summary>How far a plant has grown. All growth, care and loss is in it.</summary>
/// <param name="HeightCm">Height above the soil.</param>
/// <param name="Nodes">Nodes on the first stem. They never go down.</param>
/// <param name="Stems">Stems from the ground. 3.3 is three and a fourth that is 30% grown.</param>
/// <param name="BranchesFrom">The first node that can bear a side shoot, or null until the plant has grown past it.</param>
/// <param name="FloweringStems">How many full-grown stems it had when the first buds of this flowering formed. Null while there is no head.</param>
/// <param name="LeafSize">0 to 1: how far the leaves are out after a rest.</param>
/// <param name="LeavesFallen">0 to 1: the share of its leaves lost to season, age and rest.</param>
/// <param name="Droop">0 is upright and 1 is hanging down.</param>
public sealed record DnaState(
    double HeightCm, double Nodes, double Stems, int? BranchesFrom, int? FloweringStems, double LeafSize, double LeavesFallen, double Droop);

/// <summary>The branch that mutated.</summary>
/// <param name="Path">Where it stands. It never changes.</param>
/// <param name="Size">0 to 1, where 1 is a full-grown side shoot.</param>
/// <param name="Genes">All genes that show, as they are on it, or null once it is cut and only a stub is left.</param>
public sealed record DnaBranch(string Path, double Size, IReadOnlyDictionary<string, object?>? Genes);
