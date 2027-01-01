using VirtualArboretum.Environment.World;
using VirtualArboretum.Persistence.SqlServer;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Api;

/// <summary>What there is to see in the region for two weeks, and the sightings in the gardener's journal (docs/spec/phase-4.md, M9).</summary>
internal static class SightingRequests
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/region/sighting", LookAsync);
        api.MapPut("/region/sighting/note", NoteAsync);
        api.MapGet("/sightings", ListAsync);
        api.MapPatch("/sightings/{id:guid}", EditAsync);
        api.MapDelete("/sightings/{id:guid}", DeleteAsync);
    }

    private static async Task<CurrentSighting> LookAsync(Gardener gardener, SightingStore sightings, SeedShelf shelf, CancellationToken stop) =>
        new(await sightings.LookAsync(gardener.Id, stop) is { } seen ? SightingView.Create(seen, shelf) : null);

    private static async Task<IResult> NoteAsync(SightingNoteRequest request, Gardener gardener, SightingStore sightings, CancellationToken stop) =>
        !TryRead(request.Text, out var text) ? NoteRequests.TextProblem()
        : await sightings.NoteAsync(gardener.Id, text, stop) ? Results.NoContent()
        : Results.Problem("There is nothing special to see right now.", statusCode: StatusCodes.Status409Conflict);

    private static Task<List<SightingNote>> ListAsync(Gardener gardener, SightingStore sightings, CancellationToken stop) => sightings.ListAsync(gardener.Id, stop);

    private static async Task<IResult> EditAsync(Guid id, SightingNoteRequest request, Gardener gardener, SightingStore sightings, CancellationToken stop) =>
        !TryRead(request.Text, out var text) ? NoteRequests.TextProblem()
        : await sightings.EditAsync(gardener.Id, id, text, stop) ? Results.NoContent()
        : NotFound();

    private static async Task<IResult> DeleteAsync(Guid id, Gardener gardener, SightingStore sightings, CancellationToken stop) =>
        await sightings.DeleteAsync(gardener.Id, id, stop) ? Results.NoContent() : NotFound();

    // Unlike a note about a plant, it can be without words.
    private static bool TryRead(string? given, out string? text)
    {
        text = null;
        if (string.IsNullOrWhiteSpace(given))
        {
            return true;
        }

        var isGood = NoteRequests.TryRead(given, out var read);
        text = read;
        return isGood;
    }

    private static IResult NotFound() => Results.Problem("There is no such sighting in your journal.", statusCode: StatusCodes.Status404NotFound);
}

/// <summary>What to write about a sighting. Null or empty for nothing.</summary>
internal sealed record SightingNoteRequest(string? Text = null);

/// <summary>What there is to see now, or null.</summary>
internal sealed record CurrentSighting(SightingView? Sighting);

/// <summary>A sighting. It can be looked at and noted, not taken.</summary>
/// <param name="Code">Which it is.</param>
/// <param name="Name">What it is called.</param>
/// <param name="Description">What one sees.</param>
/// <param name="Kind">The kind that grows there.</param>
/// <param name="Park">Where it is. The park is one of the region's.</param>
/// <param name="StartedAt">When it began.</param>
/// <param name="EndsAt">When it is over.</param>
/// <param name="Plants">What to draw.</param>
/// <param name="IsNoted">Whether it is in the gardener's journal.</param>
internal sealed record SightingView(
    string Code, string Name, string Description, WildKindView Kind, ParkView Park, DateTimeOffset StartedAt, DateTimeOffset EndsAt,
    IReadOnlyList<SightingPlantView> Plants, bool IsNoted)
{
    public static SightingView Create(SeenSighting seen, SeedShelf shelf) => new(
        seen.Sighting.Code, seen.Sighting.Name, seen.Sighting.Description, WildKindView.Create(seen.Kind, shelf), ParkView.Create(seen.Park), seen.StartedAt, seen.EndsAt,
        [.. seen.Plants.Select((plant, index) => new SightingPlantView(index + 1, plant.Looks, plant.Dna))], seen.IsNoted);
}

/// <summary>One of its plants.</summary>
internal sealed record SightingPlantView(int Number, PlantLooks Looks, PlantDna Dna);
