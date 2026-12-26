using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>Writing, changing and deleting notes about a plant (ADR 0028). They are read with its history.</summary>
internal static class NoteRequests
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapPut("/plants/{id:guid}/notes/{noteId:guid}", AddAsync);
        api.MapPatch("/plants/{id:guid}/notes/{noteId:guid}", EditAsync);
        api.MapDelete("/plants/{id:guid}/notes/{noteId:guid}", DeleteAsync);
    }

    private static async Task<IResult> AddAsync(Guid id, Guid noteId, NoteRequest request, Gardener gardener, NoteStore notes, CancellationToken stop) =>
        !TryRead(request.Text, out var text) ? TextProblem()
        : await notes.AddAsync(gardener.Id, id, noteId, text, stop) ? Results.NoContent()
        : NotFound("There is no such plant.");

    private static async Task<IResult> EditAsync(Guid id, Guid noteId, NoteRequest request, Gardener gardener, NoteStore notes, CancellationToken stop) =>
        !TryRead(request.Text, out var text) ? TextProblem()
        : await notes.EditAsync(gardener.Id, id, noteId, text, stop) ? Results.NoContent()
        : NotFound("There is no such note.");

    private static async Task<IResult> DeleteAsync(Guid id, Guid noteId, Gardener gardener, NoteStore notes, CancellationToken stop) =>
        await notes.DeleteAsync(gardener.Id, id, noteId, stop) ? Results.NoContent() : NotFound("There is no such note.");

    private static bool TryRead(string given, out string text)
    {
        text = given.ReplaceLineEndings("\n").Trim();
        return text.Length is > 0 and <= NoteStore.LongestNote && !text.Any(character => char.IsControl(character) && character is not ('\n' or '\t'));
    }

    private static IResult TextProblem() =>
        Results.Problem($"A note is plain text of 1 to {NoteStore.LongestNote} characters.", statusCode: StatusCodes.Status400BadRequest);

    private static IResult NotFound(string problem) => Results.Problem(problem, statusCode: StatusCodes.Status404NotFound);
}

/// <summary>What a note says.</summary>
internal sealed record NoteRequest(string Text);
