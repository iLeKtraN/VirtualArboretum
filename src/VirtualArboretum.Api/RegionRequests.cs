using VirtualArboretum.Environment.World;
using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>The part of the world that the gardener shares with others, and its parks (docs/spec/phase-4.md, M1 to M3).</summary>
internal static class RegionRequests
{
    public static void Map(RouteGroupBuilder api) => api.MapGet("/region", GetAsync);

    private static async Task<CurrentRegion> GetAsync(Gardener gardener, PlaceStore places, OpenRegions regions, TimeProvider clock, CancellationToken stop) =>
        new(await places.FindAsync(gardener.Id, stop) is { } place ? RegionView.Create(Region.Of(place.Hexagon), regions, clock.GetUtcNow()) : null);
}

/// <summary>Every region that has been opened: one file for each in <c>regions/</c>.</summary>
internal sealed class OpenRegions(IEnumerable<RegionParks> regions)
{
    private readonly Dictionary<Region, RegionParks> _regions = regions.ToDictionary(parks => parks.Region);

    /// <summary>A region's parks, or null if it isn't open yet.</summary>
    public RegionParks? Find(Region region) => _regions.GetValueOrDefault(region);
}

/// <summary>The gardener's region, or null if they haven't set a place.</summary>
internal sealed record CurrentRegion(RegionView? Region);

/// <summary>A region as the map shows it. It says nothing about who lives there.</summary>
/// <param name="Code">The number of its H3 cell of size 3, whose outline the map draws.</param>
/// <param name="IsOpen">Whether it has been opened. If not, there is nothing else to tell yet (ADR 0046, X8).</param>
/// <param name="Name">What it is called.</param>
/// <param name="WeekStarted">The Monday on which its week began.</param>
/// <param name="NextWeekAt">When the next week begins: Monday at midnight in its own time (X1).</param>
/// <param name="Parks">Its parks this week, best known first.</param>
internal sealed record RegionView(
    string Code, bool IsOpen, string? Name, DateOnly? WeekStarted, DateTimeOffset? NextWeekAt, IReadOnlyList<ParkView> Parks)
{
    public static RegionView Create(Region region, OpenRegions regions, DateTimeOffset now)
    {
        if (regions.Find(region) is not { } parks)
        {
            return new RegionView(region.Code, false, null, null, null, []);
        }

        var week = parks.WeekAt(now);
        return new RegionView(
            region.Code, true, parks.Name, week, parks.StartOf(week.AddDays(7)),
            [.. parks.In(week).Select(park => new ParkView(park.Id, park.Name, park.Type, park.Latitude, park.Longitude))]);
    }
}

/// <summary>A place where wild plants grow more densely.</summary>
internal sealed record ParkView(string Id, string Name, ParkType Type, double Latitude, double Longitude);
