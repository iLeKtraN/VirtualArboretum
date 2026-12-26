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

    }

    private static async Task<IResult> GetPlantAsync(
        Gardener gardener, GardenStore garden, PlantStore plants, PlantWorld world, SeedShelf shelf, CancellationToken stop)
    {
        if (await garden.FindCurrentPlantAsync(gardener.Id, stop) is not { } id || await plants.CatchUpAsync(id, stop) is not { } visit)
        {
            return Results.Ok(new CurrentPlant(null));
        }

        return Results.Ok(new CurrentPlant(await ViewAsync(gardener, garden, world, shelf, id, visit, stop)));
    }

    private static async Task<IResult> PlantAsync(
        PlantRequest request, Gardener gardener, GardenStore garden, PlantStore plants, WeatherWatch weather, PlantWorld world, SeedShelf shelf,
        CancellationToken stop)
    {
        if (!TryReadName(request.Name, out var name))
        {
            return NameProblem();
        }

        if (shelf.Find(request.Seed) is not { } seed)
        {
            return Results.Problem("There is no such seed.", statusCode: StatusCodes.Status400BadRequest);
        }

        if (request.Spot == Spot.Outdoors)
        {
            await weather.PrepareAsync(gardener.Id, stop);
        }

        // Never sent out: it settles whether the plant will have a mutated branch.
        var randomSeed = BinaryPrimitives.ReadInt64LittleEndian(RandomNumberGenerator.GetBytes(sizeof(long)));
        var result = await plants.PlantFounderAsync(gardener.Id, seed.Founder, randomSeed, name, request.Spot, isFromDrawer: seed.Season is not null, stop);
        return result.Outcome switch
        {
            PlantingOutcome.PlantIsAlive => Results.Problem("Your plant is still alive.", statusCode: StatusCodes.Status409Conflict),
            PlantingOutcome.NotInDrawer => Results.Problem("There is no such seed in your drawer.", statusCode: StatusCodes.Status409Conflict),
            PlantingOutcome.NoPlace => NoPlaceProblem(),
            PlantingOutcome.Planted => await GetPlantAsync(gardener, garden, plants, world, shelf, stop),
            _ => throw new InvalidOperationException($"Founder {seed.Founder} is on the shelf but not in the database."),
        };
    }

    private static async Task<IResult> CareAsync(
        CareRequest request, Gardener gardener, GardenStore garden, PlantStore plants, PlantWorld world, SeedShelf shelf, CancellationToken stop)
    {
        if (await garden.FindCurrentPlantAsync(gardener.Id, stop) is not { } id
            || await plants.RecordCareAsync(id, request.Action, request.RequestId, stop) is not { } result)
        {
            return Results.Problem("There is no plant yet.", statusCode: StatusCodes.Status404NotFound);
        }

        return Results.Ok(new CareAnswer(result.Outcome, await ViewAsync(gardener, garden, world, shelf, id, result.Visit, stop)));
    }

    private static async Task<IResult> MoveAsync(
        SpotRequest request, Gardener gardener, GardenStore garden, PlantStore plants, WeatherWatch weather, PlantWorld world, SeedShelf shelf,
        CancellationToken stop)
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
            _ => Results.Ok(new CurrentPlant(await ViewAsync(gardener, garden, world, shelf, id!.Value, result.Visit!, stop))), // a dead one shows that it is
        };
    }

    private static IResult NoPlaceProblem() => Results.Problem("Set your place on the map first.", statusCode: StatusCodes.Status409Conflict);

    private static async Task<IEnumerable<PastPlantView>> ListPastAsync(Gardener gardener, GardenStore garden, SeedShelf shelf, CancellationToken stop) =>
        (await garden.ListPastPlantsAsync(gardener.Id, stop)).Select(plant => PastPlantView.Create(plant, shelf));

    private static async Task<IResult> GetHistoryAsync(
        Guid id, Gardener gardener, GardenStore garden, NoteStore notes, GuessStore guesses, PlantWorld world, SeedShelf shelf, CancellationToken stop)
    {
        if (await garden.FindPlantAsync(gardener.Id, id, stop) is not { } plant || await garden.ReadHistoryAsync(gardener.Id, id, stop) is not { } history)
        {
            return Results.Problem("There is no such plant.", statusCode: StatusCodes.Status404NotFound);
        }

        return Results.Ok(new PlantHistory(
            PastPlantView.Create(plant, shelf),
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
        Gardener gardener, GardenStore garden, PlantWorld world, SeedShelf shelf, Guid id, PlantVisit visit, CancellationToken stop)
    {
        var summary = await garden.FindPlantAsync(gardener.Id, id, stop) ?? throw new InvalidOperationException("The plant has gone.");
        return PlantView.Create(summary, visit, world.CurrentRules, world.NameTrait, shelf);
    }
}

/// <summary>What to plant.</summary>
/// <param name="Seed">Which founder's seed, by its code. A seasonal one comes from the drawer.</param>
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
