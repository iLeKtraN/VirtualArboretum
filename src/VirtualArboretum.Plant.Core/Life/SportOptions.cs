using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Rules;

namespace VirtualArboretum.Plant.Core.Life;

/// <summary>The one branch of a plant that mutates (ADR 0021).</summary>
/// <param name="LocusCode">What changed.</param>
/// <param name="AgeSeconds">The biological age it appears at.</param>
internal sealed record Sport(string LocusCode, Genome Genome, long AgeSeconds)
{
    /// <summary>A plant has at most one sport, so one key is enough.</summary>
    public const string BranchKey = "sport-1";

    public Phenotype Phenotype { get; } = Phenotype.Express(Genome);
}

/// <summary>
/// Every sport a genome can have. A sport always shows: it changes how the branch looks, completes a hidden trait, or
/// switches on a dormant one. Changes nobody could see are left out (ADR 0021, Decision 1).
/// </summary>
internal sealed class SportOptions
{
    private const int CurrentPhase = 1;

    // Changes to flowers wait for the first flower (ADR 0021, T1).
    private static readonly HashSet<string> FlowerLoci = ["FLC", "FLD", "MIM", "NFR"];

    private readonly Genome _genome;
    private readonly Lazy<Groups> _groups;

    public SportOptions(Genome genome)
    {
        _genome = genome;
        _groups = new Lazy<Groups>(FindAll); // most plants have no sport and never need them
    }

    /// <summary>Settles a plant's sport from its seed: whether, what and when. Care has no say in it.</summary>
    public Sport? Draw(long seed, LifePlan plan, SportRules rules)
    {
        var random = new RandomSource(seed);
        var catalogue = _genome.Catalogue;
        if (random.NextUnit(0, "sport.happens") >= catalogue.SportChance)
        {
            return null;
        }

        var groups = _groups.Value;
        var kind = random.NextUnit(0, "sport.kind");
        var options =
            kind < catalogue.ActivationShareOfSports ? groups.Activates
            : kind < catalogue.ActivationShareOfSports + rules.CompletesTraitShare ? groups.Completes
            : groups.ChangesLooks;
        options = options.Count > 0 ? options : groups.ChangesLooks;
        if (options.Count == 0)
        {
            return null;
        }

        var (locus, genome) = Pick(options, random.NextUnit(0, "sport.change"));

        var earliest = plan.EndOf(FlowerLoci.Contains(locus) ? LifeStage.Vegetative : LifeStage.Seedling);
        var start = plan.EndOf(LifeStage.Seedling);
        var age = start + (long)(random.NextUnit(0, "sport.age") * (plan.EndOf(LifeStage.Flowering) - start));
        return new Sport(locus, genome, Math.Max(earliest, age));
    }

    private static (string Locus, Genome Genome) Pick(List<Option> options, double unit)
    {
        var left = unit * options.Sum(option => option.Weight);
        foreach (var option in options)
        {
            left -= option.Weight;
            if (left < 0)
            {
                return (option.Locus, option.Genome);
            }
        }

        return (options[^1].Locus, options[^1].Genome); // rounding only
    }

    private Groups FindAll()
    {
        var before = Phenotype.Express(_genome);
        var pieces = _genome.Catalogue.Traits
            .Where(trait => trait.Mechanism == TraitMechanism.RecessivePieces)
            .SelectMany(trait => trait.Requirements.Select(requirement => requirement.LocusCode))
            .ToHashSet();

        var activates = new List<(string Result, Option Option)>();
        var completes = new List<(string Result, Option Option)>();
        var looks = new List<(string Result, Option Option)>();
        for (var i = 0; i < _genome.Catalogue.Loci.Count; i++)
        {
            if (_genome.Catalogue.Loci[i] is not DiscreteLocus { IsSomatic: true } locus)
            {
                continue; // a nudge to a number is too small to see
            }

            foreach (var (strand, current) in new[] { (0, _genome.ValuesAt(i).Seed), (1, _genome.ValuesAt(i).Pollen) })
            {
                foreach (var allele in locus.Alleles.Where(allele => allele.Symbol != current))
                {
                    var genome = _genome.With(strand, i, allele.Symbol);
                    var after = Phenotype.Express(genome);
                    var gained = after.Traits.FirstOrDefault(trait => !before.HasTrait(trait.Code));

                    if (gained is null)
                    {
                        if (locus.Role == LocusRole.Ordinary && !pieces.Contains(locus.Code) && after.GetAllele(locus.Code) != before.GetAllele(locus.Code))
                        {
                            looks.Add(($"{locus.Code}={after.GetAllele(locus.Code).Symbol}", new Option(locus.Code, genome, 1)));
                        }
                    }
                    else if (gained.EffectPhase <= CurrentPhase)
                    {
                        if (gained.Mechanism == TraitMechanism.SingleActivation)
                        {
                            activates.Add((gained.Code, new Option(locus.Code, genome, gained.Weight)));
                        }

                        // A rebloom belongs to the whole plant, so on a branch it would never show.
                        else if (locus.Role == LocusRole.Ordinary && gained.Code != "RBL")
                        {
                            completes.Add((gained.Code, new Option(locus.Code, genome, 1)));
                        }
                    }
                }
            }
        }

        return new Groups(ShareByResult(activates), ShareByResult(completes), ShareByResult(looks));
    }

    // Two strands can give the same result. Each result keeps its own weight, however many ways lead to it.
    private static List<Option> ShareByResult(List<(string Result, Option Option)> options)
    {
        var ways = options.CountBy(item => item.Result).ToDictionary();
        return options.ConvertAll(item => item.Option with { Weight = item.Option.Weight / ways[item.Result] });
    }

    private sealed record Option(string Locus, Genome Genome, double Weight);

    private sealed record Groups(List<Option> Activates, List<Option> Completes, List<Option> ChangesLooks);
}
