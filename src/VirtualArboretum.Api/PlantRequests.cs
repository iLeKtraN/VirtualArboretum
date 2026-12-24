using System.Buffers.Binary;
using System.Security.Cryptography;
using VirtualArboretum.Persistence.SqlServer;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Api;

/// <summary>Looking at, planting and caring for the plant (ADR 0023).</summary>
internal static class PlantRequests
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/plant", GetPlantAsync);
        api.MapPost("/plant", PlantAsync);
        api.MapPost("/plant/care", CareAsync);
        api.MapGet("/plants", ListPastAsync);
        api.MapGet("/plants/{id:guid}", GetHistoryAsync);
        api.MapGet("/seeds", (GardenStore garden, CancellationToken stop) => garden.ListFoundersAsync(stop));
    }

    private static async Task<IResult> GetPlantAsync(Gardener gardener, GardenStore garden, PlantStore plants, PlantWorld world, CancellationToken stop)
    {
        if (await garden.FindCurrentPlantAsync(gardener.Id, stop) is not { } id || await plants.CatchUpAsync(id, stop) is not { } visit)
        {
            return Results.Ok(new CurrentPlant(null));
        }

        return Results.Ok(new CurrentPlant(await ViewAsync(gardener, garden, world, id, visit, stop)));
    }

    private static async Task<IResult> PlantAsync(
        PlantRequest request, Gardener gardener, GardenStore garden, PlantStore plants, PlantWorld world, CancellationToken stop)
    {
        // Never sent out: it settles whether the plant will have a mutated branch.
        var seed = BinaryPrimitives.ReadInt64LittleEndian(RandomNumberGenerator.GetBytes(sizeof(long)));
        var result = await plants.PlantFounderAsync(gardener.Id, request.Seed, seed, stop);
        return result.Outcome switch
        {
            PlantingOutcome.PlantIsAlive => Results.Problem("Your plant is still alive.", statusCode: StatusCodes.Status409Conflict),
            PlantingOutcome.UnknownFounder => Results.Problem("There is no such seed.", statusCode: StatusCodes.Status400BadRequest),
            _ => await GetPlantAsync(gardener, garden, plants, world, stop),
        };
    }

    private static async Task<IResult> CareAsync(
        CareRequest request, Gardener gardener, GardenStore garden, PlantStore plants, PlantWorld world, CancellationToken stop)
    {
        if (await garden.FindCurrentPlantAsync(gardener.Id, stop) is not { } id
            || await plants.RecordCareAsync(id, request.Action, request.RequestId, stop) is not { } result)
        {
            return Results.Problem("There is no plant yet.", statusCode: StatusCodes.Status404NotFound);
        }

        return Results.Ok(new CareAnswer(result.Outcome, await ViewAsync(gardener, garden, world, id, result.Visit, stop)));
    }

    private static async Task<IEnumerable<PastPlantView>> ListPastAsync(Gardener gardener, GardenStore garden, CancellationToken stop) =>
        (await garden.ListPastPlantsAsync(gardener.Id, stop)).Select(PastPlantView.Create);

    private static async Task<IResult> GetHistoryAsync(Guid id, Gardener gardener, GardenStore garden, PlantWorld world, CancellationToken stop)
    {
        if (await garden.FindPlantAsync(gardener.Id, id, stop) is not { } plant || await garden.ReadHistoryAsync(gardener.Id, id, stop) is not { } history)
        {
            return Results.Problem("There is no such plant.", statusCode: StatusCodes.Status404NotFound);
        }

        return Results.Ok(new PlantHistory(PastPlantView.Create(plant), history.Select(entry => HistoryView.Create(entry, world.NameTrait))));
    }

    private static async Task<PlantView> ViewAsync(
        Gardener gardener, GardenStore garden, PlantWorld world, Guid id, PlantVisit visit, CancellationToken stop)
    {
        var summary = await garden.FindPlantAsync(gardener.Id, id, stop) ?? throw new InvalidOperationException("The plant has gone.");
        return PlantView.Create(summary, visit, world.CurrentRules, world.NameTrait);
    }
}

/// <summary>Which founder's seed to plant, by its code.</summary>
internal sealed record PlantRequest(string Seed);

/// <summary>What the gardener did.</summary>
/// <param name="Action">The action.</param>
/// <param name="RequestId">Made up by the page for each tap, so that sending it again doesn't count twice.</param>
internal sealed record CareRequest(CareAction Action, Guid RequestId);

/// <summary>The gardener's newest plant, or null if they never planted one.</summary>
internal sealed record CurrentPlant(PlantView? Plant);

/// <summary>What came of the care, and the plant after it.</summary>
internal sealed record CareAnswer(CareOutcome Outcome, PlantView Plant);

/// <summary>A plant and its history, newest first.</summary>
internal sealed record PlantHistory(PastPlantView Plant, IEnumerable<HistoryView> History);
