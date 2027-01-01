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
        api.MapGet("/plants/{id:guid}/family", ReadFamilyAsync);
        api.MapPost("/plants/{id:guid}/variety", NameLineAsync);
        api.MapPut("/varieties/{id:guid}/name", RenameVarietyAsync);
        api.MapGet("/herbarium", ReadHerbariumAsync);
    }

    private static async Task<IEnumerable<PastPlantView>> ListPastAsync(Gardener gardener, GardenStore garden, SeedShelf shelf, CancellationToken stop) =>
        (await garden.ListPastPlantsAsync(gardener.Id, stop)).Select(plant => PastPlantView.Create(plant, shelf));

    private static async Task<IResult> GetHistoryAsync(
        Guid id, Gardener gardener, GardenStore garden, NoteStore notes, GuessStore guesses, GiftStore gifts, PlantWorld world, SeedShelf shelf, CancellationToken stop)
    {
        if (await garden.FindPlantAsync(gardener.Id, id, stop) is not { } plant || await garden.ReadHistoryAsync(gardener.Id, id, stop) is not { } history)
        {
            return Results.Problem("There is no such plant.", statusCode: StatusCodes.Status404NotFound);
        }

        return Results.Ok(new PlantHistory(
            PastPlantView.Create(plant, shelf),
            await garden.FindOriginAsync(id, stop) is { } origin ? OriginView.Create(origin, shelf) : null,
            plant.Gift is { } giftId && (await gifts.ListAsync(gardener.Id, stop)).FirstOrDefault(each => each.Id == giftId) is { } gift ? GiftView.Create(gift, world.NameTrait, shelf) : null,
            plant.CanShowTo,
            history.Select(entry => HistoryView.Create(entry, world.NameTrait)),
            await notes.ListAsync(gardener.Id, id, stop),
            await guesses.ListAsync(gardener.Id, id, stop),
            await guesses.ListQuestionsAsync(gardener.Id, id, stop)));
    }

    private static async Task<IResult> GetReplayAsync(Guid id, Gardener gardener, GardenStore garden, PlantStore plants, CancellationToken stop)
    {
        if (await garden.FindPlantAsync(gardener.Id, id, stop) is not { } plant || await plants.ReplayAsync(id, stop) is not { } life)
        {
            return Results.Problem("There is no such plant.", statusCode: StatusCodes.Status404NotFound);
        }

        var budded = life.Moments.FirstOrDefault(moment => ShownLooks.HasHeads(moment.Looks))?.At ?? DateTimeOffset.MaxValue;
        return Results.Ok(new ReplayView(
            [.. Thin(life.Moments).Select(moment => moment with { Looks = ShownLooks.Of(plant, moment.Looks, moment.At >= budded) })],
            [.. (await garden.ListPodsThenAsync(gardener.Id, id, stop)).Select(ReplayPodView.Create)],
            life.IsExact));
    }

    /// <summary>
    /// Leaves out hours of a life of years, or its replay would be many megabytes (F35): what stays is about as much as an annual has. Every
    /// change of stage and the start and end of each sleep stay to the hour, and so do the last days, which the page plays back after an absence.
    /// </summary>
    internal static IEnumerable<PlantMoment> Thin(IReadOnlyList<PlantMoment> moments)
    {
        const int Enough = 1500, Recent = 10 * 24, Asleep = 7 * 24;
        var awake = moments.Count(moment => !IsAsleep(moment));
        var everyHours = Math.Max(1, (int)Math.Ceiling((double)awake / Enough));
        return moments.Where((moment, index) =>
            index % (IsAsleep(moment) ? Asleep : everyHours) == 0
            || index >= moments.Count - Recent
            || Differ(moment, moments[index - 1])
            || Differ(moment, moments[index + 1]));

        static bool Differ(PlantMoment one, PlantMoment other) => one.Stage != other.Stage || one.Flowering != other.Flowering || IsAsleep(one) != IsAsleep(other);

        static bool IsAsleep(PlantMoment moment) => moment.Looks.Bush is { IsAsleep: true };
    }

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

    // Those in the garden are caught up first, because a flower that opened since they were last saved counts too.
    private static async Task<IResult> ReadFamilyAsync(
        Guid id, Gardener gardener, GardenStore garden, PlantStore plants, Families families, GiftStore gifts, PlantWorld world, SeedShelf shelf, CancellationToken stop)
    {
        foreach (var plant in await garden.ListGardenAsync(gardener.Id, stop))
        {
            await plants.CatchUpAsync(plant.PublicId, stop);
        }

        if (await families.ReadAsync(gardener.Id, id, stop) is not { } family)
        {
            return Results.Problem("There is no such plant.", statusCode: StatusCodes.Status404NotFound);
        }

        var labels = family.Plants.Any(relative => relative.Plant.Gift is not null)
            ? (await gifts.ListAsync(gardener.Id, stop)).ToDictionary(gift => gift.Id, gift => GiftView.Create(gift, world.NameTrait, shelf))
            : [];
        return Results.Ok(new FamilyView([.. family.Plants.Select(relative => RelativeView.Create(relative, labels, world.NameTrait, shelf))], NameTraits(family.Line)));

        LineProgress? NameTraits(LineProgress? line) =>
            line is null ? null : line with { Waiting = [.. line.Waiting.Select(count => count with { Trait = world.NameTrait(count.Trait) })] };
    }

    private static async Task<IResult> NameLineAsync(Guid id, NameRequest request, Gardener gardener, Families families, CancellationToken stop) =>
        !TryReadName(request.Name, out var name) || name is null
            ? VarietyNameProblem()
            : Answer(await families.NameLineAsync(gardener.Id, id, name, stop), name);

    private static async Task<IResult> RenameVarietyAsync(Guid id, NameRequest request, Gardener gardener, Families families, CancellationToken stop) =>
        !TryReadName(request.Name, out var name) || name is null
            ? VarietyNameProblem()
            : Answer(await families.RenameAsync(gardener.Id, id, name, stop), name);

    private static IResult VarietyNameProblem() =>
        Results.Problem($"A variety needs a name of 1 to {LongestName} characters on one line.", statusCode: StatusCodes.Status400BadRequest);

    private static IResult Answer(VarietyOutcome outcome, string name) => outcome switch
    {
        VarietyOutcome.Named => Results.NoContent(),
        VarietyOutcome.NameIsTaken => Results.Problem($"Another variety is already called {name}.", statusCode: StatusCodes.Status409Conflict),
        VarietyOutcome.CameWithAGift => Results.Problem("It came with a gift and keeps its name.", statusCode: StatusCodes.Status409Conflict),
        VarietyOutcome.NotReady => Results.Problem("Its line can't be named now.", statusCode: StatusCodes.Status409Conflict),
        VarietyOutcome.NoSuchPlant => Results.Problem("There is no such plant.", statusCode: StatusCodes.Status404NotFound),
        _ => Results.Problem("There is no such variety.", statusCode: StatusCodes.Status404NotFound),
    };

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

/// <summary>
/// A plant with its history and the gardener's notes, both newest first, the gardener's guesses, and what can be guessed about it. Its origin
/// is null if it is from the shelf, the wild or somebody else, and its gift is the label that came with it from them.
/// </summary>
internal sealed record PlantHistory(
    PastPlantView Plant, OriginView? Origin, GiftView? Gift, string? CanShowTo, IEnumerable<HistoryView> History, IReadOnlyList<PlantNote> Notes, IReadOnlyList<PlantGuess> Guesses,
    IReadOnlyList<GuessKind> Questions);

/// <summary>A plant with its ancestors and offspring, three generations each way (F25).</summary>
/// <param name="Plants">All of them, the plant itself included.</param>
/// <param name="Line">How far its line is on its way to a name of its own, or null.</param>
internal sealed record FamilyView(IReadOnlyList<RelativeView> Plants, LineProgress? Line);

/// <summary>A plant in a family tree.</summary>
/// <param name="Plant">The plant.</param>
/// <param name="Parents">Its parents, or null for one from the shelf.</param>
/// <param name="Looks">How it looked in flower, or null if it hasn't flowered.</param>
/// <param name="Traits">What the hidden traits seen on it are called.</param>
/// <param name="Gift">The label of its seed, if somebody gave it. It has the parents, with which the tree ends there.</param>
internal sealed record RelativeView(PastPlantView Plant, Parents? Parents, PlantLooks? Looks, IReadOnlyList<string> Traits, GiftView? Gift)
{
    public static RelativeView Create(Relative relative, IReadOnlyDictionary<Guid, GiftView> gifts, Func<string, string> nameTrait, SeedShelf shelf) => new(
        PastPlantView.Create(relative.Plant, shelf), relative.Parents, relative.InFlower?.Looks, [.. relative.Traits.Select(nameTrait)],
        relative.Plant.Gift is { } gift ? gifts.GetValueOrDefault(gift) : null);
}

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
