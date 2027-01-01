using VirtualArboretum.Environment.World;
using VirtualArboretum.Persistence.SqlServer;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Api;

/// <summary>
/// The living parks (docs/spec/phase-4.md, M37 to M39; ADR 0050). Everybody can look at every park. Only who lives in its region can water it and take
/// seed there.
/// </summary>
internal static class ParkRequests
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/park", GetOwnAsync);
        api.MapPost("/park/beds/{number:int}/water", WaterAsync);
        api.MapPost("/park/pods/{pod:guid}/take", TakeAsync);
        api.MapGet("/parks", ListAsync);
        api.MapGet("/parks/{region}", VisitAsync);
    }

    private static async Task<IResult> GetOwnAsync(Gardener gardener, ParkWatch watch, Looking looking, CancellationToken stop)
    {
        if (await looking.FindRegionAsync(gardener, stop) is not { } region)
        {
            return Results.Ok(new CurrentPark(null));
        }

        return await watch.FindOrBeginAsync(region, stop) is { } park ? Results.Ok(new CurrentPark(await looking.LookAsync(gardener, park, region, stop))) : NotYet();
    }

    private static async Task<IResult> WaterAsync(
        int number, ParkTapRequest request, Gardener gardener, ParkWatch watch, PlantStore plants, Looking looking, CancellationToken stop)
    {
        if (number is < 1 or > GardenPlace.ParkBeds)
        {
            return Results.Problem("There is no such bed.", statusCode: StatusCodes.Status404NotFound);
        }

        if (await looking.FindRegionAsync(gardener, stop) is not { } region)
        {
            return NoPark();
        }

        if (await watch.FindOrBeginAsync(region, stop) is not { } park)
        {
            return NotYet();
        }

        return await plants.WaterBedAsync(park, number, gardener.Id, request.RequestId, stop)
            ? Results.Ok(await looking.LookAsync(gardener, park, region, stop))
            : Results.Problem("This bed is still moist.", statusCode: StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> TakeAsync(
        Guid pod, ParkTapRequest request, Gardener gardener, ParkWatch watch, PlantStore plants, GiftStore gifts, PlantWorld world, Looking looking, CancellationToken stop)
    {
        if (await looking.FindRegionAsync(gardener, stop) is not { } region)
        {
            return NoPark();
        }

        if (await watch.FindOrBeginAsync(region, stop) is not { } park)
        {
            return NotYet();
        }

        var seen = await plants.LookAtParkAsync(park, isDaylight: true, stop);
        return await gifts.TakeFromParkAsync(seen, region, gardener.Id, pod, request.RequestId, world, stop) switch
        {
            ParkSeedOutcome.NoSuchPod => Results.Problem("There is no such ripe pod in the park.", statusCode: StatusCodes.Status404NotFound),
            ParkSeedOutcome.LastOne => Results.Problem("The last seed of a pod stays in the park.", statusCode: StatusCodes.Status409Conflict),
            ParkSeedOutcome.NoneLeft => Results.Problem("You have taken three seeds this week. You can take more on Monday.", statusCode: StatusCodes.Status409Conflict),
            _ => Results.Ok(await looking.LookAsync(gardener, park, region, stop)),
        };
    }

    private static async Task<IEnumerable<ParkEntryView>> ListAsync(Gardener gardener, PlantStore plants, Looking looking, CancellationToken stop)
    {
        var own = await looking.FindRegionAsync(gardener, stop);
        return (await plants.ListParksAsync(stop)).Select(park => new ParkEntryView(park.Region.Code, park.RegionName, park.Region == own?.Region));
    }

    private static async Task<IResult> VisitAsync(string region, Gardener gardener, PlantStore plants, Looking looking, CancellationToken stop)
    {
        if ((await plants.ListParksAsync(stop)).FirstOrDefault(each => each.Region.Code == region) is not { } park)
        {
            return Results.Problem("There is no living park there.", statusCode: StatusCodes.Status404NotFound);
        }

        var own = await looking.FindRegionAsync(gardener, stop);
        return Results.Ok(await looking.LookAsync(gardener, park, own?.Region == park.Region ? own : null, stop));
    }

    private static IResult NoPark() => Results.Problem("You need a place on the map in an open region first.", statusCode: StatusCodes.Status409Conflict);

    private static IResult NotYet() => Results.Problem(
        "The park can't begin just now, because the climate there can't be looked up. Try again later.", statusCode: StatusCodes.Status424FailedDependency);

    /// <summary>What every answer about a park needs.</summary>
    internal sealed class Looking(PlantStore plants, PlaceStore places, FindStore finds, OpenRegions regions, PlantWorld world, SeedShelf shelf, TimeProvider clock)
    {
        /// <summary>The gardener's region. Null without a place, or while it isn't open.</summary>
        public async Task<RegionParks?> FindRegionAsync(Gardener gardener, CancellationToken stop) =>
            await places.FindAsync(gardener.Id, stop) is { } place ? regions.Find(Region.Of(place.Hexagon)) : null;

        /// <summary>The park by the gardener's own hour, as on a visit to a garden (R6).</summary>
        /// <param name="gardener">Who looks.</param>
        /// <param name="park">Which park.</param>
        /// <param name="own">Its region if the gardener lives there, or null.</param>
        /// <param name="stop">Cancels the request.</param>
        public async Task<LivingParkView> LookAsync(Gardener gardener, LivingPark park, RegionParks? own, CancellationToken stop)
        {
            var now = clock.GetUtcNow();
            var hour = StepGrid.AtOrBefore(now);
            var at = await places.FindOutdoorsAsync(gardener.Id, world, now, stop);
            var isDaylight = (at?.Environment.Sample(hour) ?? world.Greenhouse.Sample(hour)).IsDaylight;
            int? findsLeft = own is null ? null : await finds.CountFindsLeftAsync(gardener.Id, own, stop);
            return LivingParkView.Create(await plants.LookAtParkAsync(park, isDaylight, stop), isDaylight, findsLeft, shelf);
        }
    }
}

/// <summary>A tap in the park.</summary>
/// <param name="RequestId">Made up by the page for each try, so that sending it again doesn't count twice.</param>
internal sealed record ParkTapRequest(Guid RequestId);

/// <summary>The park of the gardener's region, or null without a place or while the region isn't open.</summary>
internal sealed record CurrentPark(LivingParkView? Park);

/// <summary>A living park that can be looked at. It says nothing about who lives there.</summary>
/// <param name="Region">The number of its region.</param>
/// <param name="Name">What the region is called.</param>
/// <param name="IsOwn">Whether it is in the gardener's region.</param>
internal sealed record ParkEntryView(string Region, string Name, bool IsOwn);

/// <summary>A living park as it looks now.</summary>
/// <param name="Region">The number of its region.</param>
/// <param name="Name">What the region is called.</param>
/// <param name="IsOwn">Whether the gardener lives in its region, and so can water it and take seed there.</param>
/// <param name="IsDaylight">Whether it is drawn by day, by the gardener's own hour.</param>
/// <param name="FindsLeft">How many seeds the gardener can still take this week, here and in the wild together. Null in another region.</param>
/// <param name="Beds">Its four beds, each with eight places.</param>
/// <param name="Plants">What stands there, by bed and place.</param>
internal sealed record LivingParkView(
    string Region, string Name, bool IsOwn, bool IsDaylight, int? FindsLeft, IReadOnlyList<ParkBedView> Beds, IReadOnlyList<ParkPlantView> Plants)
{
    public static LivingParkView Create(SeenPark seen, bool isDaylight, int? findsLeft, SeedShelf shelf) => new(
        seen.Park.Region.Code, seen.Park.RegionName, findsLeft is not null, isDaylight, findsLeft,
        [.. seen.Beds.Select(bed => new ParkBedView(
            bed.Number, bed.HasStream, bed.State,
            [.. seen.Garden.Soil.Where(soil => soil.Place.Bed == bed.Number).OrderBy(soil => soil.Place.Number)
                .Select(soil => new VisitedSoilView(soil.Place.Number, Math.Round(soil.Moisture, 1), Math.Round(soil.Cover, 1)))]))],
        [.. seen.Garden.Plants.Select(plant => new ParkPlantView(
            plant.Id, plant.Kind.Name is { } kind ? new WildKindView(kind, shelf.Find(plant.Kind.Pure?.Code)?.LatinName) : null,
            plant.Place.Bed, plant.Place.Number, plant.IsAlive, plant.Looks, plant.Dna,
            [.. plant.Pods.Select(pod => new ParkPodView(
                pod.Id, pod.Flowering, pod.Site.IsOnBranch, pod.Site.Head is { } head ? new FlowerView(pod.Site.IsOnBranch, head) : null,
                pod.Flowering <= plant.LastRipeFlowering, findsLeft is null || pod.Flowering > plant.LastRipeFlowering ? 0 : Math.Max(0, pod.SeedsLeft - 1)))]))]);
}

/// <summary>A bed of a living park.</summary>
/// <param name="Number">Which, from 1.</param>
/// <param name="HasStream">Whether it lies on the stream, which waters it once a week when it is dry.</param>
/// <param name="State">How moist it is. It can be watered unless it is moist.</param>
/// <param name="Soil">The soil of its eight places, as it is drawn.</param>
internal sealed record ParkBedView(int Number, bool HasStream, BedState State, IReadOnlyList<VisitedSoilView> Soil);

/// <summary>A plant in a living park. Nobody owns it, and it has no needs or name of its own to tell.</summary>
/// <param name="Id">Names it, and gives its picture its shape.</param>
/// <param name="Kind">What kind it is, or null for a cross that nobody has identified.</param>
/// <param name="Bed">In which bed it stands.</param>
/// <param name="Number">Which place there, from 1 to 8 as in a garden outdoors.</param>
/// <param name="IsAlive">Whether it lives.</param>
/// <param name="Looks">What the picture is drawn from.</param>
/// <param name="Dna">The same in the plant language.</param>
/// <param name="Pods">Its pods.</param>
internal sealed record ParkPlantView(
    Guid Id, WildKindView? Kind, int Bed, int Number, bool IsAlive, PlantLooks Looks, PlantDna Dna, IReadOnlyList<ParkPodView> Pods);

/// <summary>A pod in a living park.</summary>
/// <param name="Id">Names it, for taking a seed.</param>
/// <param name="Flowering">In which flowering of the plant it began, from 1.</param>
/// <param name="IsOnBranch">Whether it is on the mutated branch.</param>
/// <param name="Flower">The flower that it grows on, or null.</param>
/// <param name="IsRipe">Whether its seeds can be taken.</param>
/// <param name="SeedsToTake">How many seeds can be taken from it, without the one that stays. Always 0 in another region's park.</param>
internal sealed record ParkPodView(Guid Id, int Flowering, bool IsOnBranch, FlowerView? Flower, bool IsRipe, int SeedsToTake);
