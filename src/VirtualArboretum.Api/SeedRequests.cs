using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>The seed shelf, the drawer and the names of crosses (docs/spec/phase-2.md, R25 to R30, and docs/spec/phase-3.md, F20, F21 and F24).</summary>
internal static class SeedRequests
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/seeds", (Gardener gardener, SeedStore seeds, CancellationToken stop) => seeds.ListAsync(gardener.Id, stop));
        api.MapPost("/seeds/{code}/take", TakeAsync);
        api.MapGet("/seeds/bred", ListBredAsync);
        api.MapPut("/crosses/{id:guid}/name", NameCrossAsync);
    }

    private static async Task<IEnumerable<BredSeedsView>> ListBredAsync(Gardener gardener, SeedStore seeds, SeedShelf shelf, CancellationToken stop) =>
        (await seeds.ListBredAsync(gardener.Id, stop)).Select(bred => new BredSeedsView(OriginView.Create(bred.Origin, shelf), bred.InDrawer));

    private static async Task<IResult> NameCrossAsync(Guid id, NameRequest request, Gardener gardener, CrossStore crosses, CancellationToken stop)
    {
        if (!PlantRequests.TryReadName(request.Name, out var name))
        {
            return PlantRequests.NameProblem();
        }

        return await crosses.RenameAsync(gardener.Id, id, name, stop) switch
        {
            NamingOutcome.NameIsTaken => Results.Problem($"Another cross or one of the kinds is already called {name}.", statusCode: StatusCodes.Status409Conflict),
            NamingOutcome.CameWithAGift => Results.Problem("It came with a gift and keeps its name. What you breed from it is yours to name.", statusCode: StatusCodes.Status409Conflict),
            NamingOutcome.NoSuchCross => Results.Problem("There is no such cross.", statusCode: StatusCodes.Status404NotFound),
            _ => Results.NoContent(),
        };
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

/// <summary>The seeds of one pod in the drawer.</summary>
internal sealed record BredSeedsView(OriginView Origin, int InDrawer);
