using System.Text.Json;

namespace VirtualArboretum.Plant.Core.Genetics;

/// <summary>
/// One version of the gene catalogue (ADR 0012, 0013): what each locus and trait means. Read from the reviewed
/// file's text, never from the database. Fields the core doesn't use yet are ignored.
/// </summary>
public sealed class GeneCatalogue
{
    private const int SupportedFormatVersion = 1;

    private readonly Dictionary<string, Locus> _lociByCode;

    private GeneCatalogue(int version, IReadOnlyList<Locus> loci, IReadOnlyList<Trait> traits, double sportChance, double activationShare, SeedMutations? seedMutations,
        IReadOnlyList<string> retiredLoci)
    {
        RetiredLoci = retiredLoci;
        SeedMutations = seedMutations;
        SportChance = sportChance;
        ActivationShareOfSports = activationShare;
        Version = version;
        Loci = loci;
        Traits = traits;
        _lociByCode = loci.ToDictionary(locus => locus.Code);
    }

    /// <summary>The catalogue version that genomes name in their header.</summary>
    public int Version { get; }

    /// <summary>The chance that a plant's life has a sport.</summary>
    public double SportChance { get; }

    /// <summary>The share of sports that switch on a dormant trait.</summary>
    public double ActivationShareOfSports { get; }

    /// <summary>How often genes change on their way into a seed. Null in version 1, which no seed is bred under.</summary>
    public SeedMutations? SeedMutations { get; }

    /// <summary>Genes of older versions that this one no longer has. A seed doesn't get them.</summary>
    public IReadOnlyList<string> RetiredLoci { get; }

    /// <summary>Every locus, in genome order.</summary>
    public IReadOnlyList<Locus> Loci { get; }

    /// <summary>Every trait, in file order.</summary>
    public IReadOnlyList<Trait> Traits { get; }

    /// <summary>The locus with this code.</summary>
    public Locus GetLocus(string code) =>
        _lociByCode.TryGetValue(code, out var locus)
            ? locus
            : throw new KeyNotFoundException($"Catalogue version {Version} has no locus {code}.");

    /// <summary>Reads the text of a <c>gene-catalogue.vNNNN.json</c> file.</summary>
    /// <exception cref="FormatException">The text is not a usable catalogue.</exception>
    public static GeneCatalogue Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            var formatVersion = root.GetProperty("format_version").GetInt32();
            Require(formatVersion == SupportedFormatVersion, $"format version {formatVersion} is not supported");

            var loci = ReadLoci(root.GetProperty("loci"));
            var tuning = root.GetProperty("tuning");
            return new GeneCatalogue(
                root.GetProperty("version").GetInt32(),
                loci,
                ReadTraits(root.GetProperty("traits"), loci),
                ReadShare(tuning, "somatic_sport_per_plant_life"),
                ReadShare(tuning, "latent_activation_share_of_sports"),
                tuning.TryGetProperty("seed_mutations", out var rates) ? ReadSeedMutations(rates) : null,
                root.TryGetProperty("retired_loci", out var retired) ? [.. retired.EnumerateArray().Select(code => code.GetString()!)] : []);
        }
        // What JsonDocument throws for bad text, a missing property and a value of the wrong type.
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new FormatException($"Gene catalogue: {ex.Message}", ex);
        }
    }

    private static SeedMutations ReadSeedMutations(JsonElement rates) => new(
        ReadShare(rates, "nudge"),
        ReadShare(rates, "new_form"),
        ReadShare(rates, "first_step"),
        ReadShare(rates, "second_step"),
        ReadShare(rates, "activation_shared"));

    private static List<Locus> ReadLoci(JsonElement array)
    {
        var elements = array.EnumerateArray().OrderBy(locus => locus.GetProperty("sort_order").GetInt32()).ToList();
        RequireUnique(elements.Select(locus => locus.GetProperty("sort_order").GetInt32()), "locus sort order");

        var loci = elements.ConvertAll(ReadLocus);
        foreach (var locus in loci)
        {
            Require(locus.FromOlderParents is null || locus.FindProblem(locus.FromOlderParents) is null, $"{locus.Code} has a bad value for older parents");
        }

        RequireUnique(loci.Select(locus => locus.Code), "locus");
        return loci;
    }

    private static Locus ReadLocus(JsonElement element)
    {
        var code = ReadText(element, "code");
        var name = ReadText(element, "name");
        var kind = ReadText(element, "kind");
        var sortOrder = element.GetProperty("sort_order").GetInt32();
        var isSomatic = element.GetProperty("somatic").GetBoolean();
        var isSteady = element.TryGetProperty("mutates_in_seeds", out var mutates) && !mutates.GetBoolean();
        var fromOlderParents = element.TryGetProperty("from_older_parents", out var older) ? older.GetString() : null;
        var role = ReadText(element, "role") switch
        {
            "ordinary" => LocusRole.Ordinary,
            "latent" => LocusRole.Latent,
            "parameter" => LocusRole.Parameter,
            var other => throw new FormatException($"Gene catalogue: {code} has unknown role '{other}'."),
        };

        switch (kind)
        {
            case "discrete":
                var alleles = element.GetProperty("alleles").EnumerateArray()
                    .Select(allele => new Allele(
                        ReadText(allele, "symbol"),
                        ReadText(allele, "name"),
                        allele.GetProperty("rank").GetInt32(),
                        allele.TryGetProperty("silent", out var silent) && silent.GetBoolean(),
                        allele.TryGetProperty("primed", out var primed) && primed.GetBoolean()))
                    .ToList();
                Require(alleles.Count > 0, $"{code} has no alleles");
                RequireUnique(alleles.Select(allele => allele.Symbol), $"{code} allele");
                RequireUnique(alleles.Select(allele => allele.DominanceRank), $"{code} dominance rank");
                return new DiscreteLocus(code, name, alleles) { SortOrder = sortOrder, Role = role, IsSomatic = isSomatic, MutatesInSeeds = !isSteady, FromOlderParents = fromOlderParents };

            case "continuous":
                var range = element.GetProperty("range");
                var minimum = range.GetProperty("min").GetDecimal();
                var maximum = range.GetProperty("max").GetDecimal();
                Require(minimum < maximum, $"{code} has an empty range");
                return new ContinuousLocus(code, name, minimum, maximum, range.GetProperty("decimals").GetInt32())
                {
                    SortOrder = sortOrder,
                    Role = role,
                    IsSomatic = isSomatic,
                    MutatesInSeeds = !isSteady,
                    FromOlderParents = fromOlderParents,
                    MutationSpread = element.GetProperty("mutation_spread").GetDecimal(),
                    MutationSpreadShare = element.TryGetProperty("mutation_spread_share", out var spread) ? spread.GetDecimal() : 0,
                };

            default:
                throw new FormatException($"Gene catalogue: {code} has unknown kind '{kind}'.");
        }
    }

    private static List<Trait> ReadTraits(JsonElement array, List<Locus> loci)
    {
        var traits = array.EnumerateArray()
            .Select(element =>
            {
                var code = ReadText(element, "code");
                var requirements = element.GetProperty("requires").EnumerateArray()
                    .Select(requirement => ReadRequirement(code, requirement, loci))
                    .ToList();
                Require(requirements.Count > 0, $"trait {code} requires nothing");
                decimal? selfFeedsBelow = element.TryGetProperty("effects", out var effects)
                    && effects.TryGetProperty("self_feed_when_nutrients_below", out var line) ? line.GetDecimal() : null;
                return new Trait(code, ReadText(element, "name"), element.GetProperty("effect_phase").GetInt32(), requirements, selfFeedsBelow)
                {
                    Mechanism = ReadText(element, "mechanism") switch
                    {
                        "compound" => TraitMechanism.Compound,
                        "single_activation" => TraitMechanism.SingleActivation,
                        "two_step_activation" => TraitMechanism.TwoStepActivation,
                        "recessive_pieces" => TraitMechanism.RecessivePieces,
                        var other => throw new FormatException($"Gene catalogue: trait {code} has unknown mechanism '{other}'."),
                    },
                    Weight = element.TryGetProperty("weight", out var weight) ? weight.GetDouble() : 0,
                };
            })
            .ToList();
        RequireUnique(traits.Select(trait => trait.Code), "trait");
        return traits;
    }

    private static TraitRequirement ReadRequirement(string traitCode, JsonElement element, List<Locus> loci)
    {
        var locusCode = ReadText(element, "locus");
        var hasAllele = element.TryGetProperty("allele", out var allele);
        decimal? minimum = element.TryGetProperty("min", out var min) ? min.GetDecimal() : null;
        decimal? maximum = element.TryGetProperty("max", out var max) ? max.GetDecimal() : null;
        var hasLimit = minimum is not null || maximum is not null;

        switch (loci.Find(locus => locus.Code == locusCode))
        {
            case DiscreteLocus discrete when hasAllele && !hasLimit:
                var symbol = allele.GetString() ?? "";
                Require(discrete.FindAllele(symbol) is not null, $"trait {traitCode} requires unknown allele {locusCode}={symbol}");
                return new AlleleRequirement(locusCode, symbol);

            case ContinuousLocus when hasLimit && !hasAllele:
                return new ValueRequirement(locusCode, minimum, maximum);

            case null:
                throw new FormatException($"Gene catalogue: trait {traitCode} requires unknown locus {locusCode}.");

            default:
                throw new FormatException($"Gene catalogue: trait {traitCode} needs an allele for a discrete locus or limits for a continuous one, at {locusCode}.");
        }
    }

    private static double ReadShare(JsonElement element, string property)
    {
        var share = element.GetProperty(property).GetDouble();
        Require(share is >= 0 and <= 1, $"{property} must be from 0 to 1");
        return share;
    }

    private static string ReadText(JsonElement element, string property)
    {
        var text = element.GetProperty(property).GetString();
        Require(!string.IsNullOrEmpty(text), $"'{property}' is empty");
        return text!;
    }

    private static void RequireUnique<T>(IEnumerable<T> values, string what)
    {
        var seen = new HashSet<T>();
        foreach (var value in values)
        {
            Require(seen.Add(value), $"{what} {value} appears more than once");
        }
    }

    private static void Require(bool condition, string problem)
    {
        if (!condition)
        {
            throw new FormatException($"Gene catalogue: {problem}.");
        }
    }
}
