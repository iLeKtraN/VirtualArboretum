using System.Globalization;

namespace VirtualArboretum.Plant.Core.Genetics;

/// <summary>
/// Makes the genes of a seed (phase 3, F17). It gets one of the two alleles of each gene from each parent, chosen for
/// every gene by itself, and now and then one changes on the way (<see cref="SeedMutations"/>).
/// </summary>
/// <remarks>The same parents and random seed always give the same genes.</remarks>
public static class Inheritance
{
    /// <summary>Crosses two genomes, which may be the same one.</summary>
    /// <param name="seedParent">What the flower that bears the pod passes on.</param>
    /// <param name="pollenParent">What the pollen passes on.</param>
    /// <param name="catalogue">The version the seed is written under. The parents may be older.</param>
    /// <param name="seed">The random seed of this one seed.</param>
    /// <exception cref="ArgumentException">The catalogue has no mutation rates, or lacks a gene of a parent.</exception>
    public static Genome Cross(Genome seedParent, Genome pollenParent, GeneCatalogue catalogue, long seed)
    {
        ArgumentNullException.ThrowIfNull(seedParent);
        ArgumentNullException.ThrowIfNull(pollenParent);
        ArgumentNullException.ThrowIfNull(catalogue);
        var rates = catalogue.SeedMutations
            ?? throw new ArgumentException($"Catalogue version {catalogue.Version} has no mutation rates for seeds.", nameof(catalogue));

        var random = new RandomSource(seed);
        return Genome.FromValues(PassOn(seedParent, "seed_parent"), PassOn(pollenParent, "pollen_parent"), catalogue);

        string[] PassOn(Genome parent, string side)
        {
            if (parent.Catalogue.Loci.FirstOrDefault(locus => !catalogue.RetiredLoci.Contains(locus.Code) && !catalogue.Loci.Any(other => other.Code == locus.Code)) is { } lost)
            {
                throw new ArgumentException($"Catalogue version {catalogue.Version} has no {lost.Code}, which version {parent.Catalogue.Version} has.", nameof(catalogue));
            }

            var places = parent.Catalogue.Loci.Select((locus, index) => (locus.Code, index)).ToDictionary(item => item.Code, item => item.index);
            var values = new string[catalogue.Loci.Count];
            for (var i = 0; i < values.Length; i++)
            {
                var locus = catalogue.Loci[i];
                var draw = DrawOf(locus);
                var (first, second) = places.TryGetValue(locus.Code, out var place) ? parent.ValuesAt(place)
                    : locus.FromOlderParents is { } usual ? (usual, usual)
                    : throw new ArgumentException($"Catalogue version {parent.Catalogue.Version} has no {locus.Code}.", nameof(parent));
                var value = random.NextIndex(draw, $"inherit.{side}.allele", 2) == 0 ? first : second;

                // The rates are for a gene of a seed, and it has two of each.
                var chance = locus.MutatesInSeeds ? ChanceOfChange(locus, value, catalogue, rates) / 2 : 0;
                values[i] = random.NextUnit(draw, $"inherit.{side}.mutates") < chance
                    ? Change(locus, value, catalogue, purpose => random.NextUnit(draw, $"inherit.{side}.{purpose}"))
                    : value;
            }

            return values;
        }
    }

    // Each gene has its own draws, by its place and not by how many genes there are, so that a seed in a pod gets the same ones
    // from a version with other genes beside them. The first versions counted from 0 in steps of 1.
    private static int DrawOf(Locus locus) => locus.SortOrder % 10 == 0 ? (locus.SortOrder / 10) - 1 : 1_000_000 + locus.SortOrder;

    private static double ChanceOfChange(Locus locus, string value, GeneCatalogue catalogue, SeedMutations rates) => locus switch
    {
        { Role: LocusRole.Parameter } or ContinuousLocus => rates.Nudge,
        { Role: LocusRole.Ordinary } => rates.NewForm,
        DiscreteLocus dormant when !dormant.GetAllele(value).IsSilent => 0, // awake, and it stays so
        DiscreteLocus dormant when dormant.GetAllele(value).IsPrimed => rates.SecondStep,
        DiscreteLocus dormant when dormant.Alleles.Any(allele => allele.IsPrimed) => rates.FirstStep,
        _ => rates.ActivationShared * WaysToWake(locus, catalogue).Sum(way => way.Weight) / catalogue.Traits.Where(IsOneStep).Sum(trait => trait.Weight),
    };

    private static string Change(Locus locus, string value, GeneCatalogue catalogue, Func<string, double> draw)
    {
        switch (locus)
        {
            case ContinuousLocus number:
                // The sum of three draws from 0 to 1 has a mean of 1.5 and a standard deviation of 0.5.
                var deviations = ((draw("nudge_1") + draw("nudge_2") + draw("nudge_3")) * 2) - 3;
                var before = decimal.Parse(value, CultureInfo.InvariantCulture);
                var nudged = before + (Math.Max(number.MutationSpread, number.MutationSpreadShare * before) * (decimal)deviations);
                return Math.Clamp(Math.Round(nudged, number.Decimals, MidpointRounding.AwayFromZero), number.Minimum, number.Maximum)
                    .ToString($"F{number.Decimals}", CultureInfo.InvariantCulture);

            case DiscreteLocus { Role: LocusRole.Latent } dormant:
                var primed = dormant.Alleles.FirstOrDefault(allele => allele.IsPrimed);
                return primed is null ? Pick(WaysToWake(locus, catalogue), draw("change"))
                    : value == primed.Symbol ? dormant.Alleles.First(allele => !allele.IsSilent).Symbol
                    : primed.Symbol;

            case DiscreteLocus discrete:
                return Pick([.. discrete.Alleles.Where(allele => allele.Symbol != value).Select(allele => (allele.Symbol, 1.0))], draw("change"));

            default:
                throw new NotSupportedException($"Unknown kind of locus {locus}.");
        }
    }

    private static bool IsOneStep(Trait trait) => trait.Mechanism == TraitMechanism.SingleActivation;

    // Mimicry has three.
    private static List<(string Symbol, double Weight)> WaysToWake(Locus locus, GeneCatalogue catalogue) =>
        [.. from trait in catalogue.Traits
            where IsOneStep(trait)
            from requirement in trait.Requirements.OfType<AlleleRequirement>()
            where requirement.LocusCode == locus.Code
            select (requirement.Symbol, trait.Weight)];

    private static string Pick(List<(string Symbol, double Weight)> options, double unit)
    {
        var left = unit * options.Sum(option => option.Weight);
        foreach (var (symbol, weight) in options)
        {
            left -= weight;
            if (left < 0)
            {
                return symbol;
            }
        }

        return options[^1].Symbol; // rounding only
    }
}
