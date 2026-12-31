using System.Globalization;

namespace VirtualArboretum.Plant.Core.Genetics;

/// <summary>
/// What a genome expresses: the dominant allele at each discrete locus, the mean at each continuous one
/// (ADR 0007), and the traits that follow. Triggers such as night or stress decide when a carried trait shows,
/// and are not part of this.
/// </summary>
public sealed class Phenotype
{
    private readonly Dictionary<string, Allele> _alleles = [];
    private readonly Dictionary<string, decimal> _values = [];
    private readonly HashSet<string> _traitCodes;

    private Phenotype(Genome genome)
    {
        var catalogue = genome.Catalogue;
        for (var i = 0; i < catalogue.Loci.Count; i++)
        {
            var (seed, pollen) = genome.ValuesAt(i);
            switch (catalogue.Loci[i])
            {
                case DiscreteLocus discrete:
                    var (first, second) = (discrete.GetAllele(seed), discrete.GetAllele(pollen));
                    _alleles[discrete.Code] = first.DominanceRank <= second.DominanceRank ? first : second;
                    break;

                case ContinuousLocus continuous:
                    // Both values are in range, so the mean is too.
                    _values[continuous.Code] = (ParseValue(seed) + ParseValue(pollen)) / 2;
                    break;
            }
        }

        Traits = [.. catalogue.Traits.Where(trait => trait.Requirements.All(IsMet))];
        _traitCodes = [.. Traits.Select(trait => trait.Code)];
    }

    /// <summary>Every trait the genome carries in full, whatever phase builds its effect.</summary>
    public IReadOnlyList<Trait> Traits { get; }

    /// <summary>Works out what a genome expresses.</summary>
    public static Phenotype Express(Genome genome)
    {
        ArgumentNullException.ThrowIfNull(genome);
        return new Phenotype(genome);
    }

    /// <summary>The expressed allele of a discrete locus.</summary>
    public Allele GetAllele(string locusCode) =>
        _alleles.TryGetValue(locusCode, out var allele)
            ? allele
            : throw new KeyNotFoundException($"{locusCode} is not a discrete locus of this genome.");

    /// <summary>The expressed value of a continuous locus.</summary>
    public decimal GetValue(string locusCode) =>
        _values.TryGetValue(locusCode, out var value)
            ? value
            : throw new KeyNotFoundException($"{locusCode} is not a continuous locus of this genome.");

    /// <summary>The expressed value of a continuous locus, or null if the genome is from before that gene.</summary>
    internal decimal? FindValue(string locusCode) => _values.TryGetValue(locusCode, out var value) ? value : null;

    /// <summary>The allele that shows at a discrete locus, or null if the genome is from before that gene.</summary>
    internal Allele? FindAllele(string locusCode) => _alleles.GetValueOrDefault(locusCode);

    /// <summary>The growth form that genomes had before the plant language (ADR 0039), or null.</summary>
    internal string? GrowthForm => _alleles.TryGetValue("GF", out var allele) ? allele.Symbol : null;

    // Every plant from before the gene belongs to the first genus, Horanthus.
    private string PollenGroup => _alleles.TryGetValue("KIN", out var allele) ? allele.Symbol : "Ho";

    /// <summary>Whether its own pollen can give it a pod (ADR 0036, Decision 4). Version 1 has no gene for it, and accepts it.</summary>
    public bool AcceptsOwnPollen => !_alleles.TryGetValue("SLF", out var allele) || allele.Symbol != "r";

    /// <summary>Whether the pollen of one can give the other a pod: only within a genus, which is a gene of its own (ADR 0039, Decision 5).</summary>
    public bool CanCrossWith(Phenotype other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return PollenGroup == other.PollenGroup;
    }

    /// <summary>Whether the genome carries this trait in full.</summary>
    public bool HasTrait(string traitCode) => _traitCodes.Contains(traitCode);

    private bool IsMet(TraitRequirement requirement) => requirement switch
    {
        AlleleRequirement allele => GetAllele(allele.LocusCode).Symbol == allele.Symbol,
        ValueRequirement limits => GetValue(limits.LocusCode) is var value
            && value >= (limits.Minimum ?? value)
            && value <= (limits.Maximum ?? value),
        _ => throw new NotSupportedException($"Unknown requirement {requirement}."),
    };

    private static decimal ParseValue(string value) => decimal.Parse(value, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
}
