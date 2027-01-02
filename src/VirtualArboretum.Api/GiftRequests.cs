using System.Text.Json;
using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>Giving seeds, the gifts one got, and letting a seed go (docs/spec/phase-4.md, M23 to M27 and M29b; ADR 0048).</summary>
internal static class GiftRequests
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/gifts", ListAsync);
        api.MapPost("/gifts", GiveAsync);
        api.MapGet("/gifts/taking", async (Gardener gardener, GiftStore gifts, CancellationToken stop) => new TakingView(await gifts.TakesGiftsAsync(gardener.Id, stop)));
        api.MapPut("/gifts/taking", SetTakingAsync);
        api.MapGet("/gifts/people", async (Gardener gardener, GiftStore gifts, CancellationToken stop) =>
            (await gifts.ListTakersAsync(gardener.Id, stop)).Select(taker => new SeedTakerView(taker.Id, taker.Name)));
        api.MapPost("/seeds/let-go", LetGoAsync);
        api.MapPost("/plants/{id:guid}/show", ShowAsync);
    }

    private static async Task<IEnumerable<GiftsView>> ListAsync(Gardener gardener, GiftStore gifts, PlantWorld world, SeedShelf shelf, CancellationToken stop) =>
        (await gifts.ListAsync(gardener.Id, stop)).Where(gift => gift.InDrawer > 0).Select(gift => new GiftsView(GiftView.Create(gift, world.NameTrait, shelf), gift.InDrawer));

    private static async Task<IResult> SetTakingAsync(TakingRequest request, Gardener gardener, GiftStore gifts, CancellationToken stop)
    {
        if (request.IsOn && gardener.Account.Name is null)
        {
            return NeedsName();
        }

        await gifts.SetTakesGiftsAsync(gardener.Id, request.IsOn, stop);
        return Results.NoContent();
    }

    private static async Task<IResult> GiveAsync(GiftRequest request, Gardener gardener, GiftStore gifts, SeedShelf shelf, CancellationToken stop)
    {
        if (SourceOf(request.Pod, request.Seed, request.Find, request.Gift, shelf) is not { } seeds)
        {
            return NoSuchSeed();
        }

        if (request.Count is < 1 or > GiftStore.Most)
        {
            return Results.Problem($"You can give 1 to {GiftStore.Most} seeds at once.", statusCode: StatusCodes.Status400BadRequest);
        }

        if (gardener.Account.Name is null)
        {
            return NeedsName();
        }

        return await gifts.GiveAsync(gardener.Account, request.To, seeds, request.Count, request.RequestId, stop) switch
        {
            GivingOutcome.NotInDrawer => Results.Problem("There aren't so many of these seeds in your drawer.", statusCode: StatusCodes.Status409Conflict),
            GivingOutcome.NobodyThere => Results.Problem("There is nobody like that who takes seeds.", statusCode: StatusCodes.Status404NotFound),
            _ => Results.NoContent(),
        };
    }

    private static async Task<IResult> LetGoAsync(LetGoRequest request, Gardener gardener, GiftStore gifts, SeedShelf shelf, CancellationToken stop)
    {
        if (SourceOf(request.Pod, request.Seed, request.Find, request.Gift, shelf) is not { } seeds || request.Keep < 0)
        {
            return NoSuchSeed();
        }

        return await gifts.LetGoAsync(gardener.Id, seeds, request.Keep, stop)
            ? Results.NoContent()
            : Results.Problem("There is no such seed in your drawer.", statusCode: StatusCodes.Status404NotFound);
    }

    // Caught up first, because a flower that opened since the plant was last saved counts too.
    private static async Task<IResult> ShowAsync(Guid id, Gardener gardener, GardenStore garden, PlantStore plants, GiftStore gifts, CancellationToken stop)
    {
        if (await garden.FindPlantAsync(gardener.Id, id, stop) is { Place: not null })
        {
            await plants.CatchUpAsync(id, stop);
        }

        return await gifts.ShowFlowerAsync(gardener.Account, id, stop) switch
        {
            ShowingOutcome.NoSuchPlant => Results.Problem("There is no such plant.", statusCode: StatusCodes.Status404NotFound),
            ShowingOutcome.NothingToShow => Results.Problem("There is no flower of it to show, or nobody to show it to.", statusCode: StatusCodes.Status409Conflict),
            _ => Results.NoContent(),
        };
    }

    private static SeedSource? SourceOf(Guid? pod, string? seed, Guid? find, Guid? gift, SeedShelf shelf) =>
        new[] { pod is not null, seed is not null, find is not null, gift is not null }.Count(given => given) != 1 || (seed is not null && shelf.Find(seed) is null)
            ? null
            : new SeedSource(pod, seed, find, gift);

    private static IResult NoSuchSeed() => Results.Problem("There is no such seed.", statusCode: StatusCodes.Status400BadRequest);

    private static IResult NeedsName() => Results.Problem("Choose a name first, so that others know who you are.", statusCode: StatusCodes.Status409Conflict);
}

/// <summary>Whether others can give the gardener seeds.</summary>
/// <param name="IsOn">Null until they have chosen, so that the page can ask once. Until then nobody can.</param>
internal sealed record TakingView(bool? IsOn);

/// <summary>What the gardener chose.</summary>
internal sealed record TakingRequest(bool IsOn);

/// <summary>Somebody who can be given seeds.</summary>
/// <param name="Id">Names them.</param>
/// <param name="Name">Their name.</param>
internal sealed record SeedTakerView(Guid Id, string Name);

/// <summary>Seeds to give. Exactly one of <paramref name="Pod"/>, <paramref name="Seed"/>, <paramref name="Find"/> and <paramref name="Gift"/> says which.</summary>
/// <param name="To">To whom.</param>
/// <param name="RequestId">Made up by the page for each try, so that sending it again doesn't give twice.</param>
/// <param name="Count">How many, up to three.</param>
/// <param name="Pod">The pod that bred seeds came from.</param>
/// <param name="Seed">A seed of a season, by its founder's code.</param>
/// <param name="Find">A seed found in the wild.</param>
/// <param name="Gift">A gift, to give on.</param>
internal sealed record GiftRequest(Guid To, Guid RequestId, int Count = 1, Guid? Pod = null, string? Seed = null, Guid? Find = null, Guid? Gift = null);

/// <summary>Seeds to let go, said as for a gift.</summary>
/// <param name="Keep">How many stay in the drawer, so that sending it again lets no more go.</param>
internal sealed record LetGoRequest(int Keep = 0, Guid? Pod = null, string? Seed = null, Guid? Find = null, Guid? Gift = null);

/// <summary>The seeds of a gift in the drawer.</summary>
internal sealed record GiftsView(GiftView Gift, int InDrawer);

/// <summary>The label that came with a gift.</summary>
/// <param name="Id">Names the gift.</param>
/// <param name="Kind">What a plant from it is called after.</param>
/// <param name="Generation">As in an origin, and 0 for a seed that nobody bred.</param>
/// <param name="From">Who gave it, or null once they have left.</param>
/// <param name="GivenAt">When.</param>
/// <param name="Source">Whether it was bred, found or of a season.</param>
/// <param name="By">Who bred or found it, or null.</param>
/// <param name="PollinatedAt">When it was bred, or null.</param>
/// <param name="SeedParent">The plant that bore the pod, or null if nobody bred it.</param>
/// <param name="PollenParent">The plant that the pollen came from, which can be the same one, or null.</param>
/// <param name="IsPollenUnknown">Whether an insect brought the pollen and the giver didn't know from where.</param>
/// <param name="Found">Where it was found, or null.</param>
/// <param name="LivingPark">The region in whose living park it grew, or null. Nobody bred it then, and who took it there themselves got it from nobody.</param>
internal sealed record GiftView(
    Guid Id, KindView Kind, int Generation, string? From, DateTimeOffset GivenAt, GiftSource Source, string? By, DateTimeOffset? PollinatedAt, GiftParentView? SeedParent,
    GiftParentView? PollenParent, bool IsPollenUnknown, FoundAt? Found, string? LivingPark)
{
    public static GiftView Create(SeedGift gift, Func<string, string> nameTrait, SeedShelf shelf) => new(
        gift.Id, KindView.Create(gift.Kind, shelf)!, gift.Kind.Generation, gift.From, gift.GivenAt, gift.Source, gift.By, gift.PollinatedAt,
        GiftParentView.Create(gift.SeedParent, nameTrait), GiftParentView.Create(gift.PollenParent, nameTrait), gift.IsPollenUnknown, gift.Found, gift.LivingPark);
}

/// <summary>A parent on a label. Its plant can't be opened.</summary>
/// <param name="Id">Gives its picture the same shape as in its own garden.</param>
/// <param name="Name">What its gardener called it, or null.</param>
/// <param name="Kind">What kind it was.</param>
/// <param name="Looks">How it looked in flower, or null if it hadn't flowered.</param>
/// <param name="Traits">What the hidden traits seen on it are called.</param>
/// <param name="IsWild">Whether it was a wild plant, from which an insect brought the pollen.</param>
/// <param name="IsFromPark">The same for a plant of a living park. In which region isn't told (ADR 0051, J8).</param>
internal sealed record GiftParentView(Guid Id, string? Name, string? Kind, JsonElement? Looks, IReadOnlyList<string> Traits, bool IsWild, bool IsFromPark)
{
    public static GiftParentView? Create(GiftParent? parent, Func<string, string> nameTrait) =>
        parent is null ? null : new GiftParentView(parent.Id, parent.Name, parent.Kind, parent.Looks, [.. parent.Traits.Select(nameTrait)], parent.IsWild, parent.IsFromPark);
}
