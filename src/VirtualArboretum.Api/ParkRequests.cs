using VirtualArboretum.Environment.World;
using VirtualArboretum.Persistence.SqlServer;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Api;

/// <summary>
/// The living parks (docs/spec/phase-4.md, M37 to M42; ADR 0050, 0051 and 0053). Everybody can look at every park. Only who lives in its region can take seed
/// there and water it, and of the zone's other gardeners who says that they are there can water it that day. The same goes for identifying its crosses.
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
        api.MapPost("/parks/{region}/beds/{number:int}/water", WaterThereAsync);
        api.MapGet("/parks/{region}/journal", ReadJournalAsync);
        api.MapPost("/parks/{region}/plants/{id:guid}/identify", IdentifyAsync);
        api.MapPut("/parks/crosses/{id:guid}/name", NameCrossAsync);
        api.MapDelete("/parks/crosses/{id:guid}/name", TakeNameOffAsync);
        api.MapPut("/here", StayAsync);
        api.MapPut("/park/name", ShowNameAsync);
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

    private static async Task<IEnumerable<ParkEntryView>> ListAsync(Gardener gardener, Looking looking, CancellationToken stop)
    {
        var own = await looking.FindRegionAsync(gardener, stop);
        var stay = own is null ? null : await looking.FindStayAsync(gardener, own, stop);
        return (await looking.ListParksAsync(own, stop)).Select(park => new ParkEntryView(
            park.Region.Code, park.RegionName, park.Region == own?.Region, park.Region.Zone == own?.Region.Zone, park.Region == stay?.Region ? stay?.Until : null));
    }

    // In the park of another region, by who is there today.
    private static async Task<IResult> WaterThereAsync(
        string region, int number, ParkTapRequest request, Gardener gardener, PlantStore plants, Looking looking, CancellationToken stop)
    {
        var own = await looking.FindRegionAsync(gardener, stop);
        if (number is < 1 or > GardenPlace.ParkBeds || await looking.FindParkAsync(region, own, stop) is not { } park)
        {
            return NotThere();
        }

        if (!await looking.IsThereAsync(gardener, own, park, stop))
        {
            return Results.Problem("You can water this park while you are in its region.", statusCode: StatusCodes.Status409Conflict);
        }

        return await plants.WaterBedAsync(park, number, gardener.Id, request.RequestId, stop)
            ? Results.Ok(await looking.LookAsync(gardener, park, own, stop))
            : Results.Problem("This bed is still moist.", statusCode: StatusCodes.Status409Conflict);
    }

    // Who comes second, or asks again because the answer got lost, finds it identified already.
    private static async Task<IResult> IdentifyAsync(string region, Guid id, Gardener gardener, ZoneCrosses crosses, Looking looking, CancellationToken stop)
    {
        var own = await looking.FindRegionAsync(gardener, stop);
        if (await looking.FindParkAsync(region, own, stop) is not { } park || (await looking.LookAsync(gardener, park, own, stop)).Plants.FirstOrDefault(each => each.Id == id) is not { } plant)
        {
            return Results.Problem("There is no such plant in this living park.", statusCode: StatusCodes.Status404NotFound);
        }

        if (!await looking.IsThereAsync(gardener, own, park, stop))
        {
            return Results.Problem("You can identify a cross in this park while you are in its region.", statusCode: StatusCodes.Status409Conflict);
        }

        if (!plant.CanIdentify && plant.Cross is { IsIdentified: false })
        {
            return Results.Problem("It can be identified only while it is in flower.", statusCode: StatusCodes.Status409Conflict);
        }

        var (cross, isKindUnknown) = await crosses.IdentifyAsync(park, id, gardener.Id, stop);
        return Results.Ok(new ParkIdentifyAnswer(
            cross is null ? null : new NewCrossView(cross.Id, cross.Name), isKindUnknown, await looking.LookAsync(gardener, park, own, stop)));
    }

    private static async Task<IResult> NameCrossAsync(Guid id, NameRequest request, Gardener gardener, ZoneCrosses crosses, CancellationToken stop)
    {
        if (!PlantRequests.TryReadName(request.Name, out var name))
        {
            return PlantRequests.NameProblem();
        }

        return await crosses.RenameAsync(gardener.Id, id, name, stop) switch
        {
            NamingOutcome.Named => Results.NoContent(),
            NamingOutcome.NameIsTaken => Results.Problem($"Another cross in the parks of its zone or one of the kinds is already called {name}.", statusCode: StatusCodes.Status409Conflict),
            NamingOutcome.WasTakenOff => Results.Problem("The name that it had was taken off, and it keeps its made-up one.", statusCode: StatusCodes.Status409Conflict),
            _ => Results.Problem("There is no cross of that number that you were the first to identify.", statusCode: StatusCodes.Status404NotFound),
        };
    }

    private static async Task<IResult> TakeNameOffAsync(Guid id, Gardener gardener, ZoneCrosses crosses, CancellationToken stop) =>
        !gardener.Account.IsKeeper ? Results.Problem("Only the keeper of the arboretum can do that.", statusCode: StatusCodes.Status403Forbidden)
        : await crosses.TakeNameOffAsync(id, stop) ? Results.NoContent()
        : Results.Problem("There is no such cross.", statusCode: StatusCodes.Status404NotFound);

    private static async Task<IResult> ReadJournalAsync(
        string region, Gardener gardener, ParkLife life, PlantWorld world, SeedShelf shelf, Looking looking, CancellationToken stop)
    {
        var own = await looking.FindRegionAsync(gardener, stop);
        return await looking.FindParkAsync(region, own, stop) is { } park
            ? Results.Ok((await life.ReadJournalAsync(park, tellsNames: park.Region.Zone == own?.Region.Zone, stop)).Select(entry => ParkJournalView.Create(entry, world, shelf)))
            : NotThere();
    }

    // Only the number of the region comes here. The device works it out, as it does for the garden's place.
    private static async Task<IResult> StayAsync(StayRequest request, Gardener gardener, ParkLife life, Looking looking, CancellationToken stop)
    {
        if (await looking.FindRegionAsync(gardener, stop) is not { } own)
        {
            return NoPark();
        }

        Region? here = null;
        return (request.Region is null || Region.TryParse(request.Region, out here)) && await life.StayAsync(gardener.Id, own.Region, here, stop)
            ? Results.Ok(await ListAsync(gardener, looking, stop))
            : Results.Problem("That is no open region of your zone.", statusCode: StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> ShowNameAsync(ParkNameRequest request, Gardener gardener, ParkLife life, CancellationToken stop)
    {
        await life.ShowNameAsync(gardener.Id, request.Shows, stop);
        return Results.NoContent();
    }

    private static async Task<IResult> VisitAsync(string region, Gardener gardener, Looking looking, CancellationToken stop)
    {
        var own = await looking.FindRegionAsync(gardener, stop);
        return await looking.FindParkAsync(region, own, stop) is { } park ? Results.Ok(await looking.LookAsync(gardener, park, own, stop)) : NotThere();
    }

    private static IResult NotThere() => Results.Problem("There is no such living park or bed.", statusCode: StatusCodes.Status404NotFound);

    private static IResult NoPark() => Results.Problem("You need a place on the map in an open region first.", statusCode: StatusCodes.Status409Conflict);

    private static IResult NotYet() => Results.Problem(
        "The park can't begin just now, because the climate there can't be looked up. Try again later.", statusCode: StatusCodes.Status424FailedDependency);

    /// <summary>What every answer about a park needs.</summary>
    internal sealed class Looking(
        PlantStore plants, ParkLife life, ZoneCrosses crosses, PlaceStore places, FindStore finds, OpenRegions regions, PlantWorld world, SeedShelf shelf, TimeProvider clock)
    {
        /// <summary>The gardener's region. Null without a place, or while it isn't open.</summary>
        public async Task<RegionParks?> FindRegionAsync(Gardener gardener, CancellationToken stop) =>
            await places.FindAsync(gardener.Id, stop) is { } place ? regions.Find(Region.Of(place.Hexagon)) : null;

        /// <summary>
        /// The parks that somebody can look at: those of zones where all have begun, and their own. Otherwise one that has just begun would tell in which
        /// region of its zone somebody new lives (ADR 0051, 4B).
        /// </summary>
        public async Task<IReadOnlyList<LivingPark>> ListParksAsync(RegionParks? own, CancellationToken stop)
        {
            var all = await plants.ListParksAsync(stop);
            return [.. all.Where(park => park.Region == own?.Region || regions.InZoneOf(park.Region).All(region => all.Any(each => each.Region == region.Region)))];
        }

        /// <summary>One of those, by the number of its region.</summary>
        public async Task<LivingPark?> FindParkAsync(string region, RegionParks? own, CancellationToken stop) =>
            (await ListParksAsync(own, stop)).FirstOrDefault(park => park.Region.Code == region);

        /// <summary>In which other region of their zone the gardener is today.</summary>
        public Task<(Region Region, DateTimeOffset Until)?> FindStayAsync(Gardener gardener, RegionParks own, CancellationToken stop) =>
            life.FindStayAsync(gardener.Id, own.Region, stop);

        /// <summary>Whether the gardener lives in a park's region, or is there today.</summary>
        public async Task<bool> IsThereAsync(Gardener gardener, RegionParks? own, LivingPark park, CancellationToken stop) =>
            own is not null && (own.Region == park.Region || (await FindStayAsync(gardener, own, stop))?.Region == park.Region);

        /// <summary>The park by the gardener's own hour, as on a visit to a garden (R6).</summary>
        /// <param name="gardener">Who looks.</param>
        /// <param name="park">Which park.</param>
        /// <param name="home">The gardener's region, or null.</param>
        /// <param name="stop">Cancels the request.</param>
        public async Task<LivingParkView> LookAsync(Gardener gardener, LivingPark park, RegionParks? home, CancellationToken stop)
        {
            var own = home?.Region == park.Region ? home : null;
            var now = clock.GetUtcNow();
            var hour = StepGrid.AtOrBefore(now);
            var at = await places.FindOutdoorsAsync(gardener.Id, world, now, stop);
            var isDaylight = (at?.Environment.Sample(hour) ?? world.Greenhouse.Sample(hour)).IsDaylight;
            int? findsLeft = own is null ? null : await finds.CountFindsLeftAsync(gardener.Id, own, stop);
            var isInZone = home?.Region.Zone == park.Region.Zone;
            var stay = isInZone ? await life.FindStayAsync(gardener.Id, home!.Region, stop) : null;
            var canAct = own is not null || stay?.Region == park.Region;
            var seen = await plants.LookAtParkAsync(park, isDaylight, stop);
            var known = await crosses.ListAsync(park, stop);
            return LivingParkView.Create(seen, isDaylight, findsLeft, shelf, plant => ParkCrossView.Create(plant, known, gardener.Id, isInZone), canAct) with
            {
                IsInZone = isInZone,
                HereUntil = stay?.Region == park.Region ? stay?.Until : null,
                CanWater = canAct,
                ShowsName = await life.ShowsNameAsync(gardener.Id, stop),
                RegionsInZone = regions.InZoneOf(park.Region).Count,
            };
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
/// <param name="IsInZone">Whether it is in the gardener's zone, so that they can water it while they are there.</param>
/// <param name="HereUntil">Until when the gardener is there today, if they said so.</param>
internal sealed record ParkEntryView(string Region, string Name, bool IsOwn, bool IsInZone, DateTimeOffset? HereUntil);

/// <summary>In which region the gardener is today, or null if they are at home again.</summary>
/// <param name="Region">Its number, worked out on the device. Where exactly they are is never sent.</param>
internal sealed record StayRequest(string? Region);

/// <summary>Whether the gardener's name may stand in the journals of their zone's parks.</summary>
internal sealed record ParkNameRequest(bool Shows);

/// <summary>A line of a park's journal (ADR 0051, J10 to J12). What doesn't belong to its sort is null.</summary>
/// <param name="What">What it tells of.</param>
/// <param name="At">When. For a dry spell its beginning, and for care the end of its week.</param>
/// <param name="Kind">What flowered for the first time, or showed a trait first.</param>
/// <param name="IsCross">Whether that was a cross.</param>
/// <param name="Trait">The code of the hidden trait.</param>
/// <param name="TraitName">What it is called.</param>
/// <param name="EndedAt">When the dry spell ended, or null while it lasts.</param>
/// <param name="Week">The Monday of the week in which the zone's parks were cared for.</param>
/// <param name="Names">Who cared or identified it and lets their name be shown, in the order of the alphabet. Empty for who doesn't live in the zone.</param>
/// <param name="Others">How many others did.</param>
internal sealed record ParkJournalView(
    ParkEntryKind What, DateTimeOffset At, WildKindView? Kind, bool IsCross, string? Trait, string? TraitName, DateTimeOffset? EndedAt, DateOnly? Week,
    IReadOnlyList<string> Names, int Others)
{
    public static ParkJournalView Create(ParkEntry entry, PlantWorld world, SeedShelf shelf) => new(
        entry.What, entry.At, entry.Kind is null && entry.Cross is null ? null : WildKindView.Create(entry.Kind, entry.Cross, shelf), entry.Cross is not null,
        entry.Trait, entry.Trait is { } trait ? world.NameTrait(trait) : null, entry.EndedAt, entry.Week, entry.Names, entry.Others);
}

/// <summary>A living park as it looks now.</summary>
/// <param name="Region">The number of its region.</param>
/// <param name="Name">What the region is called.</param>
/// <param name="IsOwn">Whether the gardener lives in its region, and so can take seed there.</param>
/// <param name="IsDaylight">Whether it is drawn by day, by the gardener's own hour.</param>
/// <param name="FindsLeft">How many seeds the gardener can still take this week, here and in the wild together. Null in another region.</param>
/// <param name="Beds">Its four beds, each with eight places.</param>
/// <param name="Plants">What stands there, by bed and place.</param>
internal sealed record LivingParkView(
    string Region, string Name, bool IsOwn, bool IsDaylight, int? FindsLeft, IReadOnlyList<ParkBedView> Beds, IReadOnlyList<ParkPlantView> Plants)
{
    /// <summary>Whether it is in the gardener's zone. They can read there who looked after it.</summary>
    public bool IsInZone { get; init; }

    /// <summary>Whether the gardener can water it: always in their own region, and in another one of their zone while they are there.</summary>
    public bool CanWater { get; init; }

    /// <summary>Until when the gardener is there today, if they said so and live elsewhere.</summary>
    public DateTimeOffset? HereUntil { get; init; }

    /// <summary>Whether the gardener's name may stand in the journals of their zone's parks. Null until they have chosen.</summary>
    public bool? ShowsName { get; init; }

    /// <summary>How many open regions its zone has. With only one, a name there tells in which region somebody lives.</summary>
    public int RegionsInZone { get; init; }

    public static LivingParkView Create(
        SeenPark seen, bool isDaylight, int? findsLeft, SeedShelf shelf, Func<VisitedPlant, ParkCrossView?> describe, bool canAct) => new(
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
                pod.Flowering <= plant.LastRipeFlowering, findsLeft is null || pod.Flowering > plant.LastRipeFlowering ? 0 : Math.Max(0, pod.SeedsLeft - 1)))])
        {
            Cross = describe(plant),
            CanIdentify = canAct && plant.HasOpenFlower && describe(plant) is { IsIdentified: false },
        })]);
}

/// <summary>A bed of a living park.</summary>
/// <param name="Number">Which, from 1.</param>
/// <param name="HasStream">Whether it lies on the stream, which waters it once a week when it is dry.</param>
/// <param name="State">How moist it is. It can be watered unless it is moist.</param>
/// <param name="Soil">The soil of its eight places, as it is drawn.</param>
internal sealed record ParkBedView(int Number, bool HasStream, BedState State, IReadOnlyList<VisitedSoilView> Soil);

/// <summary>A plant in a living park. Nobody owns it, and it has no needs or name of its own to tell.</summary>
/// <param name="Id">Names it, and gives its picture its shape.</param>
/// <param name="Kind">What it is called: its kind, or the name of its cross.</param>
/// <param name="Bed">In which bed it stands.</param>
/// <param name="Number">Which place there, from 1 to 8 as in a garden outdoors.</param>
/// <param name="IsAlive">Whether it lives.</param>
/// <param name="Looks">What the picture is drawn from.</param>
/// <param name="Dna">The same in the plant language.</param>
/// <param name="Pods">Its pods.</param>
internal sealed record ParkPlantView(
    Guid Id, WildKindView? Kind, int Bed, int Number, bool IsAlive, PlantLooks Looks, PlantDna Dna, IReadOnlyList<ParkPodView> Pods)
{
    /// <summary>What is known of its cross, or null for a kind.</summary>
    public ParkCrossView? Cross { get; init; }

    /// <summary>Whether the gardener can identify its cross now: nobody in the zone has, it has an open flower, and they live there or are there today.</summary>
    public bool CanIdentify { get; init; }
}

/// <summary>A cross in a living park (ADR 0053). All parks of a zone know it by the same name.</summary>
/// <param name="Id">Names it, for giving it a name.</param>
/// <param name="IsIdentified">Whether somebody in the zone has identified it. Until then its name is a made-up one.</param>
/// <param name="SeedParent">The kind or cross that bore its first seeds here. Null until it is identified.</param>
/// <param name="PollenParent">The kind or cross that the pollen came from then. As for that.</param>
/// <param name="IsProposed">Whether its name can still change.</param>
/// <param name="IsOwnFind">Whether the gardener was the first to identify it.</param>
/// <param name="FoundBy">Who was, for the gardeners of its zone and only if they let their name be shown. Otherwise it was somebody.</param>
/// <param name="CanName">Whether the gardener can name it now.</param>
internal sealed record ParkCrossView(
    Guid Id, bool IsIdentified, string? SeedParent, string? PollenParent, bool IsProposed, bool IsOwnFind, string? FoundBy, bool CanName)
{
    public static ParkCrossView? Create(VisitedPlant plant, IReadOnlyDictionary<Guid, ZoneCross> known, long gardener, bool isInZone)
    {
        if (plant.Kind.Cross is not { } cross || !known.TryGetValue(cross.Id, out var inZone))
        {
            return null;
        }

        var (isIdentified, isOwnFind) = (inZone.IdentifiedAt is not null, inZone.FinderId == gardener);
        var isProposed = isIdentified && !inZone.WasNameTakenOff;
        return new ParkCrossView(
            inZone.Id, isIdentified, isIdentified ? cross.SeedParent : null, isIdentified ? cross.PollenParent : null, isProposed, isOwnFind,
            isInZone ? inZone.FinderName : null, isOwnFind && isProposed);
    }
}

/// <summary>What came of identifying a plant in a living park.</summary>
/// <param name="NewCross">The cross, to be named, if the gardener is the first. Null if somebody was before them.</param>
/// <param name="IsKindUnknown">Whether it goes back to a kind that the gardener doesn't know yet.</param>
/// <param name="Park">The park as it is then.</param>
internal sealed record ParkIdentifyAnswer(NewCrossView? NewCross, bool IsKindUnknown, LivingParkView Park);

/// <summary>A pod in a living park.</summary>
/// <param name="Id">Names it, for taking a seed.</param>
/// <param name="Flowering">In which flowering of the plant it began, from 1.</param>
/// <param name="IsOnBranch">Whether it is on the mutated branch.</param>
/// <param name="Flower">The flower that it grows on, or null.</param>
/// <param name="IsRipe">Whether its seeds can be taken.</param>
/// <param name="SeedsToTake">How many seeds can be taken from it, without the one that stays. Always 0 in another region's park.</param>
internal sealed record ParkPodView(Guid Id, int Flowering, bool IsOnBranch, FlowerView? Flower, bool IsRipe, int SeedsToTake);
