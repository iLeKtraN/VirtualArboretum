using VirtualArboretum.Environment.World;
using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>Where the gardener is, as a hexagon on the map (docs/spec/phase-2.md, R1 to R4).</summary>
internal static partial class PlaceRequests
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/place", GetAsync);
        api.MapPut("/place", SetAsync);
    }

    private static async Task<CurrentPlace> GetAsync(Gardener gardener, PlaceStore places, PlantWorld world, TimeProvider clock, CancellationToken stop) =>
        new(await places.FindAsync(gardener.Id, stop) is { } place
            ? PlaceView.Create(place, world, TimeZoneInfo.ConvertTime(clock.GetUtcNow(), await places.FindClockAsync(gardener.Id, world, stop)))
            : null);

    private static async Task<IResult> SetAsync(
        PlaceRequest request, Gardener gardener, PlaceStore places, PlantStore plants, PowerClimate climates, WeatherWatch weather, PlantWorld world,
        TimeProvider clock, ILogger<PlaceStore> log, CancellationToken stop)
    {
        if (!Hexagon.TryParse(request.Hexagon, out var hexagon))
        {
            return Results.Problem("That is not a place on the map.", statusCode: StatusCodes.Status400BadRequest);
        }

        if (!await places.HasClimateAsync(hexagon, stop))
        {
            try
            {
                await places.AddClimateAsync(hexagon, await climates.AskAsync(hexagon, DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime), stop), stop);
            }
            catch (ClimateUnavailableException problem)
            {
                LogNoClimate(log, problem.Message); // never the place
                return Results.Problem(
                    "The climate there can't be looked up just now. Try again later. The greenhouse works without it.",
                    statusCode: StatusCodes.Status424FailedDependency);
            }
        }

        await weather.PrepareAsync(hexagon, stop); // a plant outdoors goes there now, and one in the greenhouse may soon
        await plants.SetPlaceAsync(gardener.Id, hexagon, stop);
        return Results.Ok(await GetAsync(gardener, places, world, clock, stop));
    }

    [LoggerMessage(LogLevel.Warning, "No climate for a new place: {Problem}")]
    private static partial void LogNoClimate(ILogger log, string problem);
}

/// <summary>The number of a hexagon, worked out on the device.</summary>
internal sealed record PlaceRequest(string Hexagon);

/// <summary>The gardener's place, or null if they haven't set one.</summary>
internal sealed record CurrentPlace(PlaceView? Place);

/// <summary>A place and what is usual there.</summary>
/// <param name="Hexagon">Its number, for the map.</param>
/// <param name="Months">January to December.</param>
/// <param name="IsGrowingSeason">Whether a seed planted outdoors now would sprout.</param>
/// <param name="SeasonStarts">When the next season starts, or null if it is on now or never comes.</param>
internal sealed record PlaceView(string Hexagon, IReadOnlyList<ClimateMonth> Months, bool IsGrowingSeason, DateOnly? SeasonStarts)
{
    public static PlaceView Create(Place place, PlantWorld world, DateTimeOffset localNow)
    {
        var from = world.CurrentRules.Outdoors!.SeasonFrom;
        var today = DateOnly.FromDateTime(localNow.Date);
        var next = place.Climate.NextGrowingSeason(today, from);
        return new PlaceView(place.Hexagon.Code, place.Climate.Months, next == today, next == today ? null : next);
    }
}
