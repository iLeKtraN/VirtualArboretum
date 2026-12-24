using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>Reading notices and choosing which ones to get (SPEC §7.6, ADR 0016).</summary>
internal static class NoticeRequests
{
    private const int LongestList = 100;

    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/notices", (Gardener gardener, NoticeStore notices, CancellationToken stop) => notices.ListAsync(gardener.Id, LongestList, stop));
        api.MapPost("/notices/read", MarkReadAsync);
        api.MapDelete("/notices/{id:guid}", DismissAsync);
        api.MapGet("/notices/settings", GetSettingsAsync);
        api.MapPut("/notices/settings", SaveSettingsAsync);
    }

    private static async Task<IResult> MarkReadAsync(ReadRequest request, Gardener gardener, NoticeStore notices, CancellationToken stop) =>
        await notices.MarkReadAsync(gardener.Id, request.NewestSeen, stop) ? Results.NoContent() : NotFound();

    private static async Task<IResult> DismissAsync(Guid id, Gardener gardener, NoticeStore notices, CancellationToken stop) =>
        await notices.DismissAsync(gardener.Id, id, stop) ? Results.NoContent() : NotFound();

    private static async Task<NoticeSettings> GetSettingsAsync(Gardener gardener, NoticeStore notices, CancellationToken stop) =>
        new(await notices.ReadOptionsAsync(stop), await notices.ListRulesAsync(gardener.Id, stop));

    private static async Task<IResult> SaveSettingsAsync(RulesRequest request, Gardener gardener, NoticeStore notices, CancellationToken stop)
    {
        if (FindProblem(request.Rules, await notices.ReadOptionsAsync(stop)) is { } problem)
        {
            return Results.Problem(problem, statusCode: StatusCodes.Status400BadRequest);
        }

        await notices.SaveRulesAsync(gardener.Id, request.Rules, stop);
        return Results.NoContent();
    }

    private static string? FindProblem(IReadOnlyList<NoticeRule> rules, NoticeOptions options)
    {
        foreach (var rule in rules)
        {
            if (options.Channels.All(channel => channel.Code != rule.Channel)
                || options.Levels.All(level => level.Code != rule.MinLevel)
                || (rule.Category is not null && options.Categories.All(category => category.Code != rule.Category))
                || (rule.Kind is not null && options.Kinds.All(kind => kind.Code != rule.Kind)))
            {
                return "A rule names a channel, level, category or kind that doesn't exist.";
            }

            if (rule.Category is not null && rule.Kind is not null)
            {
                return "A rule is for a category or a kind, not both.";
            }
        }

        return rules.DistinctBy(rule => (rule.Channel, rule.Category, rule.Kind)).Count() < rules.Count ? "Two rules are for the same thing." : null;
    }

    private static IResult NotFound() => Results.Problem("There is no such notice.", statusCode: StatusCodes.Status404NotFound);
}

/// <summary>The newest notice the gardener saw. It and all older ones are read.</summary>
internal sealed record ReadRequest(Guid NewestSeen);

/// <summary>What there is to choose from, and what the gardener chose.</summary>
internal sealed record NoticeSettings(NoticeOptions Options, IReadOnlyList<NoticeRule> Rules);

/// <summary>All the gardener's rules, in place of the ones before. An empty list goes back to the defaults.</summary>
internal sealed record RulesRequest(IReadOnlyList<NoticeRule> Rules);
