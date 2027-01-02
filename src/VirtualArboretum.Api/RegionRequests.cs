using VirtualArboretum.Environment.World;
using VirtualArboretum.Persistence.SqlServer;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Api;

/// <summary>The part of the world that the gardener shares with others, and its parks and what grows wild there (docs/spec/phase-4.md, M1 to M10).</summary>
internal static class RegionRequests
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/region", GetAsync);
        api.MapGet("/region/wild", LookAroundAsync);
        api.MapPost("/region/wild/{number:int}/take", TakeAsync);
        api.MapGet("/seeds/found", ListFindsAsync);
    }

    private static async Task<CurrentRegion> GetAsync(Gardener gardener, PlaceStore places, OpenRegions regions, TimeProvider clock, CancellationToken stop) =>
        new(await places.FindAsync(gardener.Id, stop) is { } place ? RegionView.Create(Region.Of(place.Hexagon), regions, clock.GetUtcNow()) : null);

    private static async Task<CurrentWild> LookAroundAsync(Gardener gardener, FindStore finds, SeedShelf shelf, CancellationToken stop) =>
        new(await finds.LookAroundAsync(gardener.Id, stop) is { } week ? WildView.Create(week, shelf) : null);

    private static async Task<IResult> TakeAsync(int number, TakeRequest request, Gardener gardener, FindStore finds, SeedShelf shelf, CancellationToken stop) =>
        await finds.TakeAsync(gardener.Id, request.Week, number, stop) switch
        {
            FindingOutcome.NoneLeft => Results.Problem("You have taken three seeds this week. There are new plants on Monday.", statusCode: StatusCodes.Status409Conflict),
            FindingOutcome.WeekIsOver => Results.Problem("A new week has begun, and other plants grow there now.", statusCode: StatusCodes.Status409Conflict),
            FindingOutcome.NoSuchPlant => Results.Problem("There is no such plant.", statusCode: StatusCodes.Status404NotFound),
            FindingOutcome.NoOpenRegion => Results.Problem("Your region isn't open.", statusCode: StatusCodes.Status409Conflict),
            _ => Results.Ok(await ListFindsAsync(gardener, finds, shelf, stop)),
        };

    private static async Task<IEnumerable<FindView>> ListFindsAsync(Gardener gardener, FindStore finds, SeedShelf shelf, CancellationToken stop) =>
        (await finds.ListInDrawerAsync(gardener.Id, stop)).Select(find => new FindView(find.Id, WildKindView.Create(find.Kind, find.Cross, shelf), find.Found, find.Cross is not null));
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
            [.. parks.In(week).Select(ParkView.Create)]);
    }
}

/// <summary>A place where wild plants grow more densely.</summary>
internal sealed record ParkView(string Id, string Name, ParkType Type, double Latitude, double Longitude)
{
    public static ParkView Create(Park park) => new(park.Id, park.Name, park.Type, park.Latitude, park.Longitude);
}

/// <summary>What grows wild this week, or null without a place or while the region isn't open.</summary>
internal sealed record CurrentWild(WildView? Wild);

/// <summary>A week's wild plants.</summary>
/// <param name="WeekStarted">The Monday on which the week began. It is sent back when a seed is taken.</param>
/// <param name="FindsLeft">How many seeds can still be taken this week.</param>
/// <param name="Plants">All of them. Nothing says which are uncommon (X2).</param>
internal sealed record WildView(DateOnly WeekStarted, int FindsLeft, IReadOnlyList<WildPlantView> Plants)
{
    public static WildView Create(WildWeek week, SeedShelf shelf) => new(
        week.Week, week.FindsLeft,
        [.. week.Plants.Select(plant => new WildPlantView(
            plant.Number, plant.Park?.Id, WildKindView.Create(plant.Kind, plant.Cross, shelf), plant.State, plant.Looks, plant.Dna, plant.IsTaken, plant.Cross is not null, plant.IsFromPark,
            plant.BroughtFrom))]);
}

/// <summary>A wild plant.</summary>
/// <param name="Number">Which of the week's.</param>
/// <param name="Park">The id of its park, or null for the open country.</param>
/// <param name="Kind">What kind it is.</param>
/// <param name="State">What it is doing.</param>
/// <param name="Looks">What the picture is drawn from.</param>
/// <param name="Dna">The same in the plant language.</param>
/// <param name="IsTaken">Whether the gardener has taken a seed of it.</param>
/// <param name="IsCross">Whether it is a cross from the region's living park. Its name is then a made-up one, or the one it was given.</param>
/// <param name="IsFromPark">Whether its own seed came from the region's living park (ADR 0051, J5).</param>
/// <param name="BroughtFrom">What the region is called from which a bird brought its seed (ADR 0052), or null.</param>
internal sealed record WildPlantView(int Number, string? Park, WildKindView Kind, GrownState State, PlantLooks Looks, PlantDna Dna, bool IsTaken, bool IsCross, bool IsFromPark,
    string? BroughtFrom);

/// <summary>What a wild plant or find is called.</summary>
internal sealed record WildKindView(string Name, string? LatinName)
{
    public static WildKindView Create(KindName kind, SeedShelf shelf) => new(kind.Name, shelf.Find(kind.Code)?.LatinName);

    /// <summary>The same where it can be a cross, which has no Latin name.</summary>
    public static WildKindView Create(KindName? kind, string? cross, SeedShelf shelf) =>
        kind is null ? new(cross ?? throw new ArgumentException("It has no name.", nameof(cross)), null) : Create(kind, shelf);
}

/// <summary>Which week's plant to take a seed of, so that nobody gets another one at midnight on Sunday.</summary>
internal sealed record TakeRequest(DateOnly Week);

/// <summary>A seed from the wild in the drawer. What it will become isn't told (X3).</summary>
/// <param name="Id">Names it, for sowing and giving.</param>
/// <param name="Kind">What the plant was called that it was taken from.</param>
/// <param name="Found">Where and when.</param>
/// <param name="IsCross">Whether that was a cross.</param>
internal sealed record FindView(Guid Id, WildKindView Kind, FoundAt Found, bool IsCross);
