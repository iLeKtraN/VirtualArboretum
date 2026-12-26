using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>The seed shelf and the drawer (docs/spec/phase-2.md, R25 to R30).</summary>
internal static class SeedRequests
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/seeds", (Gardener gardener, SeedStore seeds, CancellationToken stop) => seeds.ListAsync(gardener.Id, stop));
        api.MapPost("/seeds/{code}/take", TakeAsync);
    }

    private static async Task<IResult> TakeAsync(string code, Gardener gardener, SeedStore seeds, CancellationToken stop) =>
        await seeds.TakeAsync(gardener.Id, code, stop) switch
        {
            TakingOutcome.UnknownSeed => Results.Problem("There is no such seed.", statusCode: StatusCodes.Status404NotFound),
            TakingOutcome.AlwaysThere => Results.Problem("This seed is always there, so there is no need to keep one.", statusCode: StatusCodes.Status409Conflict),
            TakingOutcome.OutOfSeason => Results.Problem("This seed isn't on the shelf in this season. It comes back every year.", statusCode: StatusCodes.Status409Conflict),
            _ => Results.Ok(await seeds.ListAsync(gardener.Id, stop)),
        };
}
