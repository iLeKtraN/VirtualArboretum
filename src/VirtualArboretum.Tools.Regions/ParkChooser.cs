using VirtualArboretum.Environment.World;

namespace VirtualArboretum.Tools.Regions;

/// <summary>A place that could be a park.</summary>
/// <param name="Park">The place.</param>
/// <param name="Articles">In how many Wikipedias it has an article, and so how well known it is.</param>
internal sealed record Candidate(Park Park, int Articles);

/// <summary>Chooses a region's parks (ADR 0046, 1C): best known first, spread over the region, and not too many of one type.</summary>
internal static class ParkChooser
{
    /// <summary>How many it chooses, where there are so many. With 18 wild plants in parks each then has two.</summary>
    public const int Wanted = 9;

    // Left out by hand, where Wikidata doesn't say what is wrong.
    private static readonly HashSet<string> Never =
    [
        "Q953021", // Neverland Ranch: a private home
        "Q7199740", // Pixieland: gone since the 1970s
        "Q23427591", // Honor Mansion: an inn
    ];

    // Tried in this order, until there are enough. At last the type no longer matters.
    private static readonly (double KilometresApart, bool IsMixed)[] Tries = [(15, true), (8, true), (3, true), (3, false)];

    public static IReadOnlyList<Park> Choose(IEnumerable<Candidate> candidates)
    {
        var ranked = candidates.Where(candidate => !Never.Contains(candidate.Park.Id))
            .OrderByDescending(candidate => candidate.Articles)
            .ThenBy(candidate => candidate.Park.Id.Length).ThenBy(candidate => candidate.Park.Id, StringComparer.Ordinal) // the oldest entry
            .Select(candidate => candidate.Park).ToList();
        var chosen = new List<Park>();
        foreach (var (apart, isMixed) in Tries)
        {
            foreach (var park in ranked)
            {
                if (chosen.Count < Wanted
                    && (!isMixed || chosen.Count(other => other.Type == park.Type) < MostOf(park.Type))
                    && chosen.TrueForAll(other => other.Name != park.Name && Kilometres(other, park) >= apart))
                {
                    chosen.Add(park);
                }
            }
        }

        return chosen;
    }

    internal static double Kilometres(Park one, Park other)
    {
        var (a, b) = (double.DegreesToRadians(one.Latitude), double.DegreesToRadians(other.Latitude));
        var halfAcross = Math.Sin(double.DegreesToRadians(other.Longitude - one.Longitude) / 2);
        var halfUp = Math.Sin((b - a) / 2);
        return 2 * 6371 * Math.Asin(Math.Sqrt((halfUp * halfUp) + (Math.Cos(a) * Math.Cos(b) * halfAcross * halfAcross)));
    }

    private static int MostOf(ParkType type) => type switch
    {
        ParkType.Park or ParkType.Reserve => 3,
        ParkType.Garden or ParkType.ThemePark => 2,
        _ => 1,
    };
}
