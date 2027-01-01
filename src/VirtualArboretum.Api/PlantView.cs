using VirtualArboretum.Environment.World;
using System.Text.Json.Nodes;
using VirtualArboretum.Persistence.SqlServer;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Rules;
using VirtualArboretum.Plant.Core.State;

namespace VirtualArboretum.Api;

/// <summary>
/// A plant as the page shows it (SPEC §7.2). It leaves out what stays a surprise and what is only bookkeeping: what
/// is coming besides thirst and hunger, stress numbers, the genome and the random seed.
/// </summary>
internal sealed record PlantView
{
    public required Guid Id { get; init; }

    /// <summary>What the gardener calls it, or null.</summary>
    public required string? Name { get; init; }

    /// <summary>What kind of plant it is, or null if it comes from no founder.</summary>
    public required KindView? Kind { get; init; }

    public required DateTimeOffset PlantedAt { get; init; }

    /// <summary>The moment all this is true for.</summary>
    public required DateTimeOffset SeenAt { get; init; }

    public required LifeStage Stage { get; init; }

    public required ShownCondition Condition { get; init; }

    /// <summary>What is wrong, if anything.</summary>
    public required IReadOnlyList<Trouble> Troubles { get; init; }

    public required MeterView Water { get; init; }

    public required MeterView Food { get; init; }

    public required PruneView CanPrune { get; init; }

    /// <summary>Hidden traits already found, in the order they were.</summary>
    public required IReadOnlyList<DiscoveryView> Discoveries { get; init; }

    /// <summary>Where it is.</summary>
    public required Spot Spot { get; init; }

    /// <summary>Which place there, from 1.</summary>
    public required int Number { get; init; }

    /// <summary>When it freezes next, if that is within two days and would harm it, or null.</summary>
    public required DateTimeOffset? FrostAt { get; init; }

    /// <summary>The weather it stands in, or null in the greenhouse.</summary>
    public required WeatherView? Weather { get; init; }

    /// <summary>When it sleeps through the winter, or null if a plant like it never does, or it has died.</summary>
    public required WinterView? Winter { get; init; }

    /// <summary>What a seed out of season waits for, or null if it isn't one.</summary>
    public required RestView? Rest { get; init; }

    /// <summary>What the picture is drawn from.</summary>
    public required PlantLooks Looks { get; init; }

    /// <summary>The same in the plant language, version 1: its genes that show, and how far it has grown.</summary>
    public required PlantDna Dna { get; init; }

    /// <summary>Which flowers are open, to put pollen on or take it from.</summary>
    public required OpenFlowersView OpenFlowers { get; init; }

    /// <summary>Which of its flowerings it is in, or comes to next, from 1.</summary>
    public required int Flowering { get; init; }

    /// <summary>Its pods, in the order the pollen came.</summary>
    public required IReadOnlyList<PodView> Pods { get; init; }

    /// <summary>Whether it was seen to reject its own pollen. Before that nothing says so (ADR 0036, B9).</summary>
    public required bool RejectsOwnPollen { get; init; }

    /// <summary>Whether it came up by itself, from a seed on the ground.</summary>
    public required bool IsSelfSown { get; init; }

    /// <summary>Who gave its seed, once it has flowered and until the flower was shown to them. Otherwise null.</summary>
    public required string? CanShowTo { get; init; }

    /// <summary>When it died, or null.</summary>
    public required DateTimeOffset? DiedAt { get; init; }

    /// <summary><c>neglect</c>, <c>frost</c> or <c>old_age</c>, or null.</summary>
    public required string? CauseOfDeath { get; init; }

    public static PlantView Create(
        PlantSummary summary, PlantVisit visit, IEnumerable<PlantPod> pollinations, CoreRules rules, Func<string, string> nameTrait, SeedShelf shelf)
    {
        var (seen, state) = (visit.Seen, visit.Seen.State);
        var (water, food) = state.Needs;
        List<Trouble> troubles = [];
        AddIf(visit.Spot.IsFreezing, Trouble.TooCold);
        var isAwake = seen.IsAlive && !visit.IsAsleep; // asleep, its needs don't count (F33)
        AddIf(water < rules.Needs.DryBelow, Trouble.Dry);
        AddIf(water > 1, Trouble.TooWet);
        AddIf(food < rules.Needs.HungryBelow, Trouble.Hungry);
        AddIf(food > 1, Trouble.TooMuchFood);

        return new PlantView
        {
            Id = summary.PublicId,
            Name = summary.Name,
            Kind = KindView.Create(summary.Kind, shelf),
            PlantedAt = summary.PlantedAt,
            IsSelfSown = summary.IsSelfSown,
            SeenAt = seen.AsOf,
            Stage = seen.Stage,
            Condition = !seen.IsAlive ? ShownCondition.Dead : state.Dormancy is not null ? ShownCondition.Dormant : state.Condition.Band switch
            {
                ConditionBand.Healthy => ShownCondition.Healthy,
                ConditionBand.Stressed => ShownCondition.Stressed,
                ConditionBand.Wilting => ShownCondition.Wilting,
                _ => ShownCondition.Dying,
            },
            Troubles = isAwake ? troubles : [],
            Water = Meter(water, rules.Needs.DryBelow, visit.Needs.WaterAt),
            Food = Meter(food, rules.Needs.HungryBelow, visit.Needs.FoodAt),
            CanPrune = new PruneView(
                seen.IsAlive && state.Pruning.SpentFlowers >= rules.Prune.MinimumTarget,
                seen.IsAlive && state.Pruning.DamagedGrowth >= rules.Prune.MinimumTarget,
                seen.IsAlive && seen.HasSport && !state.Pruning.RemovedBranches.Contains(SportBranch.OnlyKey)),
            Discoveries = [.. state.DiscoveredTraits.Select(code => new DiscoveryView(code, nameTrait(code)))],
            Spot = visit.Spot.Spot,
            Number = summary.Place?.Number ?? 0,
            FrostAt = visit.Spot.FrostAt,
            Weather = visit.Spot.Weather is { } weather ? WeatherView.Create(weather, visit.Spot.IsRealWeather) : null,
            Winter = visit.Spot.Winter is { } winter ? new WinterView(visit.IsAsleep, winter.SleepsOn, winter.WakesOn) : null,
            Rest = visit.Spot.IsResting ? new RestView(visit.Spot.SproutsFrom) : null,
            Looks = ShownLooks.Of(summary, visit.Looks, visit.Dna.HasBudded),
            Dna = summary.IsFromShelf || visit.Dna.HasBudded ? visit.Dna : visit.Dna.WithoutFlowers(),
            OpenFlowers = OpenFlowersView.Create(visit, [.. pollinations.Where(item => item.Number is not null && item.Flowering == visit.Flowering).Select(item => item.Site)]),
            Flowering = visit.Flowering,
            Pods = [.. pollinations.Where(item => item.Number is not null)
                .Select(pod => PodView.Create(pod, summary.PublicId, visit.HasRipePods(pod.Flowering)))],
            RejectsOwnPollen = pollinations.Any(item => item.Number is null && item.Pollen?.Id == summary.PublicId),
            CanShowTo = summary.CanShowTo,
            DiedAt = summary.DiedAt,
            CauseOfDeath = summary.CauseOfDeath,
        };

        void AddIf(bool condition, Trouble trouble)
        {
            if (condition)
            {
                troubles.Add(trouble);
            }
        }

        MeterView Meter(double level, double line, DateTimeOffset? neededAt) =>
            new(level, line, isAwake && level < line, isAwake && level >= line ? neededAt : null);
    }
}

/// <summary>What kind of plant one is.</summary>
/// <param name="Name">Its common name, or its cross's name.</param>
/// <param name="LatinName">Its Latin name, or null for a cross.</param>
/// <param name="Cross">The cross that it is, or null.</param>
/// <param name="Variety">The variety within that, whose name stands in quotes in <paramref name="Name"/>, or null (F27).</param>
internal sealed record KindView(string Name, string? LatinName, CrossView? Cross, VarietyName? Variety)
{
    public static KindView? Create(PlantKind kind, SeedShelf shelf) => kind.Name is { } name
        ? new KindView(name, shelf.Find(kind.Pure?.Code)?.LatinName, CrossView.Create(kind.Cross), kind.Variety)
        : null;
}

/// <summary>What a cross is of (F24).</summary>
/// <param name="Id">Names it.</param>
/// <param name="Name">What it is called, without a variety.</param>
/// <param name="Parents">Two kinds or crosses, the one that bore its first seeds first.</param>
/// <param name="IsIdentified">Whether the gardener made or identified it. Until then it can't be named.</param>
/// <param name="IsGiven">Whether it came with a gift. Then it keeps its name.</param>
/// <param name="NamedBy">Who named it, if it came with a gift and somebody did, or null.</param>
internal sealed record CrossView(Guid Id, string Name, IReadOnlyList<string?> Parents, bool IsIdentified, bool IsGiven, string? NamedBy)
{
    public static CrossView? Create(CrossName? cross) => cross is null ? null : new CrossView(cross.Id, cross.Name, [cross.SeedParent, cross.PollenParent], cross.IsIdentified, cross.IsGiven, cross.NamedBy);
}

/// <summary>What may be told of how a plant looks.</summary>
internal static class ShownLooks
{
    /// <summary>
    /// Holds the flowers of a plant that was bred or found back until it has buds: they are a surprise, and something to guess (F21, F22). Those of a plant
    /// from the shelf are on its packet.
    /// </summary>
    public static PlantLooks Of(PlantSummary plant, PlantLooks looks) => Of(plant, looks, HasHeads(looks));

    /// <summary>The same for a plant that may have had buds before. What was seen once isn't held back between two flowerings.</summary>
    public static PlantLooks Of(PlantSummary plant, PlantLooks looks, bool hasBudded) => plant.IsFromShelf || hasBudded
        ? looks
        : looks with
        {
            Plant = WithoutFlowers(looks.Plant),
            Branch = looks.Branch is { Part: { } part } branch ? branch with { Part = WithoutFlowers(part) } : looks.Branch,
        };

    /// <summary>Whether it has a bud or a flower, or had one cut in this flowering.</summary>
    public static bool HasHeads(PlantLooks looks) => looks.Flowers.Buds + looks.Flowers.Pruned > 0;

    private static PartLooks WithoutFlowers(PartLooks part) => part with { FlowerColour = null, PetalForm = null, Iridescence = null, MoonBloom = null };
}

/// <summary>Which flowers of a plant are open.</summary>
/// <param name="Plant">Its own.</param>
/// <param name="Branch">Those on its mutated branch.</param>
/// <param name="ForPollen">Those that can get pollen now, one by one (ADR 0041). None once it bears four pods from this flowering.</param>
internal sealed record OpenFlowersView(bool Plant, bool Branch, IReadOnlyList<FlowerView> ForPollen)
{
    public static OpenFlowersView Create(PlantVisit visit, IReadOnlyList<PodSite> pods) => new(
        visit.HasOpenFlower,
        visit.HasOpenFlowerOnBranch,
        pods.Count >= PlantStore.MostPods ? [] : [.. new[] { false, true }.SelectMany(onBranch => visit.FlowersForPollen(onBranch, pods).Select(head => new FlowerView(onBranch, head)))]);
}

/// <summary>One flower.</summary>
/// <param name="IsOnBranch">Whether it is on the mutated branch.</param>
/// <param name="Number">Its number in the flowering, from 0, counted apart for the branch (contract/plant-language.md).</param>
internal sealed record FlowerView(bool IsOnBranch, int Number);

/// <summary>A pod on a plant (ADR 0036, B5). What its seeds will become isn't told, not even that something is hidden.</summary>
/// <param name="Id">Names it.</param>
/// <param name="Flowering">In which of the plant's flowerings the pollen came, from 1.</param>
/// <param name="IsRipe">Whether it can be opened.</param>
/// <param name="IsOnBranch">Whether it is on the mutated branch.</param>
/// <param name="Flower">The flower that it grows on, or null for a pod from before that was kept.</param>
/// <param name="Pollen">The plant the pollen came from. Null while the cross that insects made isn't identified.</param>
/// <param name="IsOwnPollen">Whether that is the same plant.</param>
/// <param name="IsPollenFromBranch">Whether it came from a mutated branch.</param>
/// <param name="Way">How it got there.</param>
/// <param name="PollinatedAt">When.</param>
/// <param name="Kept">Which of its three seeds were kept, from 1.</param>
/// <param name="Given">Which of those were given to somebody since. To whom isn't kept.</param>
/// <param name="SeedsAre">What cross or variety its seeds are called, or null if they are simply of a kind from the shelf.</param>
/// <param name="Outside">Set if the pollen came from outside the garden. It then says from what and where, once that is known.</param>
internal sealed record PodView(
    Guid Id, int Flowering, bool IsRipe, bool IsOnBranch, FlowerView? Flower, PlantLabel? Pollen, bool IsOwnPollen, bool IsPollenFromBranch, PollinationWay Way, DateTimeOffset PollinatedAt,
    IReadOnlyList<int> Kept, IReadOnlyList<int> Given, string? SeedsAre, OutsidePollen? Outside)
{
    public static PodView Create(PlantPod pod, Guid plant, bool isRipe) =>
        new(pod.Id, pod.Flowering, isRipe, pod.Site.IsOnBranch, pod.Site.Head is { } head ? new FlowerView(pod.Site.IsOnBranch, head) : null, pod.Pollen, pod.Pollen?.Id == plant, pod.IsPollenFromBranch, pod.Way, pod.PollinatedAt, pod.Kept, pod.Given,
            pod.Seeds is { Cross: null, Variety: null } ? null : pod.Seeds.Name, pod.Outside);
}

/// <summary>Where a bred seed or plant comes from (F21).</summary>
/// <param name="Pod">Names the pod.</param>
/// <param name="Kind">What it is called after.</param>
/// <param name="Generation">1 for a seed of two plants from the shelf.</param>
/// <param name="SeedParent">The plant that bore the pod.</param>
/// <param name="PollenParent">The plant that the pollen came from, which can be the same one. Null as for a pod.</param>
/// <param name="PollinatedAt">When.</param>
/// <param name="Outside">As for a pod.</param>
internal sealed record OriginView(Guid Pod, KindView Kind, int Generation, PlantLabel SeedParent, PlantLabel? PollenParent, DateTimeOffset PollinatedAt, OutsidePollen? Outside)
{
    public static OriginView Create(Origin origin, SeedShelf shelf) => new(
        origin.Pod, KindView.Create(origin.Kind, shelf)!, origin.Kind.Generation, origin.SeedParent, origin.PollenParent, origin.PollinatedAt, origin.Outside);
}

/// <summary>A meter.</summary>
/// <param name="Level">0 is empty and 1 is full. Above 1 is too much.</param>
/// <param name="NeedBelow">Below this the plant suffers.</param>
/// <param name="IsNeededNow">Whether it is below that line.</param>
/// <param name="NeededAt">When it will fall below it if nothing is done, or null if that is not in sight.</param>
internal sealed record MeterView(double Level, double NeedBelow, bool IsNeededNow, DateTimeOffset? NeededAt);

/// <summary>The weather in this hour.</summary>
/// <param name="Temperature">In °C.</param>
/// <param name="RainMillimetres">What falls in the hour, as rain or snow.</param>
/// <param name="IsReal">Whether it comes from the weather service, or is made up.</param>
internal sealed record WeatherView(decimal Temperature, decimal RainMillimetres, bool IsReal)
{
    public static WeatherView Create(WeatherHour hour, bool isReal) => new(hour.Temperature, hour.RainMillimetres, isReal);
}

/// <summary>A plant's winters where it stands.</summary>
/// <param name="IsAsleep">Whether it sleeps now.</param>
/// <param name="SleepsOn">The next day on which it usually falls asleep there, or null if it usually stays awake.</param>
/// <param name="WakesOn">The next day on which it usually wakes, or null likewise, or if it usually never gets warm enough.</param>
internal sealed record WinterView(bool IsAsleep, DateOnly? SleepsOn, DateOnly? WakesOn);

/// <summary>A seed waiting for its season.</summary>
/// <param name="Until">The first day of the season, or null if it never comes there.</param>
internal sealed record RestView(DateOnly? Until);

/// <summary>What there is to prune.</summary>
internal sealed record PruneView(bool SpentFlowers, bool DamagedGrowth, bool Branch);

/// <summary>A hidden trait that has been found.</summary>
internal sealed record DiscoveryView(string Code, string Name);

/// <summary>The plant's condition in one word.</summary>
internal enum ShownCondition
{
    Healthy,
    Stressed,
    Wilting,
    Dying,
    Dormant,
    Dead,
}

/// <summary>Something the plant has too little or too much of.</summary>
internal enum Trouble
{
    Dry,
    TooWet,
    Hungry,
    TooMuchFood,
    TooCold,
}

/// <summary>A plant in the list of past plants, or whose journal is read.</summary>
/// <param name="TakenOutAt">When the gardener took it out alive, or null.</param>
/// <param name="IsInGarden">Whether it still stands in its place.</param>
/// <param name="IsSelfSown">Whether it came up by itself.</param>
/// <param name="HasRotted">Whether it was dead for two weeks and went away by itself.</param>
/// <param name="Found">Where and when its seed was found in the wild, or null.</param>
/// <param name="IsGift">Whether somebody gave its seed.</param>
internal sealed record PastPlantView(
    Guid Id, string? Name, KindView? Kind, DateTimeOffset PlantedAt, LifeStage Stage, DateTimeOffset? DiedAt, string? CauseOfDeath,
    DateTimeOffset? TakenOutAt, bool IsInGarden, bool IsSelfSown, bool HasRotted, FoundAt? Found, bool IsGift)
{
    public static PastPlantView Create(PlantSummary plant, SeedShelf shelf) => new(
        plant.PublicId, plant.Name, KindView.Create(plant.Kind, shelf), plant.PlantedAt, plant.Stage, plant.DiedAt, plant.CauseOfDeath,
        plant.TakenOutAt, plant.Place is not null, plant.IsSelfSown, plant.HasRotted, plant.Found, plant.Gift is not null);
}

/// <summary>A line of history (SPEC §7.5). The page turns it into a sentence.</summary>
/// <param name="At">When.</param>
/// <param name="Kind">An event kind, or <c>care</c>.</param>
/// <param name="Care">What the gardener did, for care.</param>
/// <param name="Detail">What the sentence needs to know, by name.</param>
internal sealed record HistoryView(DateTimeOffset At, string Kind, CareAction? Care, IReadOnlyDictionary<string, string> Detail)
{
    // Listed one by one, so that a new detail isn't sent before someone has decided it may be. A sport's locus isn't:
    // it is part of the genome.
    private static readonly string[] Shown = ["from", "to", "code", "cause", "reason", "trait", "branch_key", "way", "result", "side", "other", "flower", "start"];

    public static HistoryView Create(HistoryEntry entry, Func<string, string> nameTrait)
    {
        var detail = new Dictionary<string, string>();
        if (entry.Event?.Detail is { } json)
        {
            var stored = JsonNode.Parse(json)!.AsObject();
            foreach (var name in Shown.Where(stored.ContainsKey))
            {
                detail[name] = stored[name]!.GetValue<string>();
            }
        }

        if (detail.TryGetValue("trait", out var code))
        {
            detail["trait_name"] = nameTrait(code);
        }

        return new HistoryView(entry.OccurredAt, entry.Event?.Kind ?? "care", entry.Care, detail);
    }
}
