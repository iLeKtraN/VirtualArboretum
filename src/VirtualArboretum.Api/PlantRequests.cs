using System.Buffers.Binary;
using System.Security.Cryptography;
using VirtualArboretum.Persistence.SqlServer;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Api;

/// <summary>Looking at, planting and caring for the plant (ADR 0023).</summary>
internal static class PlantRequests
{
    private const int LongestName = 40; // as in dbo.plant

    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/plant", GetPlantAsync);
        api.MapPost("/plant", PlantAsync);
        api.MapPost("/plant/care", CareAsync);
        api.MapPost("/plant/spot", MoveAsync);
        api.MapGet("/plants", ListPastAsync);
        api.MapGet("/plants/{id:guid}", GetHistoryAsync);
        api.MapGet("/plants/{id:guid}/replay", GetReplayAsync);
        api.MapPut("/plants/{id:guid}/name", RenameAsync);
        api.MapGet("/seeds", (GardenStore garden, PlantWorld world, CancellationToken stop) => garden.ListFoundersAsync(world, stop));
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
        PlantRequest request, Gardener gardener, GardenStore garden, PlantStore plants, WeatherWatch weather, PlantWorld world, CancellationToken stop)
    {
        if (!TryReadName(request.Name, out var name))
        {
            return NameProblem();
        }

        if (request.Spot == Spot.Outdoors)
        {
            await weather.PrepareAsync(gardener.Id, stop);
        }

        // Never sent out: it settles whether the plant will have a mutated branch.
        var seed = BinaryPrimitives.ReadInt64LittleEndian(RandomNumberGenerator.GetBytes(sizeof(long)));
        var result = await plants.PlantFounderAsync(gardener.Id, request.Seed, seed, name, request.Spot, stop);
        return result.Outcome switch
        {
            PlantingOutcome.PlantIsAlive => Results.Problem("Your plant is still alive.", statusCode: StatusCodes.Status409Conflict),
            PlantingOutcome.UnknownFounder => Results.Problem("There is no such seed.", statusCode: StatusCodes.Status400BadRequest),
            PlantingOutcome.NoPlace => NoPlaceProblem(),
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

    private static async Task<IResult> MoveAsync(
        SpotRequest request, Gardener gardener, GardenStore garden, PlantStore plants, WeatherWatch weather, PlantWorld world, CancellationToken stop)
    {
        if (request.Spot == Spot.Outdoors)
        {
            await weather.PrepareAsync(gardener.Id, stop);
        }

        var id = await garden.FindCurrentPlantAsync(gardener.Id, stop);
        var result = id is { } plant ? await plants.MoveAsync(plant, request.Spot, stop) : new MoveResult(MoveOutcome.NoSuchPlant, null);
        return result.Outcome switch
        {
            MoveOutcome.NoSuchPlant => Results.Problem("There is no plant yet.", statusCode: StatusCodes.Status404NotFound),
            MoveOutcome.NoPlace => NoPlaceProblem(),
            _ => Results.Ok(new CurrentPlant(await ViewAsync(gardener, garden, world, id!.Value, result.Visit!, stop))), // a dead one shows that it is
        };
    }

    private static IResult NoPlaceProblem() => Results.Problem("Set your place on the map first.", statusCode: StatusCodes.Status409Conflict);

    private static async Task<IEnumerable<PastPlantView>> ListPastAsync(Gardener gardener, GardenStore garden, CancellationToken stop) =>
        (await garden.ListPastPlantsAsync(gardener.Id, stop)).Select(PastPlantView.Create);

    private static async Task<IResult> GetHistoryAsync(
        Guid id, Gardener gardener, GardenStore garden, NoteStore notes, GuessStore guesses, PlantWorld world, CancellationToken stop)
    {
        if (await garden.FindPlantAsync(gardener.Id, id, stop) is not { } plant || await garden.ReadHistoryAsync(gardener.Id, id, stop) is not { } history)
        {
            return Results.Problem("There is no such plant.", statusCode: StatusCodes.Status404NotFound);
        }

        return Results.Ok(new PlantHistory(
            PastPlantView.Create(plant),
            history.Select(entry => HistoryView.Create(entry, world.NameTrait)),
            await notes.ListAsync(gardener.Id, id, stop),
            await guesses.ListAsync(gardener.Id, id, stop)));
    }

    private static async Task<IResult> GetReplayAsync(Guid id, Gardener gardener, GardenStore garden, PlantStore plants, CancellationToken stop) =>
        await garden.FindPlantAsync(gardener.Id, id, stop) is not null && await plants.ReplayAsync(id, stop) is { } life
            ? Results.Ok(life)
            : Results.Problem("There is no such plant.", statusCode: StatusCodes.Status404NotFound);

    private static async Task<IResult> RenameAsync(Guid id, NameRequest request, Gardener gardener, GardenStore garden, CancellationToken stop)
    {
        if (!TryReadName(request.Name, out var name))
        {
            return NameProblem();
        }

        return await garden.RenamePlantAsync(gardener.Id, id, name, stop)
            ? Results.NoContent()
            : Results.Problem("There is no such plant.", statusCode: StatusCodes.Status404NotFound);
    }

    // Blank means no name.
    private static bool TryReadName(string? given, out string? name)
    {
        name = string.IsNullOrWhiteSpace(given) ? null : given.Trim();
        return name is null || (name.Length <= LongestName && !name.Any(char.IsControl));
    }

    private static IResult NameProblem() =>
        Results.Problem($"A name is one line of at most {LongestName} characters.", statusCode: StatusCodes.Status400BadRequest);

    private static async Task<PlantView> ViewAsync(
        Gardener gardener, GardenStore garden, PlantWorld world, Guid id, PlantVisit visit, CancellationToken stop)
    {
        var summary = await garden.FindPlantAsync(gardener.Id, id, stop) ?? throw new InvalidOperationException("The plant has gone.");
        return PlantView.Create(summary, visit, world.CurrentRules, world.NameTrait);
    }
}

/// <summary>What to plant.</summary>
/// <param name="Seed">Which founder's seed, by its code.</param>
/// <param name="Name">What to call the plant, or nothing.</param>
/// <param name="Spot">Where to plant it.</param>
internal sealed record PlantRequest(string Seed, string? Name = null, Spot Spot = Spot.Greenhouse);

/// <summary>Where to move the plant.</summary>
internal sealed record SpotRequest(Spot Spot);

/// <summary>A plant's new name, or null for none.</summary>
internal sealed record NameRequest(string? Name);

/// <summary>What the gardener did.</summary>
/// <param name="Action">The action.</param>
/// <param name="RequestId">Made up by the page for each tap, so that sending it again doesn't count twice.</param>
internal sealed record CareRequest(CareAction Action, Guid RequestId);

/// <summary>The gardener's newest plant, or null if they never planted one.</summary>
internal sealed record CurrentPlant(PlantView? Plant);

/// <summary>What came of the care, and the plant after it.</summary>
internal sealed record CareAnswer(CareOutcome Outcome, PlantView Plant);

/// <summary>A plant with its history and the gardener's notes, both newest first, and the gardener's guesses.</summary>
internal sealed record PlantHistory(
    PastPlantView Plant, IEnumerable<HistoryView> History, IReadOnlyList<PlantNote> Notes, IReadOnlyList<PlantGuess> Guesses);
