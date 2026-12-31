using System.Globalization;

namespace VirtualArboretum.Plant.Core.Genetics;

/// <summary>One gene in a catalogue version.</summary>
public abstract record Locus(string Code, string Name)
{
    /// <summary>Its place among all genes there ever were, in steps of 10. It stays the same in every version.</summary>
    public required int SortOrder { get; init; }

    /// <summary>What the locus is for.</summary>
    public required LocusRole Role { get; init; }

    /// <summary>Whether a sport can change it (ADR 0007, Decision 8).</summary>
    public required bool IsSomatic { get; init; }

    /// <summary>Whether it can change on its way into a seed.</summary>
    public bool MutatesInSeeds { get; init; } = true;

    /// <summary>What a parent passes on that was written under a version without this gene. Null for a gene every version has.</summary>
    public string? FromOlderParents { get; init; }

    /// <summary>Explains why a genome value is not a canonical value of this locus, or returns null if it is.</summary>
    internal abstract string? FindProblem(string value);
}

/// <summary>What a locus is for (ADR 0013).</summary>
public enum LocusRole
{
    /// <summary>Always at work.</summary>
    Ordinary,

    /// <summary>Holds a dormant trait.</summary>
    Latent,

    /// <summary>Tunes a latent locus, and shows nothing while that is silent.</summary>
    Parameter,
}

/// <summary>One variant of a discrete locus.</summary>
/// <param name="DominanceRank">The lower rank is dominant.</param>
/// <param name="IsSilent">Expresses nothing (ADR 0003).</param>
/// <param name="IsPrimed">The silent first of two steps to a dormant trait (ADR 0009).</param>
public sealed record Allele(string Symbol, string Name, int DominanceRank, bool IsSilent, bool IsPrimed = false);

/// <summary>A locus with named alleles and complete dominance (ADR 0007).</summary>
public sealed record DiscreteLocus(string Code, string Name, IReadOnlyList<Allele> Alleles) : Locus(Code, Name)
{
    /// <summary>The allele with this symbol. Case matters.</summary>
    public Allele GetAllele(string symbol) =>
        FindAllele(symbol) ?? throw new KeyNotFoundException($"{symbol} is not an allele of {Code}.");

    internal Allele? FindAllele(string symbol) => Alleles.FirstOrDefault(allele => allele.Symbol == symbol);

    internal override string? FindProblem(string value) =>
        FindAllele(value) is null ? $"{Code}={value} is not an allele of {Code}" : null;
}

/// <summary>A locus with a number in a range, written with a fixed count of decimals (ADR 0014).</summary>
public sealed record ContinuousLocus(string Code, string Name, decimal Minimum, decimal Maximum, int Decimals) : Locus(Code, Name)
{
    /// <summary>The standard deviation of a nudge.</summary>
    public required decimal MutationSpread { get; init; }

    /// <summary>The same as a share of the value, for a gene whose values lie far apart. The larger of the two counts.</summary>
    public decimal MutationSpreadShare { get; init; }

    internal override string? FindProblem(string value)
    {
        if (!decimal.TryParse(value, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
            || (number == 0 && value[0] == '-')
            || number.ToString($"F{Decimals}", CultureInfo.InvariantCulture) != value)
        {
            return $"{Code}={value} is not written with {Decimals} decimal place(s)";
        }

        return number < Minimum || number > Maximum ? $"{Code}={value} is outside its range" : null;
    }
}
