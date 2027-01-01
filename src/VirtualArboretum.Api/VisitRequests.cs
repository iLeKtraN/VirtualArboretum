using VirtualArboretum.Persistence.SqlServer;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Api;

/// <summary>
/// Opening one's garden and looking at somebody else's (docs/spec/phase-4.md, M14 to M18; ADR 0047). A visit is only for looking: what it
/// answers has types of its own, so that nothing new about a plant reaches a visitor before somebody has decided that it may.
/// </summary>
internal static class VisitRequests
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/garden/open", async (Gardener gardener, VisitStore visits, CancellationToken stop) => new DoorView(await visits.IsOpenAsync(gardener.Id, stop)));
        api.MapPut("/garden/open", OpenAsync);
        api.MapPost("/garden/seen", SeeAsync);
        api.MapGet("/garden/as-visitor", LookAtOwnAsync);
        api.MapGet("/gardens", ListAsync);
        api.MapGet("/gardens/{id:guid}", VisitAsync);
        api.MapPut("/gardens/{id:guid}/follow", FollowAsync);
        api.MapDelete("/gardens/{id:guid}/follow", StopFollowingAsync);
    }

    private static async Task<IEnumerable<OpenGardenView>> ListAsync(Gardener gardener, VisitStore visits, FollowStore follows, CancellationToken stop)
    {
        var followed = await follows.ListAsync(gardener.Id, stop);
        return (await visits.ListOpenAsync(gardener.Id, stop)).Select(garden => new OpenGardenView(garden.Id, garden.Name, followed.Contains(garden.GardenerId)));
    }

    private static async Task<IResult> FollowAsync(Guid id, Gardener gardener, VisitStore visits, FollowStore follows, CancellationToken stop) =>
        (await visits.ListOpenAsync(gardener.Id, stop)).FirstOrDefault(garden => garden.Id == id) is { } open && await follows.FollowAsync(gardener.Account, open.GardenerId, stop)
            ? Results.NoContent()
            : NotOpen();

    // The same answer whether there is such a garden or not.
    private static async Task<IResult> StopFollowingAsync(Guid id, Gardener gardener, FollowStore follows, CancellationToken stop)
    {
        await follows.StopAsync(gardener.Id, id, stop);
        return Results.NoContent();
    }

    private static async Task<IResult> OpenAsync(DoorView request, Gardener gardener, VisitStore visits, CancellationToken stop)
    {
        if (request.IsOpen && gardener.Account.Name is null)
        {
            return Results.Problem("Choose a name first, so that others know whose garden it is.", statusCode: StatusCodes.Status409Conflict);
        }

        await visits.SetOpenAsync(gardener.Id, request.IsOpen, stop);
        return Results.NoContent();
    }

    private static async Task<IResult> SeeAsync(SeenRequest request, Gardener gardener, VisitStore visits, CancellationToken stop)
    {
        await visits.SeeAsync(gardener.Id, request.WorldTime, stop);
        return Results.NoContent();
    }

    private static async Task<IResult> LookAtOwnAsync(
        Gardener gardener, PlantStore plants, PlaceStore places, PlantWorld world, SeedShelf shelf, TimeProvider clock, CancellationToken stop) =>
        await LookAsync(gardener.Id, gardener.Account.Name, gardener, plants, places, world, shelf, clock, stop) is { } garden ? Results.Ok(garden) : TryAgain();

    // A closed garden gets the same answer as one that never was.
    private static async Task<IResult> VisitAsync(
        Guid id, Gardener gardener, VisitStore visits, PlantStore plants, PlaceStore places, PlantWorld world, SeedShelf shelf, TimeProvider clock, HttpContext context,
        CancellationToken stop)
    {
        if ((await visits.ListOpenAsync(gardener.Id, stop)).FirstOrDefault(garden => garden.Id == id) is not { } open)
        {
            return NotOpen();
        }

        if (await LookAsync(open.GardenerId, open.Name, gardener, plants, places, world, shelf, clock, stop) is not { } garden)
        {
            context.Response.Headers.RetryAfter = "60";
            return TryAgain();
        }

        await visits.TellAsync(open.GardenerId, gardener.Account, stop);
        return Results.Ok(garden);
    }

    // The whole garden goes by the visitor's own hour (Y8): by the sun at their place, or as in the greenhouse until they have one.
    private static async Task<VisitedGardenView?> LookAsync(
        long owner, string? name, Gardener visitor, PlantStore plants, PlaceStore places, PlantWorld world, SeedShelf shelf, TimeProvider clock, CancellationToken stop)
    {
        var now = clock.GetUtcNow();
        var hour = StepGrid.AtOrBefore(now);
        var at = await places.FindOutdoorsAsync(visitor.Id, world, now, stop);
        var isDaylight = (at?.Environment.Sample(hour) ?? world.Greenhouse.Sample(hour)).IsDaylight;
        return await plants.VisitAsync(owner, isDaylight, stop) is { } garden ? VisitedGardenView.Create(name, isDaylight, garden, shelf) : null;
    }

    private static IResult NotOpen() => Results.Problem("That garden isn't open.", statusCode: StatusCodes.Status404NotFound);

    private static IResult TryAgain() => Results.Problem(
        "This garden is still catching up. Try again in a minute.", statusCode: StatusCodes.Status503ServiceUnavailable);
}

/// <summary>Whether others can look at the garden.</summary>
internal sealed record DoorView(bool IsOpen);

/// <summary>What the gardener had on the screen.</summary>
/// <param name="WorldTime">The garden's <c>environment.worldTime</c>, so that a page that has stood still doesn't count for now.</param>
internal sealed record SeenRequest(DateTimeOffset WorldTime);

/// <summary>A garden that can be visited.</summary>
/// <param name="Id">Names it.</param>
/// <param name="Name">Whose it is.</param>
/// <param name="IsFollowed">Whether the gardener hears its news.</param>
internal sealed record OpenGardenView(Guid Id, string Name, bool IsFollowed);

/// <summary>Somebody's garden, as others may see it.</summary>
/// <param name="Name">Whose it is. Null only for one's own, before the keeper has a name.</param>
/// <param name="IsDaylight">Whether it is drawn by day, by the visitor's own hour.</param>
/// <param name="Plants">The plants, the greenhouse first and then by place.</param>
/// <param name="Soil">The soil outdoors, or none if the garden has no outdoors.</param>
internal sealed record VisitedGardenView(string? Name, bool IsDaylight, IReadOnlyList<VisitedPlantView> Plants, IReadOnlyList<VisitedSoilView> Soil)
{
    public static VisitedGardenView Create(string? name, bool isDaylight, VisitedGarden garden, SeedShelf shelf) => new(
        name, isDaylight,
        [.. garden.Plants.Select(plant => new VisitedPlantView(
            plant.Id, plant.Name, plant.Kind.Name is { } kind ? new WildKindView(kind, shelf.Find(plant.Kind.Pure?.Code)?.LatinName) : null,
            plant.Kind.Cross?.NamedBy, plant.Kind.Variety?.NamedBy, plant.Place.Spot, plant.Place.Number, plant.IsAlive, plant.Looks, plant.Dna,
            [.. plant.Pods.Select(pod => new VisitedPodView(pod.Flowering, pod.Site.IsOnBranch, pod.Site.Head is { } head ? new FlowerView(pod.Site.IsOnBranch, head) : null))]))],
        [.. garden.Soil.Select(soil => new VisitedSoilView(soil.Place.Number, Math.Round(soil.Moisture, 1), Math.Round(soil.Cover, 1)))]);
}

/// <summary>A plant in somebody else's garden.</summary>
/// <param name="Id">Names it, and gives its picture the same shape as for its owner.</param>
/// <param name="Name">What its owner calls it, or null.</param>
/// <param name="Kind">What kind it is, or null as for one's own.</param>
/// <param name="CrossNamedBy">Who named the cross that it is, if that wasn't the owner. That it was a gift isn't told (ADR 0048, G12).</param>
/// <param name="VarietyNamedBy">The same for its variety.</param>
/// <param name="Spot">Where it is.</param>
/// <param name="Number">Which place there, from 1.</param>
/// <param name="IsAlive">Whether it lives.</param>
/// <param name="Looks">What the picture is drawn from.</param>
/// <param name="Dna">The same in the plant language.</param>
/// <param name="Pods">Where it bears pods.</param>
internal sealed record VisitedPlantView(
    Guid Id, string? Name, WildKindView? Kind, string? CrossNamedBy, string? VarietyNamedBy, Spot Spot, int Number, bool IsAlive, PlantLooks Looks, PlantDna Dna, IReadOnlyList<VisitedPodView> Pods);

/// <summary>Where a pod grows.</summary>
/// <param name="Flowering">In which flowering of the plant it began, from 1.</param>
/// <param name="IsOnBranch">Whether it is on the mutated branch.</param>
/// <param name="Flower">The flower that it grows on, or null for a pod from before that was kept.</param>
internal sealed record VisitedPodView(int Flowering, bool IsOnBranch, FlowerView? Flower);

/// <summary>The soil of one place outdoors as it is drawn, in steps of a tenth.</summary>
/// <param name="Number">Which place, from 1.</param>
/// <param name="Moisture">How dark it is from water.</param>
/// <param name="LeafCover">How much of it fallen leaves cover.</param>
internal sealed record VisitedSoilView(int Number, double Moisture, double LeafCover);
