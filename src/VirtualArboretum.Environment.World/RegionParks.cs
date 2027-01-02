using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using VirtualArboretum.Plant.Core;

namespace VirtualArboretum.Environment.World;

/// <summary>
/// An open region: its name, its time and its parks (docs/spec/phase-4.md, M1 to M3; ADR 0046, 1C). One file for each in
/// <c>regions/</c>, written by VirtualArboretum.Tools.Regions. Where fewer than three parks are left, glades are made up.
/// </summary>
public sealed class RegionParks
{
    /// <summary>The fewest parks and glades a region has.</summary>
    public const int Fewest = 3;

    /// <summary>The most parks a region has.</summary>
    public const int Most = 12;

    private const double KilometresInADegree = 111.2;

    private static readonly string[] GladeNames =
        ["Foxglove Glade", "Heron Glade", "Lantern Glade", "Mossy Glade", "Owl Glade", "Quiet Glade", "Thistle Glade", "Wren Glade"];

    private static readonly JsonSerializerOptions Format = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // names of places, read by people
        WriteIndented = true,
        NewLine = "\n",
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false) },
    };

    private readonly IReadOnlyList<Park> _parks;
    private readonly DateOnly? _openFrom;

    private RegionParks(Region region, string name, TimeZoneInfo timeZone, SeedCalendar calendar, double coldestMonth, IReadOnlyList<Park> parks, DateOnly? openFrom)
    {
        Region = region;
        Name = name;
        TimeZone = timeZone;
        Calendar = calendar;
        ColdestMonth = coldestMonth;
        _parks = parks;
        _openFrom = openFrom;
    }

    /// <summary>Which region it is.</summary>
    public Region Region { get; }

    /// <summary>What it is called.</summary>
    public string Name { get; }

    /// <summary>Whose Mondays begin its weeks (ADR 0046, X1).</summary>
    public TimeZoneInfo TimeZone { get; }

    /// <summary>Its seasons, the same for everybody in it (M4).</summary>
    public SeedCalendar Calendar { get; }

    /// <summary>How warm its coldest month usually is, day and night together, in °C at its best-known park.</summary>
    public double ColdestMonth { get; }

    /// <summary>Reads a region's file.</summary>
    /// <exception cref="FormatException">It isn't a region's number, or a park is wrong.</exception>
    public static RegionParks Parse(string json)
    {
        var file = JsonSerializer.Deserialize<RegionFile>(json, Format)!;
        if (!Region.TryParse(file.Region, out var region))
        {
            throw new FormatException($"{file.Region} is not the number of a region.");
        }

        if (string.IsNullOrWhiteSpace(file.Name) || file.Parks.Any(park => string.IsNullOrWhiteSpace(park.Name) || string.IsNullOrWhiteSpace(park.Id)))
        {
            throw new FormatException($"Region {region} or one of its parks has no name.");
        }

        if (file.Parks.DistinctBy(park => park.Id).Count() != file.Parks.Count)
        {
            throw new FormatException($"Region {region} has a park twice.");
        }

        if (file.Parks.FirstOrDefault(park => !region.Contains(park.Latitude, park.Longitude)) is { } outside)
        {
            throw new FormatException($"{outside.Name} lies outside region {region}.");
        }

        if (file.Parks.SelectMany(park => new[] { park.From, park.Until }).Any(day => day is { DayOfWeek: not DayOfWeek.Monday }))
        {
            throw new FormatException($"A park of region {region} comes or goes on a day that isn't a Monday (ADR 0046, X6).");
        }

        if (file.OpenFrom is { DayOfWeek: not DayOfWeek.Monday })
        {
            throw new FormatException($"Region {region} opens on a day that isn't a Monday.");
        }

        if (file.SpringMonth is < 1 or > 12)
        {
            throw new FormatException($"Region {region} has no such month as {file.SpringMonth}.");
        }

        var parks = new RegionParks(
            region, file.Name, TimeZoneInfo.FindSystemTimeZoneById(file.TimeZone), SeedCalendar.WithSpringIn(file.SpringMonth), file.ColdestMonth, file.Parks, file.OpenFrom);
        foreach (var day in file.Parks.SelectMany(park => new[] { park.From, park.Until }).OfType<DateOnly>().Append(DateOnly.MinValue))
        {
            if (parks._parks.Count(park => park.IsThere(day)) > Most)
            {
                throw new FormatException($"Region {region} has more than {Most} parks at once.");
            }
        }

        return parks;
    }

    /// <summary>Writes a region's file.</summary>
    /// <param name="region">Which region.</param>
    /// <param name="name">What it is called.</param>
    /// <param name="timeZone">Its IANA time zone.</param>
    /// <param name="springMonth">The first month of its spring.</param>
    /// <param name="coldestMonth">The mean temperature of its coldest month, in °C.</param>
    /// <param name="parks">Its parks, best known first.</param>
    /// <param name="openFrom">The Monday from which on insects bring pollen from its wild plants, so that no hour that somebody has seen changes.</param>
    public static string Write(Region region, string name, string timeZone, int springMonth, double coldestMonth, IReadOnlyList<Park> parks, DateOnly? openFrom = null)
    {
        ArgumentNullException.ThrowIfNull(region);
        return JsonSerializer.Serialize(new RegionFile(region.Code, name, timeZone, springMonth, coldestMonth, parks, openFrom), Format) + "\n";
    }

    /// <summary>The Monday on which the region's week at a moment began.</summary>
    public DateOnly WeekAt(DateTimeOffset moment)
    {
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(moment, TimeZone).Date);
        return day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
    }

    /// <summary>Whether insects bring pollen from its wild plants in a week (ADR 0049). The first regions have been open all along.</summary>
    public bool IsOpenIn(DateOnly week) => _openFrom is not { } from || week >= from;

    /// <summary>When a week begins, in UTC: at midnight in the region.</summary>
    public DateTimeOffset StartOf(DateOnly week)
    {
        var start = week.ToDateTime(TimeOnly.MinValue);
        return new DateTimeOffset(start, TimeZone.GetUtcOffset(start)).ToUniversalTime();
    }

    /// <summary>The parks in the week that begins on a Monday, filled up with glades to the fewest there can be.</summary>
    public IReadOnlyList<Park> In(DateOnly week)
    {
        var parks = _parks.Where(park => park.IsThere(week)).ToList();
        for (var number = 0; parks.Count < Fewest; number++)
        {
            parks.Add(Glade(number));
        }

        return parks;
    }

    // Always the same ones for a region. Within 30 km of the middle, which is inside even the smallest region.
    private Park Glade(int number)
    {
        var (latitude, longitude) = Region.Middle;
        var random = new RandomSource(Region.Seed);
        var direction = Math.Tau * random.NextUnit(number, "glade.direction");
        var degrees = (10 + (20 * random.NextUnit(number, "glade.distance"))) / KilometresInADegree;
        var first = random.NextIndex(0, "glade.name", GladeNames.Length);
        return new Park(
            $"glade-{number + 1}",
            GladeNames[(first + number) % GladeNames.Length],
            ParkType.Glade,
            Math.Round(latitude + (degrees * Math.Cos(direction)), 4),
            Math.Round(longitude + (degrees * Math.Sin(direction) / Math.Cos(double.DegreesToRadians(latitude))), 4));
    }

    private sealed record RegionFile(string Region, string Name, string TimeZone, int SpringMonth, double ColdestMonth, IReadOnlyList<Park> Parks, DateOnly? OpenFrom = null);
}

/// <summary>A place in a region where wild plants grow more densely.</summary>
/// <param name="Id">Its number in Wikidata, or that of a made-up glade.</param>
/// <param name="Name">What it is called.</param>
/// <param name="Type">What kind of place it is.</param>
/// <param name="Latitude">Degrees north.</param>
/// <param name="Longitude">Degrees east.</param>
/// <param name="From">The Monday from which it counts, or null for always.</param>
/// <param name="Until">The Monday from which it no longer counts, or null.</param>
public sealed record Park(string Id, string Name, ParkType Type, double Latitude, double Longitude, DateOnly? From = null, DateOnly? Until = null)
{
    internal bool IsThere(DateOnly week) => (From is null || From <= week) && (Until is null || week < Until);
}

/// <summary>What kind of place a park is.</summary>
public enum ParkType
{
    /// <summary>A park.</summary>
    Park,

    /// <summary>A nature reserve, forest or other protected area.</summary>
    Reserve,

    /// <summary>A garden or arboretum.</summary>
    Garden,

    /// <summary>A resort.</summary>
    Resort,

    /// <summary>A zoo.</summary>
    Zoo,

    /// <summary>An aquarium.</summary>
    Aquarium,

    /// <summary>A theme or amusement park.</summary>
    ThemePark,

    /// <summary>Made up, where a region has too few real places.</summary>
    Glade,
}

/// <summary>Every region that has been opened: one file for each in <c>regions/</c>.</summary>
/// <param name="regions">Their parks.</param>
public sealed class OpenRegions(IEnumerable<RegionParks> regions)
{
    private readonly Dictionary<Region, RegionParks> _regions = regions.ToDictionary(parks => parks.Region);

    /// <summary>A region's parks, or null if it isn't open yet.</summary>
    public RegionParks? Find(Region region) => _regions.GetValueOrDefault(region);

    /// <summary>Every open region, in the order of their numbers.</summary>
    public IReadOnlyList<RegionParks> All { get; } = [.. regions.OrderBy(parks => parks.Region.Code, StringComparer.Ordinal)];

    /// <summary>Every open region of the same zone as this one, which is among them if it is open. In the order of their numbers.</summary>
    public IReadOnlyList<RegionParks> InZoneOf(Region region)
    {
        ArgumentNullException.ThrowIfNull(region);
        return [.. _regions.Values.Where(parks => parks.Region.Zone == region.Zone).OrderBy(parks => parks.Region.Code, StringComparer.Ordinal)];
    }
}
