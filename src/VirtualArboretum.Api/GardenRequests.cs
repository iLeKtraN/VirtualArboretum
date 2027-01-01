using System.Buffers.Binary;
using System.Security.Cryptography;
using VirtualArboretum.Persistence.SqlServer;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Api;

/// <summary>Looking at the garden, and planting, caring for, moving, crossing and clearing what stands in it (docs/spec/phase-3.md, F1 to F20).</summary>
internal static class GardenRequests
{
    public static void Map(RouteGroupBuilder api)
    {
        var garden = api.MapGroup("/garden");
        garden.MapGet("", GetAllAsync);
        garden.MapPost("", PlantAsync);
        garden.MapPost("/care", CareForAllAsync);
        garden.MapGet("/{id:guid}", GetAsync);
        garden.MapPost("/{id:guid}/care", CareAsync);
        garden.MapPost("/{id:guid}/place", MoveAsync);
        garden.MapPost("/{id:guid}/pollen", PollinateAsync);
        garden.MapPost("/{id:guid}/identify", IdentifyAsync);
        garden.MapPost("/{id:guid}/pods/{pod:guid}/seeds", KeepSeedsAsync);
        garden.MapDelete("/{id:guid}", ClearAsync);
        garden.MapGet("/ground", ListGroundAsync);
        garden.MapPost("/ground/{pod:guid}/seeds", PickUpSeedsAsync);
        garden.MapPut("/soil/{number:int}", ChangeSoilAsync);
    }

    private static async Task<GardenView> GetAllAsync(
        Gardener gardener, GardenStore garden, PlantStore plants, PlaceStore places, PlantWorld world, SeedShelf shelf, TimeProvider clock,
        CancellationToken stop)
    {
        await plants.TurnDaysAsync(gardener.Id, stop); // plants come and go by themselves
        var visits = new Dictionary<Guid, PlantVisit>();
        foreach (var plant in await garden.ListGardenAsync(gardener.Id, stop))
        {
            if (await plants.CatchUpAsync(plant.PublicId, stop) is { } visit)
            {
                visits.Add(plant.PublicId, visit);
            }
        }

        // Read again, because a plant can have died on the way here.
        var pods = await garden.ListPodsAsync(gardener.Id, cancellationToken: stop);
        var standing = (await garden.ListGardenAsync(gardener.Id, stop))
            .Where(plant => visits.ContainsKey(plant.PublicId))
            .OrderBy(plant => plant.Place!.Value.Spot)
            .ThenBy(plant => plant.Place!.Value.Number)
            .ToList();
        var views = standing.Select(plant => PlantView.Create(plant, visits[plant.PublicId], pods[plant.PublicId], world.CurrentRules, world.NameTrait, shelf));
        var now = clock.GetUtcNow();
        var outdoors = await places.FindOutdoorsAsync(gardener.Id, world, now, stop);
        var water = standing.Where(plant => visits[plant.PublicId].Seen.IsAlive).ToDictionary(plant => plant.Place!.Value, plant => visits[plant.PublicId].Seen.State.Needs.Hydration);
        var soil = (await plants.FindSoilAsync(gardener.Id, stop)).Select(place => SoilView.Create(place, water.TryGetValue(place.Place, out var level) ? level : null));
        return new GardenView([.. views], outdoors is not null, EnvironmentView.Create(world, outdoors, now), [.. soil]);
    }

    private static async Task<IResult> GetAsync(
        Guid id, Gardener gardener, GardenStore garden, PlantStore plants, PlantWorld world, SeedShelf shelf, CancellationToken stop) =>
        await IsInGardenAsync(gardener, garden, id, stop) && await plants.CatchUpAsync(id, stop) is { } visit
            ? Results.Ok(new StandingPlant(await ViewAsync(gardener, garden, world, shelf, id, visit, stop)))
            : NoSuchPlant();

    private static async Task<IResult> PlantAsync(
        PlantRequest request, Gardener gardener, GardenStore garden, PlantStore plants, SeedStore seeds, WeatherWatch weather, PlantWorld world, SeedShelf shelf,
        CancellationToken stop)
    {
        if (!PlantRequests.TryReadName(request.Name, out var name))
        {
            return PlantRequests.NameProblem();
        }

        var seed = shelf.Find(request.Seed);
        if (new[] { request.Seed is not null, request.Pod is not null, request.Find is not null, request.Gift is not null }.Count(given => given) != 1 || request.Seed is null == seed is not null)
        {
            return Results.Problem("There is no such seed.", statusCode: StatusCodes.Status400BadRequest);
        }

        if (request.Sapling && seed?.SaplingSeason is null)
        {
            return Results.Problem("There is no such sapling.", statusCode: StatusCodes.Status400BadRequest);
        }

        if (request.Sapling && !await seeds.HasSaplingAsync(gardener.Id, seed!.Founder, stop))
        {
            return Results.Problem("The sapling isn't on the shelf now.", statusCode: StatusCodes.Status409Conflict);
        }

        if (request.Spot == Spot.Outdoors)
        {
            await weather.PrepareAsync(gardener.Id, stop);
        }

        // Never sent out: it settles whether the plant will have a mutated branch.
        var randomSeed = BinaryPrimitives.ReadInt64LittleEndian(RandomNumberGenerator.GetBytes(sizeof(long)));
        var result = request.Find is { } find ? await plants.PlantFoundAsync(gardener.Id, find, randomSeed, name, request.Spot, request.Number, stop)
            : request.Gift is { } gift ? await plants.PlantGivenAsync(gardener.Id, gift, randomSeed, name, request.Spot, request.Number, stop)
            : seed is null ? await plants.PlantBredAsync(gardener.Id, request.Pod!.Value, randomSeed, name, request.Spot, request.Number, stop)
            : await plants.PlantFounderAsync(
                gardener.Id, seed.Founder, randomSeed, name, request.Spot, isFromDrawer: seed.Season is not null, request.Number,
                request.Sapling ? PlantStart.Sapling : PlantStart.Seed, stop);
        return result.Outcome switch
        {
            PlantingOutcome.PlaceIsTaken => PlaceIsTaken(request.Number),
            PlantingOutcome.NotInDrawer => Results.Problem("There is no such seed in your drawer.", statusCode: StatusCodes.Status409Conflict),
            PlantingOutcome.NoPlace => NoPlaceOnMap(),
            PlantingOutcome.Planted => await GetAsync(result.PublicId!.Value, gardener, garden, plants, world, shelf, stop),
            _ => throw new InvalidOperationException($"Founder {request.Seed} is on the shelf but not in the database."),
        };
    }

    private static async Task<IResult> CareAsync(
        Guid id, CareRequest request, Gardener gardener, GardenStore garden, PlantStore plants, PlantWorld world, SeedShelf shelf, CancellationToken stop) =>
        await IsInGardenAsync(gardener, garden, id, stop) && await plants.RecordCareAsync(id, request.Action, request.RequestId, stop) is { } result
            ? Results.Ok(new CareAnswer(result.Outcome, await ViewAsync(gardener, garden, world, shelf, id, result.Visit, stop)))
            : NoSuchPlant();

    private static async Task<IResult> CareForAllAsync(CareRequest request, Gardener gardener, PlantStore plants, CancellationToken stop) =>
        request.Action is CareAction.Water or CareAction.Feed
            ? Results.Ok(new CareForAllAnswer(await plants.CareForAllAsync(gardener.Id, request.Action, request.RequestId, stop)))
            : Results.Problem("Only water and food can be given to all plants at once.", statusCode: StatusCodes.Status400BadRequest);

    private static async Task<IResult> MoveAsync(
        Guid id, MoveRequest request, Gardener gardener, GardenStore garden, PlantStore plants, WeatherWatch weather, PlantWorld world, SeedShelf shelf,
        CancellationToken stop)
    {
        if (!await IsInGardenAsync(gardener, garden, id, stop))
        {
            return NoSuchPlant();
        }

        // A plant that is in the place asked for may come outdoors in exchange.
        if (request.Spot == Spot.Outdoors || request.Number is not null)
        {
            await weather.PrepareAsync(gardener.Id, stop);
        }

        var result = await plants.MoveAsync(id, request.Spot, request.Number, stop);
        return result.Outcome switch
        {
            MoveOutcome.NoSuchPlant => NoSuchPlant(),
            MoveOutcome.NoPlace => NoPlaceOnMap(),
            MoveOutcome.PlaceIsTaken => PlaceIsTaken(request.Number),
            MoveOutcome.TooTall => Refused(request.Spot == Spot.Greenhouse
                ? "It is too tall for the greenhouse."
                : "The plant there is too tall for the greenhouse, so they can't change places."),
            _ => Results.Ok(new StandingPlant(await ViewAsync(gardener, garden, world, shelf, id, result.Visit!, stop))), // a dead one shows that it is
        };
    }

    private static async Task<IResult> PollinateAsync(
        Guid id, PollenRequest request, Gardener gardener, GardenStore garden, PlantStore plants, CrossStore crosses, PlantWorld world, SeedShelf shelf,
        CancellationToken stop)
    {
        var outcome = await plants.PollinateAsync(
            gardener.Id, new FlowerChoice(id, request.OnBranch, request.Flower, request.Flowering), new FlowerChoice(request.From, request.FromBranch), request.RequestId, stop);
        return outcome switch
        {
            PollinationOutcome.NoOpenFlower => Refused(request.Flower is null ? "It has no open flower there now." : "That flower can't get pollen any more."),
            PollinationOutcome.FlowerHasPod => Refused(request.Flower is null ? "All of its open flowers bear a pod already." : "That flower bears a pod already."),
            PollinationOutcome.NoPollen => Refused("The flower that the pollen should come from isn't open now."),
            PollinationOutcome.PodsAreFull => Refused("It bears four pods, and more at once is too much for it."),
            PollinationOutcome.NoSuchPlant => NoSuchPlant(),
            _ => await plants.CatchUpAsync(id, stop) is { } visit
                ? Results.Ok(new PollenAnswer(
                    outcome, NewCrossView.Create(await crosses.FindNewAsync(id, request.RequestId, stop)), await ViewAsync(gardener, garden, world, shelf, id, visit, stop)))
                : NoSuchPlant(),
        };
    }

    // Asked again because the answer got lost, there is nothing left to identify, and the page shows the name anyway.
    private static async Task<IResult> IdentifyAsync(
        Guid id, Gardener gardener, GardenStore garden, PlantStore plants, CrossStore crosses, PlantWorld world, SeedShelf shelf, TimeProvider clock,
        CancellationToken stop)
    {
        if (!await IsInGardenAsync(gardener, garden, id, stop) || await plants.CatchUpAsync(id, stop) is not { } visit)
        {
            return NoSuchPlant();
        }

        if (!visit.HasOpenFlower && !visit.HasOpenFlowerOnBranch)
        {
            return Results.Problem("It can be identified only while it is in flower.", statusCode: StatusCodes.Status409Conflict);
        }

        var (cross, isKindUnknown) = await crosses.IdentifyAsync(gardener.Id, id, clock.GetUtcNow(), stop);
        return Results.Ok(new IdentifyAnswer(NewCrossView.Create(cross), isKindUnknown, await ViewAsync(gardener, garden, world, shelf, id, visit, stop)));
    }

    private static async Task<IResult> KeepSeedsAsync(
        Guid id, Guid pod, SeedsRequest request, Gardener gardener, GardenStore garden, PlantStore plants, PlantWorld world, SeedShelf shelf,
        CancellationToken stop)
    {
        if (!HasGoodSeeds(request))
        {
            return NoGoodSeeds();
        }

        return await plants.KeepSeedsAsync(gardener.Id, id, pod, request.Seeds, stop) switch
        {
            KeepingOutcome.NotRipe => Results.Problem("The pod isn't ripe.", statusCode: StatusCodes.Status409Conflict),
            KeepingOutcome.NoSuchPod => Results.Problem("There is no such pod in your garden.", statusCode: StatusCodes.Status404NotFound),
            _ => await GetAsync(id, gardener, garden, plants, world, shelf, stop),
        };
    }

    private static async Task<IEnumerable<FallenSeedsView>> ListGroundAsync(Gardener gardener, PlantStore plants, SeedStore seeds, SeedShelf shelf, CancellationToken stop)
    {
        await plants.TurnDaysAsync(gardener.Id, stop);
        return (await seeds.ListOnGroundAsync(gardener.Id, stop)).Select(fallen => FallenSeedsView.Create(fallen, shelf));
    }

    private static async Task<IResult> PickUpSeedsAsync(
        Guid pod, SeedsRequest request, Gardener gardener, PlantStore plants, SeedStore seeds, SeedShelf shelf, CancellationToken stop) =>
        !HasGoodSeeds(request) ? NoGoodSeeds()
            : await plants.PickUpSeedsAsync(gardener.Id, pod, request.Seeds, stop) ? Results.Ok(await ListGroundAsync(gardener, plants, seeds, shelf, stop))
            : Results.Problem("Those seeds don't lie there any more.", statusCode: StatusCodes.Status404NotFound);

    private static bool HasGoodSeeds(SeedsRequest request) => request.Seeds.Count > 0 && request.Seeds.All(number => number is >= 1 and <= 3);

    private static IResult NoGoodSeeds() => Results.Problem("Choose from the three seeds in the pod.", statusCode: StatusCodes.Status400BadRequest);

    private static async Task<IResult> ChangeSoilAsync(int number, SoilRequest request, Gardener gardener, PlantStore plants, CancellationToken stop) =>
        !GardenPlace.All.Contains(new GardenPlace(Spot.Outdoors, number)) ? Results.Problem("There is no such place.", statusCode: StatusCodes.Status404NotFound)
            : await plants.LetSeedsComeUpAsync(gardener.Id, number, request.SeedsComeUp, stop) ? Results.NoContent()
            : NoPlaceOnMap();

    private static async Task<IResult> ClearAsync(Guid id, Gardener gardener, GardenStore garden, PlantStore plants, CancellationToken stop) =>
        await IsInGardenAsync(gardener, garden, id, stop) && await plants.ClearAsync(id, stop) ? Results.NoContent() : NoSuchPlant();

    private static async Task<bool> IsInGardenAsync(Gardener gardener, GardenStore garden, Guid id, CancellationToken stop) =>
        await garden.FindPlantAsync(gardener.Id, id, stop) is { Place: not null };

    private static IResult NoSuchPlant() => Results.Problem("There is no such plant in your garden.", statusCode: StatusCodes.Status404NotFound);

    private static IResult NoPlaceOnMap() => Results.Problem("Set your place on the map first.", statusCode: StatusCodes.Status409Conflict);

    private static IResult Refused(string why) => Results.Problem(why, statusCode: StatusCodes.Status409Conflict);

    private static IResult PlaceIsTaken(int? number) => Results.Problem(
        number is null ? "Every place there is taken." : "That place isn't free.", statusCode: StatusCodes.Status409Conflict);

    private static async Task<PlantView> ViewAsync(
        Gardener gardener, GardenStore garden, PlantWorld world, SeedShelf shelf, Guid id, PlantVisit visit, CancellationToken stop)
    {
        var summary = await garden.FindPlantAsync(gardener.Id, id, stop) ?? throw new InvalidOperationException("The plant has gone.");
        return PlantView.Create(summary, visit, (await garden.ListPodsAsync(gardener.Id, id, stop))[id], world.CurrentRules, world.NameTrait, shelf);
    }
}

/// <summary>What to plant.</summary>
/// <param name="Seed">Which founder's seed, by its code. A seasonal one comes from the drawer.</param>
/// <param name="Name">What to call the plant, or nothing.</param>
/// <param name="Spot">Where to plant it.</param>
/// <param name="Number">Which place there, or nothing for the first free one.</param>
/// <param name="Pod">Instead of <paramref name="Seed"/>: the pod that a bred seed in the drawer came from.</param>
/// <param name="Sapling">Whether to plant <paramref name="Seed"/> as a sapling, while the shelf has one.</param>
/// <param name="Find">Instead of <paramref name="Seed"/>: a seed found in the wild.</param>
/// <param name="Gift">Instead of <paramref name="Seed"/>: a seed of a gift.</param>
internal sealed record PlantRequest(
    string? Seed = null, string? Name = null, Spot Spot = Spot.Greenhouse, int? Number = null, Guid? Pod = null, bool Sapling = false, Guid? Find = null, Guid? Gift = null);

/// <summary>Pollen to put on a plant.</summary>
/// <param name="From">The plant it comes from, which can be the same one.</param>
/// <param name="RequestId">Made up by the page for each try, so that sending it again doesn't count twice.</param>
/// <param name="OnBranch">Whether it goes on a flower of the mutated branch.</param>
/// <param name="FromBranch">Whether it comes from the other plant's mutated branch.</param>
/// <param name="Flower">The number of the flower that gets it, from <c>openFlowers.forPollen</c>, or null for the oldest that can.</param>
/// <param name="Flowering">The plant's <c>flowering</c> when the flower was chosen, or null to not check it.</param>
internal sealed record PollenRequest(Guid From, Guid RequestId, bool OnBranch = false, bool FromBranch = false, int? Flower = null, int? Flowering = null);

/// <summary>What came of the pollen, and the plant after it.</summary>
/// <param name="Outcome">Whether a pod forms.</param>
/// <param name="NewCross">The cross that its seeds are, if the garden had none like it before.</param>
/// <param name="Plant">The plant.</param>
internal sealed record PollenAnswer(PollinationOutcome Outcome, NewCrossView? NewCross, PlantView Plant);

/// <summary>The cross that a plant turned out to be, and the plant after it.</summary>
/// <param name="NewCross">The cross, or null if it was identified before or can't be yet.</param>
/// <param name="IsKindUnknown">Whether its other parent is of a kind that the gardener hasn't met, so that it can't be identified yet (docs/spec/phase-4.md, M33).</param>
/// <param name="Plant">The plant.</param>
internal sealed record IdentifyAnswer(NewCrossView? NewCross, bool IsKindUnknown, PlantView Plant);

/// <summary>A cross that can be named now.</summary>
/// <param name="Id">Names it.</param>
/// <param name="Name">The name that was made up for it.</param>
internal sealed record NewCrossView(Guid Id, string Name)
{
    public static NewCrossView? Create(CrossName? cross) => cross is null ? null : new NewCrossView(cross.Id, cross.Name);
}

/// <summary>Seeds to keep, by their number in the pod, from 1 to 3.</summary>
internal sealed record SeedsRequest(IReadOnlyList<int> Seeds);

/// <summary>The seeds of one pod that lie on the ground outdoors.</summary>
/// <param name="Origin">Where they come from.</param>
/// <param name="Seeds">Their numbers in the pod, from 1 to 3.</param>
/// <param name="FellAt">When they fell.</param>
/// <param name="RotsAt">When those that are left rot. Until then they can be picked up, unless they have come up.</param>
internal sealed record FallenSeedsView(OriginView Origin, IReadOnlyList<int> Seeds, DateTimeOffset FellAt, DateTimeOffset RotsAt)
{
    public static FallenSeedsView Create(FallenSeeds fallen, SeedShelf shelf) =>
        new(OriginView.Create(fallen.Origin, shelf), fallen.Seeds, fallen.FellAt, fallen.RotsAt);
}

/// <summary>What the gardener wants of a place outdoors.</summary>
/// <param name="SeedsComeUp">Whether seeds on the ground may come up there when it is free.</param>
internal sealed record SoilRequest(bool SeedsComeUp);

/// <summary>Where to move a plant.</summary>
/// <param name="Spot">In the greenhouse or outdoors.</param>
/// <param name="Number">Which place there, or nothing for the first free one. A living plant there comes to where this one was.</param>
internal sealed record MoveRequest(Spot Spot, int? Number = null);

/// <summary>What the gardener did.</summary>
/// <param name="Action">The action.</param>
/// <param name="RequestId">Made up by the page for each tap, so that sending it again doesn't count twice.</param>
internal sealed record CareRequest(CareAction Action, Guid RequestId);

/// <summary>What stands in the garden, the greenhouse first and then by place.</summary>
/// <param name="Plants">The plants, dead ones that haven't been cleared included.</param>
/// <param name="HasPlace">Whether the gardener has set a place on the map, without which nothing can be outdoors.</param>
/// <param name="Environment">The hour that the plants live in.</param>
/// <param name="Soil">The soil of each place outdoors, by number, or none without a place on the map (ADR 0044).</param>
internal sealed record GardenView(IReadOnlyList<PlantView> Plants, bool HasPlace, EnvironmentView Environment, IReadOnlyList<SoilView> Soil);

/// <summary>The soil of one place outdoors. All numbers but the first are shares from 0 to 1.</summary>
/// <param name="Number">Which place, from 1.</param>
/// <param name="Moisture">How moist it is now. With a living plant on it, that is the plant's water.</param>
/// <param name="Food">How much food it holds, of the most it can.</param>
/// <param name="LeafCover">How much of the ground fallen leaves cover.</param>
/// <param name="SlowerDrying">By how much shade, leaves and roots together slow its drying today.</param>
/// <param name="SeedsComeUp">Whether seeds on the ground may come up there when it is free.</param>
internal sealed record SoilView(int Number, double Moisture, double Food, double LeafCover, double SlowerDrying, bool SeedsComeUp)
{
    public static SoilView Create(PlaceSoil soil, double? plantWater) => new(
        soil.Place.Number, Round(Math.Min(1, plantWater ?? soil.Moisture)), Round(soil.Food), Round(soil.Cover), Round(soil.SlowerDrying), soil.SeedsComeUp);

    private static double Round(double share) => Math.Round(share, 3);
}

/// <summary>One plant in the garden.</summary>
internal sealed record StandingPlant(PlantView Plant);

/// <summary>What came of the care, and the plant after it.</summary>
internal sealed record CareAnswer(CareOutcome Outcome, PlantView Plant);

/// <summary>How many plants got some.</summary>
internal sealed record CareForAllAnswer(int Plants);
