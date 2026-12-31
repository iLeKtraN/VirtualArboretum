using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>Guessing how a plant will do (ADR 0028). The guesses themselves are read with its history.</summary>
internal static class GuessRequests
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/plants/{id:guid}/guess-help", GetHelpAsync);
        api.MapPost("/plants/{id:guid}/guesses", GuessAsync);
    }

    private static async Task<IResult> GetHelpAsync(Guid id, Gardener gardener, GuessStore guesses, CancellationToken stop) =>
        await guesses.ReadHelpAsync(gardener.Id, id, stop) is { } help ? Results.Ok(help) : NoSuchPlant();

    private static async Task<IResult> GuessAsync(
        Guid id, PlantGuess guess, Gardener gardener, GardenStore garden, GuessStore guesses, CancellationToken stop)
    {
        if (await garden.FindPlantAsync(gardener.Id, id, stop) is not { } plant)
        {
            return NoSuchPlant();
        }

        if (!IsSensible(guess, DateOnly.FromDateTime(plant.PlantedAt.UtcDateTime)))
        {
            return Results.Problem(
                guess.Kind switch
                {
                    GuessKind.FirstFlower => "Guess a day after the plant was planted.",
                    GuessKind.FlowerColour => "Guess one of the colours.",
                    _ => $"Guess a whole number from 1 to {GuessStore.LargestNumber}.",
                },
                statusCode: StatusCodes.Status400BadRequest);
        }

        return await guesses.GuessAsync(gardener.Id, id, guess, stop) switch
        {
            GuessOutcome.Kept => Results.NoContent(),
            GuessOutcome.GuessedBefore => Results.Problem("You have already guessed that, and a guess can't be changed.", statusCode: StatusCodes.Status409Conflict),
            GuessOutcome.TooLate => Results.Problem("It is too late to guess, because the first buds have formed or the plant has died.", statusCode: StatusCodes.Status409Conflict),
            GuessOutcome.NotAsked => Results.Problem(
                guess.Kind == GuessKind.DaysLived ? "It lives for years, so its days aren't guessed." : "Its seed packet showed the colour of its flowers.",
                statusCode: StatusCodes.Status409Conflict),
            _ => NoSuchPlant(),
        };
    }

    // The day is the gardener's own, which can be one off from UTC.
    private static bool IsSensible(PlantGuess guess, DateOnly planted) => guess.Kind switch
    {
        GuessKind.FirstFlower => guess is { Date: { } date, Number: null, Colour: null }
            && date >= planted.AddDays(-1) && date <= planted.AddDays(GuessStore.LargestNumber),
        GuessKind.FlowerColour => guess is { Date: null, Number: null, Colour: not null },
        _ => guess is { Date: null, Number: >= 1 and <= GuessStore.LargestNumber, Colour: null },
    };

    private static IResult NoSuchPlant() => Results.Problem("There is no such plant.", statusCode: StatusCodes.Status404NotFound);
}
