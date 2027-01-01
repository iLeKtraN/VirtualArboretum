using System.Globalization;
using System.Text.Json;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Plant.Core.Genetics;

/// <summary>
/// What grows wild: for each kind, which genes occur and how often. The reviewed files <c>wild/wild-populations.v*.json</c> (ADR 0046, 4C).
/// </summary>
/// <remarks>
/// A common plant shows what its kind shows on the seed shelf, and can carry one copy of something hidden. An uncommon one shows another
/// form, or carries the first step to a rare trait. No wild plant has a hidden trait.
/// </remarks>
public sealed class WildPopulations
{
    private static readonly JsonSerializerOptions Format = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false) },
    };

    private readonly PopulationFile _file;

    private WildPopulations(PopulationFile file) => _file = file;

    /// <summary>The version of the file.</summary>
    public int Version => _file.Version;

    /// <summary>The Monday from which it counts, until a later one does (X6).</summary>
    public DateOnly CountsFrom => _file.CountsFrom;

    /// <summary>How many plants of 100 are uncommon.</summary>
    public UncommonShares Uncommon => _file.Uncommon;

    /// <summary>How many of a park's plants are of the kind that it has more of.</summary>
    public double FavouriteShare => _file.FavouriteShare;

    /// <summary>The kinds that grow wild.</summary>
    public IReadOnlyList<WildKind> Kinds => _file.Kinds;

    /// <summary>Reads a file.</summary>
    /// <exception cref="FormatException">Something in it can't be.</exception>
    public static WildPopulations Parse(string json)
    {
        var file = JsonSerializer.Deserialize<PopulationFile>(json, Format)!;
        Require(file.CountsFrom.DayOfWeek == DayOfWeek.Monday, "counts from a day that isn't a Monday");
        Require(file.Kinds.Count > 0 && file.Kinds.DistinctBy(kind => kind.Founder).Count() == file.Kinds.Count, "has no kinds, or one twice");
        Require(file.Local is { Share: >= 1, Height: >= 0 and < 0.5 }, "lets regions differ too much");
        Require(IsShare(file.Uncommon.OpenCountry) && IsShare(file.Uncommon.Parks) && IsShare(file.FavouriteShare) && IsShare(file.FirstSteps.Share), "has a share that isn't from 0 to 1");
        foreach (var kind in file.Kinds)
        {
            Require(kind.Weight > 0 && kind.Forms.Count > 0 && kind.Forms.Values.All(weight => weight > 0), $"has a {kind.Founder} without a weight or form");
            Require(Enum.GetValues<YearPart>().All(kind.Seasons.ContainsKey), $"doesn't say what {kind.Founder} does in every season");

            // Also where it is as common as a region can make it.
            Require(kind.Carries.Values.All(copies => copies.Values.All(share => share > 0) && copies.Values.Sum() * file.Local.Share <= 1), $"has a {kind.Founder} that carries too much");
        }

        return new WildPopulations(file);

        void Require(bool condition, string problem)
        {
            if (!condition)
            {
                throw new FormatException($"Version {file.Version} of the wild populations {problem}.");
            }
        }

        static bool IsShare(double value) => value is >= 0 and <= 1;
    }

    /// <summary>Chooses a kind. Each region has its own shares, at most <c>local.share</c> times as much or as little.</summary>
    /// <param name="regionSeed">Settles how the region differs.</param>
    /// <param name="unit">From 0 up to 1.</param>
    public WildKind ChooseKind(long regionSeed, double unit) =>
        Pick(Kinds, kind => kind.Weight * LocalFactor(regionSeed, kind.Founder, "kind"), unit);

    /// <summary>The genes of one wild plant.</summary>
    /// <param name="kind">What kind it is.</param>
    /// <param name="founder">The genes of that kind on the shelf.</param>
    /// <param name="catalogue">The version to write them under.</param>
    /// <param name="regionSeed">Settles how the region differs.</param>
    /// <param name="plantSeed">The plant's own.</param>
    /// <param name="isUncommon">Whether it is one of the uncommon ones.</param>
    /// <exception cref="FormatException">The file names a gene or form that the catalogue doesn't have.</exception>
    public Genome Draw(WildKind kind, Genome founder, GeneCatalogue catalogue, long regionSeed, long plantSeed, bool isUncommon)
    {
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(founder);
        ArgumentNullException.ThrowIfNull(catalogue);
        var random = new RandomSource(plantSeed);
        var shown = Phenotype.Express(founder);
        var places = founder.Catalogue.Loci.Select((locus, index) => (locus.Code, index)).ToDictionary(item => item.Code, item => item.index);
        string[][] strands = [new string[catalogue.Loci.Count], new string[catalogue.Loci.Count]];
        for (var i = 0; i < catalogue.Loci.Count; i++)
        {
            var locus = catalogue.Loci[i];
            var (first, second) = places.TryGetValue(locus.Code, out var place) ? founder.ValuesAt(place) : (locus.FromOlderParents!, locus.FromOlderParents!);
            for (var strand = 0; strand < 2; strand++)
            {
                strands[strand][i] = locus switch
                {
                    DiscreteLocus { Role: LocusRole.Latent } dormant => dormant.Alleles.First(allele => allele is { IsSilent: true, IsPrimed: false }).Symbol,
                    DiscreteLocus { Role: LocusRole.Ordinary } when places.ContainsKey(locus.Code) => shown.GetAllele(locus.Code).Symbol,
                    ContinuousLocus { MutatesInSeeds: true } number => Vary(number, PickCopy(strand), strand),
                    _ => PickCopy(strand),
                };
            }

            string PickCopy(int strand) => random.NextIndex(strand, $"wild.copy.{locus.Code}", 2) == 0 ? first : second;
        }

        foreach (var (code, copies) in kind.Carries)
        {
            var left = random.NextUnit(0, $"wild.carries.{code}");
            foreach (var (symbol, share) in copies)
            {
                left -= share * LocalFactor(regionSeed, kind.Founder, $"{code}={symbol}");
                if (left < 0)
                {
                    Set(code, symbol, random.NextIndex(0, $"wild.strand.{code}", 2));
                    break;
                }
            }
        }

        if (isUncommon)
        {
            if (random.NextUnit(0, "wild.first_step") < _file.FirstSteps.Share)
            {
                var code = _file.FirstSteps.Genes[random.NextIndex(0, "wild.first_step.gene", _file.FirstSteps.Genes.Count)];
                Set(code, ((DiscreteLocus)catalogue.Loci[IndexOf(code)]).Alleles.First(allele => allele.IsPrimed).Symbol, random.NextIndex(0, "wild.first_step.strand", 2));
            }
            else
            {
                var form = Pick([.. kind.Forms], item => item.Value * LocalFactor(regionSeed, kind.Founder, item.Key), random.NextUnit(0, "wild.form")).Key.Split('=');
                Set(form[0], form[1], 0);
                Set(form[0], form[1], 1);
            }
        }

        return Genome.FromValues(strands[0], strands[1], catalogue);

        void Set(string code, string symbol, int strand) => strands[strand][IndexOf(code)] = symbol;

        int IndexOf(string code) => catalogue.Loci.Select((locus, index) => (locus, index)).FirstOrDefault(item => item.locus.Code == code) is { locus: not null } found
            ? found.index
            : throw new FormatException($"Version {Version} of the wild populations has a gene {code}, which version {catalogue.Version} of the catalogue lacks.");

        // Like a nudge in a seed, but for every plant, and with the region's own mean for the height.
        string Vary(ContinuousLocus number, string value, int strand)
        {
            var before = decimal.Parse(value, CultureInfo.InvariantCulture);
            if (number.Code == "HGT")
            {
                before *= (decimal)(1 + (_file.Local.Height * ((2 * new RandomSource(regionSeed).NextUnit(0, $"wild.height.{kind.Founder}")) - 1)));
            }

            var deviations = (Enumerable.Range(0, 3).Sum(part => random.NextUnit(strand, $"wild.spread.{number.Code}.{part}")) * 2) - 3;
            var varied = before + (Math.Max(number.MutationSpread, number.MutationSpreadShare * before) * (decimal)(deviations * _file.Spread));
            return Math.Clamp(Math.Round(varied, number.Decimals, MidpointRounding.AwayFromZero), number.Minimum, number.Maximum)
                .ToString($"F{number.Decimals}", CultureInfo.InvariantCulture);
        }
    }

    // From 1/share to share, as often above 1 as below. It is the same for ever.
    private double LocalFactor(long regionSeed, string founder, string what) =>
        Math.Pow(_file.Local.Share, (2 * new RandomSource(regionSeed).NextUnit(0, $"wild.local.{founder}.{what}")) - 1);

    private static T Pick<T>(IReadOnlyList<T> options, Func<T, double> weigh, double unit)
    {
        var left = unit * options.Sum(weigh);
        foreach (var option in options)
        {
            left -= weigh(option);
            if (left < 0)
            {
                return option;
            }
        }

        return options[^1]; // rounding only
    }

    private sealed record PopulationFile(
        int Version, DateOnly CountsFrom, string Description, UncommonShares Uncommon, double FavouriteShare, double Spread, LocalRules Local, FirstStepRules FirstSteps,
        IReadOnlyList<WildKind> Kinds);

    private sealed record LocalRules(double Share, double Height);

    private sealed record FirstStepRules(double Share, IReadOnlyList<string> Genes);
}

/// <summary>How many wild plants are uncommon, as a share.</summary>
/// <param name="OpenCountry">Of those in the open country.</param>
/// <param name="Parks">Of those in parks.</param>
public sealed record UncommonShares(double OpenCountry, double Parks);

/// <summary>One kind as it grows wild.</summary>
/// <param name="Founder">The code of the founder whose kind it is.</param>
/// <param name="Weight">How common it is beside the others.</param>
/// <param name="Seasons">What it does in each season.</param>
/// <param name="Carries">By gene and form: how many carry one hidden copy.</param>
/// <param name="Forms">What an uncommon one can show, such as <c>FLC=Y</c>, and how often beside the others.</param>
public sealed record WildKind(
    string Founder, double Weight, IReadOnlyDictionary<YearPart, GrownState> Seasons, IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> Carries,
    IReadOnlyDictionary<string, double> Forms);

/// <summary>A quarter of the year where a wild plant grows.</summary>
public enum YearPart
{
    /// <summary>Spring.</summary>
    Spring,

    /// <summary>Summer.</summary>
    Summer,

    /// <summary>Autumn.</summary>
    Autumn,

    /// <summary>Winter.</summary>
    Winter,
}
