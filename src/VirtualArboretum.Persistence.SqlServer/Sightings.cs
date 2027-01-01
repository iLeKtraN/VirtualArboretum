using System.Text.Json;
using System.Text.Json.Serialization;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>What there is to see in the wild once in each season: the reviewed file <c>wild/sightings.json</c> (M9; ADR 0046, 6B).</summary>
public sealed class Sightings
{
    /// <summary>How long each lasts.</summary>
    public const int Days = 14;

    // Every season is at least 90 days long. So each ends before its season does, also when it has to wait six days for a Monday.
    private const int LastDay = 90 - Days - 6;

    private static readonly JsonSerializerOptions Format = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false) },
    };

    private readonly Dictionary<Season, Sighting> _bySeason;

    private Sightings(Dictionary<Season, Sighting> bySeason) => _bySeason = bySeason;

    /// <summary>All four.</summary>
    public IReadOnlyCollection<Sighting> All => _bySeason.Values;

    /// <summary>Reads the file.</summary>
    /// <exception cref="FormatException">A season has none or two, or one doesn't fit into its season.</exception>
    public static Sightings Parse(string json)
    {
        var all = JsonSerializer.Deserialize<SightingsFile>(json, Format)!.Sightings;
        if (!all.Select(sighting => sighting.Season).Order().SequenceEqual(Enum.GetValues<Season>()))
        {
            throw new FormatException("There must be one sighting for each season.");
        }

        if (all.FirstOrDefault(sighting => sighting.FromDay < 0 || sighting.ToDay < sighting.FromDay || sighting.ToDay > LastDay || sighting.Plants < 1) is { } wrong)
        {
            throw new FormatException($"Sighting {wrong.Code} has no plants or doesn't fit into its season.");
        }

        return new Sightings(all.ToDictionary(sighting => sighting.Season));
    }

    /// <summary>The sighting of the season that a week of a region begins in, and the Monday on which it begins that year.</summary>
    internal (Sighting Sighting, DateOnly Start) Of(RegionParks region, DateOnly week)
    {
        var season = region.Calendar.On(week);
        var sighting = _bySeason[season.Season];
        var day = sighting.FromDay + new RandomSource(region.Region.Seed).NextIndex(season.Start.DayNumber, "sighting.day", sighting.ToDay - sighting.FromDay + 1);
        var from = season.Start.AddDays(day);
        return (sighting, from.AddDays((8 - (int)from.DayOfWeek) % 7));
    }

    private sealed record SightingsFile(string Description, IReadOnlyList<Sighting> Sightings);
}

/// <summary>Something to see for two weeks.</summary>
/// <param name="Code">Which it is.</param>
/// <param name="Season">When it comes.</param>
/// <param name="Name">What it is called.</param>
/// <param name="Description">What one sees, in a sentence.</param>
/// <param name="Founder">The code of the founder whose kind grows there.</param>
/// <param name="State">What the plants are doing.</param>
/// <param name="Plants">How many are drawn.</param>
/// <param name="IsOld">Whether they are as old as such plants get while they thrive.</param>
/// <param name="FromDay">The first day of the season on which it can begin, counted from 0.</param>
/// <param name="ToDay">The last one. It then waits for a Monday.</param>
public sealed record Sighting(
    string Code, Season Season, string Name, string Description, string Founder, GrownState State, int Plants, bool IsOld, int FromDay, int ToDay);
