using VirtualArboretum.Persistence.SqlServer;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Api;

/// <summary>What is kept about each plant, in the garden or past (ADR 0023, 0028), and the herbarium.</summary>
internal static class PlantRequests
{
    private const int LongestName = 40; // as in dbo.plant

    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/plants", ListPastAsync);
        api.MapGet("/plants/{id:guid}", GetHistoryAsync);
        api.MapGet("/plants/{id:guid}/replay", GetReplayAsync);
        api.MapPut("/plants/{id:guid}/name", RenameAsync);
        api.MapGet("/herbarium", ReadHerbariumAsync);
    }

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
            await garden.FindOriginAsync(id, stop) is { } origin ? OriginView.Create(origin, shelf) : null,
            history.Select(entry => HistoryView.Create(entry, world.NameTrait)),
            await notes.ListAsync(gardener.Id, id, stop),
            await guesses.ListAsync(gardener.Id, id, stop)));
    }

    private static async Task<IResult> GetReplayAsync(Guid id, Gardener gardener, GardenStore garden, PlantStore plants, CancellationToken stop) =>
        await garden.FindPlantAsync(gardener.Id, id, stop) is { } plant && await plants.ReplayAsync(id, stop) is { } life
            ? Results.Ok(life with { Moments = [.. life.Moments.Select(moment => moment with { Looks = ShownLooks.Of(plant, moment.Looks) })] })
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
    internal static bool TryReadName(string? given, out string? name)
    {
        name = string.IsNullOrWhiteSpace(given) ? null : given.Trim();
        return name is null || (name.Length <= LongestName && !name.Any(char.IsControl));
    }

    internal static IResult NameProblem() =>
        Results.Problem($"A name is one line of at most {LongestName} characters.", statusCode: StatusCodes.Status400BadRequest);

    private static async Task<IEnumerable<SpecimenView>> ReadHerbariumAsync(
        Gardener gardener, Herbarium herbarium, SeedShelf shelf, CancellationToken stop) =>
        (await herbarium.ReadAsync(gardener.Id, stop)).Select(specimen => SpecimenView.Create(specimen, shelf));
}

/// <summary>A plant's new name, or null for none.</summary>
internal sealed record NameRequest(string? Name);

/// <summary>A plant with its history and the gardener's notes, both newest first, and the gardener's guesses. Its origin is null if it is from the shelf.</summary>
internal sealed record PlantHistory(
    PastPlantView Plant, OriginView? Origin, IEnumerable<HistoryView> History, IReadOnlyList<PlantNote> Notes, IReadOnlyList<PlantGuess> Guesses);

/// <summary>A pressed plant in the herbarium.</summary>
/// <param name="Group">What sort of thing it shows.</param>
/// <param name="Code">Which.</param>
/// <param name="Name">What that is called, for kinds and traits.</param>
/// <param name="LatinName">For kinds, if there is one.</param>
/// <param name="SeenAt">When it could first be seen.</param>
/// <param name="Plant">The first plant that showed it.</param>
/// <param name="Looks">How that plant looks pressed.</param>
internal sealed record SpecimenView(
    SpecimenGroup Group, string Code, string? Name, string? LatinName, DateTimeOffset SeenAt, PastPlantView Plant, PlantLooks Looks)
{
    public static SpecimenView Create(Specimen specimen, SeedShelf shelf)
    {
        var (plant, finding) = specimen;
        return new SpecimenView(
            finding.Group, finding.Code, finding.Name, finding.Group == SpecimenGroup.Kind ? shelf.Find(finding.Code)?.LatinName : null, finding.SeenAt,
            PastPlantView.Create(plant, shelf), ShownLooks.Of(plant, finding.Pressed.Looks));
    }
}
