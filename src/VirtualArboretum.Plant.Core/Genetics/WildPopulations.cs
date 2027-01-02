using System.Collections.Concurrent;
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
    private readonly List<string[]> _homes = [];
    private readonly ConcurrentDictionary<long, int> _homesOfZones = new();

    private WildPopulations(PopulationFile file)
    {
        _file = file;
        if (file.Zones is { } zones)
        {
            _homes.AddRange(Choose([.. zones.Of], zones.Homes).Where(HasAllSeasons));
        }

        // One for spring, one for summer, and one for autumn or winter (ADR 0050, 11B).
        bool HasAllSeasons(string[] founders)
        {
            var kinds = file.Kinds.Where(kind => founders.Contains(kind.Founder)).ToList();
            return Flowers(YearPart.Spring) && Flowers(YearPart.Summer) && (Flowers(YearPart.Autumn) || Flowers(YearPart.Winter));

            bool Flowers(YearPart season) => kinds.Any(kind => kind.Seasons[season] == GrownState.Flowers);
        }

        static IEnumerable<string[]> Choose(string[] from, int count) =>
            count == 0 ? [[]] : from.Index().SelectMany(first => Choose(from[(first.Index + 1)..], count - 1).Select(rest => (string[])[first.Item, .. rest]));
    }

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

    /// <summary>When birds bring seeds from other zones, and from how far (ADR 0052). Null for a version without birds.</summary>
    public BirdRules? Birds => _file.Birds;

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

        if (file.Zones is { } zones)
        {
            Require(IsShare(zones.Share) && zones.Favour >= 1, "has zones with a share or favour that can't be");
            Require(zones.Of.All(founder => file.Kinds.Any(kind => kind.Founder == founder)) && zones.Homes > 0 && zones.Homes < zones.Of.Count, "has zones of kinds that it lacks");
        }

        if (file.Birds is { } birds)
        {
            Require(IsShare(birds.FarShare) && birds.NearKm > 0 && birds.FarKm > birds.NearKm && birds.ApartDegrees > 0, "has birds from distances that can't be");
            Require(birds.Seasons.All(season => BirdSeason.IsDay(season.First) && BirdSeason.IsDay(season.Last) && string.CompareOrdinal(season.First, season.Last) < 0),
                "has birds on days that can't be");
        }

        var populations = new WildPopulations(file);

        // More sets than a zone has neighbours, so that there is always one that none of them has.
        Require(file.Zones is null || populations._homes.Count > 6, "has too few kinds for zones that differ");
        return populations;

        void Require(bool condition, string problem)
        {
            if (!condition)
            {
                throw new FormatException($"Version {file.Version} of the wild populations {problem}.");
            }
        }

        static bool IsShare(double value) => value is >= 0 and <= 1;
    }

    /// <summary>
    /// What is at home in a zone of seven regions (ADR 0050, 11B). Zones side by side never have the same kinds. It is always the same for a zone. Null
    /// for a version without zones.
    /// </summary>
    /// <param name="zone">The zone's number.</param>
    /// <param name="around">The numbers of the zones that touch one.</param>
    public ZoneFlora? FindZone(long zone, Func<long, IReadOnlyCollection<long>> around)
    {
        ArgumentNullException.ThrowIfNull(around);
        if (_file.Zones is null)
        {
            return null;
        }

        var homes = _homes[HomesOf(zone)];
        string[] forms = [.. Kinds.Where(kind => homes.Contains(kind.Founder)).SelectMany(kind => kind.Forms.Keys).Distinct().Order(StringComparer.Ordinal)];
        return new ZoneFlora(homes, ChooseForm(isColour: true), ChooseForm(isColour: false));

        string ChooseForm(bool isColour)
        {
            string[] choice = [.. forms.Where(form => form.StartsWith("FLC=", StringComparison.Ordinal) == isColour)];
            return choice[new RandomSource(zone).NextIndex(0, isColour ? "wild.zone.colour" : "wild.zone.form", choice.Length)];
        }

        // Of two neighbours the one with the lower rank chooses first, so the answer doesn't depend on which zone is asked for first.
        int HomesOf(long code)
        {
            if (_homesOfZones.TryGetValue(code, out var known))
            {
                return known;
            }

            var taken = around(code).Where(other => RankOf(other).CompareTo(RankOf(code)) < 0).Select(HomesOf).ToHashSet();
            var random = new RandomSource(code);
            return _homesOfZones.GetOrAdd(code, Enumerable.Range(0, _homes.Count).OrderBy(set => random.NextUnit(set, "wild.zone.homes")).First(set => !taken.Contains(set)));
        }

        static (double, long) RankOf(long code) => (new RandomSource(code).NextUnit(0, "wild.zone.rank"), code);
    }

    /// <summary>
    /// Chooses a kind. Each region has its own shares, at most <c>local.share</c> times as much or as little. In a zone most annuals are of those at home
    /// there.
    /// </summary>
    /// <param name="regionSeed">Settles how the region differs.</param>
    /// <param name="zone">What is at home in its zone, or null.</param>
    /// <param name="unit">From 0 up to 1.</param>
    public WildKind ChooseKind(long regionSeed, ZoneFlora? zone, double unit)
    {
        if (zone is null || _file.Zones is not { } zones)
        {
            return Pick(Kinds, WeightOf, unit);
        }

        var all = Kinds.Where(kind => zones.Of.Contains(kind.Founder)).Sum(WeightOf);
        var atHome = Kinds.Where(kind => zone.Homes.Contains(kind.Founder)).Sum(WeightOf);
        return Pick(
            Kinds,
            kind => WeightOf(kind) * (!zones.Of.Contains(kind.Founder) ? 1 : zone.Homes.Contains(kind.Founder) ? zones.Share * all / atHome : (1 - zones.Share) * all / (all - atHome)),
            unit);

        double WeightOf(WildKind kind) => kind.Weight * LocalFactor(regionSeed, kind.Founder, "kind");
    }

    /// <summary>The genes of one wild plant.</summary>
    /// <param name="kind">What kind it is.</param>
    /// <param name="founder">The genes of that kind on the shelf.</param>
    /// <param name="catalogue">The version to write them under.</param>
    /// <param name="regionSeed">Settles how the region differs.</param>
    /// <param name="plantSeed">The plant's own.</param>
    /// <param name="isUncommon">Whether it is one of the uncommon ones.</param>
    /// <param name="zone">What is at home in the region's zone, or null. Its colour and form are more common among the uncommon ones.</param>
    /// <exception cref="FormatException">The file names a gene or form that the catalogue doesn't have.</exception>
    public Genome Draw(WildKind kind, Genome founder, GeneCatalogue catalogue, long regionSeed, long plantSeed, bool isUncommon, ZoneFlora? zone)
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
                var form = Pick([.. kind.Forms], item => item.Value * LocalFactor(regionSeed, kind.Founder, item.Key) * (item.Key == zone?.Colour || item.Key == zone?.Form ? _file.Zones!.Favour : 1), random.NextUnit(0, "wild.form")).Key.Split('=');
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
        IReadOnlyList<WildKind> Kinds, ZoneRules? Zones = null, BirdRules? Birds = null);

    private sealed record LocalRules(double Share, double Height);

    private sealed record FirstStepRules(double Share, IReadOnlyList<string> Genes);

    // Of which kinds so many are at home in each zone, how many of those that grow there are of them, and how much more often its colour and form come.
    private sealed record ZoneRules(int Homes, double Share, double Favour, IReadOnlyList<string> Of);
}

/// <summary>How migratory birds bring seeds from one zone to another (ADR 0052).</summary>
/// <param name="NearKm">How far away most of them come from, at most.</param>
/// <param name="FarKm">How far away the others do.</param>
/// <param name="FarShare">How many of them those are.</param>
/// <param name="ApartDegrees">How much further south or north a region has to lie, in degrees of latitude.</param>
/// <param name="Seasons">When they fly.</param>
public sealed record BirdRules(double NearKm, double FarKm, double FarShare, double ApartDegrees, IReadOnlyList<BirdSeason> Seasons)
{
    /// <summary>From where birds come in a week, or null if none do.</summary>
    /// <param name="week">The Monday on which it begins.</param>
    public BirdsFrom? In(DateOnly week)
    {
        var day = week.ToString("MM-dd", CultureInfo.InvariantCulture);
        return Seasons.FirstOrDefault(season => string.CompareOrdinal(season.First, day) <= 0 && string.CompareOrdinal(day, season.Last) <= 0)?.From;
    }
}

/// <summary>A part of the year in which birds are on their way.</summary>
/// <param name="First">Its first day, such as <c>03-15</c>.</param>
/// <param name="Last">Its last day.</param>
/// <param name="From">Where they come from.</param>
public sealed record BirdSeason(string First, string Last, BirdsFrom From)
{
    internal static bool IsDay(string day) => DateOnly.TryParseExact($"2028-{day}", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
}

/// <summary>Where birds come from.</summary>
public enum BirdsFrom
{
    /// <summary>From the south.</summary>
    South,

    /// <summary>From the north.</summary>
    North,
}

/// <summary>What is at home in a zone.</summary>
/// <param name="Homes">The codes of the founders.</param>
/// <param name="Colour">The colour that is more common there, such as <c>FLC=Y</c>.</param>
/// <param name="Form">The form that is, such as <c>FLD=d</c>.</param>
public sealed record ZoneFlora(IReadOnlyList<string> Homes, string Colour, string Form);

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
