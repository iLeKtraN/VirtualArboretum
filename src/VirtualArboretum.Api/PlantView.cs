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

    /// <summary>What a seed out of season waits for, or null if it isn't one.</summary>
    public required RestView? Rest { get; init; }

    /// <summary>What the picture is drawn from.</summary>
    public required PlantLooks Looks { get; init; }

    /// <summary>When it died, or null.</summary>
    public required DateTimeOffset? DiedAt { get; init; }

    /// <summary><c>neglect</c>, <c>frost</c> or <c>old_age</c>, or null.</summary>
    public required string? CauseOfDeath { get; init; }

    public static PlantView Create(PlantSummary summary, PlantVisit visit, CoreRules rules, Func<string, string> nameTrait, SeedShelf shelf)
    {
        var (seen, state) = (visit.Seen, visit.Seen.State);
        var (water, food) = state.Needs;
        List<Trouble> troubles = [];
        AddIf(visit.Spot.IsFreezing, Trouble.TooCold);
        AddIf(water < rules.Needs.DryBelow, Trouble.Dry);
        AddIf(water > 1, Trouble.TooWet);
        AddIf(food < rules.Needs.HungryBelow, Trouble.Hungry);
        AddIf(food > 1, Trouble.TooMuchFood);

        return new PlantView
        {
            Id = summary.PublicId,
            Name = summary.Name,
            Kind = KindView.Create(summary, shelf),
            PlantedAt = summary.PlantedAt,
            SeenAt = seen.AsOf,
            Stage = seen.Stage,
            Condition = !seen.IsAlive ? ShownCondition.Dead : state.Dormancy is not null ? ShownCondition.Dormant : state.Condition.Band switch
            {
                ConditionBand.Healthy => ShownCondition.Healthy,
                ConditionBand.Stressed => ShownCondition.Stressed,
                ConditionBand.Wilting => ShownCondition.Wilting,
                _ => ShownCondition.Dying,
            },
            Troubles = seen.IsAlive ? troubles : [],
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
            Weather = visit.Spot.Weather is { } weather ? new WeatherView(weather.Temperature, weather.RainMillimetres, visit.Spot.IsRealWeather) : null,
            Rest = visit.Spot.IsResting ? new RestView(visit.Spot.SproutsFrom) : null,
            Looks = visit.Looks,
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
            new(level, line, seen.IsAlive && level < line, seen.IsAlive && level >= line ? neededAt : null);
    }
}

/// <summary>What kind of plant one is.</summary>
/// <param name="Name">Its common name.</param>
/// <param name="LatinName">Its Latin name, or null if it has none.</param>
internal sealed record KindView(string Name, string? LatinName)
{
    public static KindView? Create(PlantSummary plant, SeedShelf shelf) =>
        plant.FounderName is { } name ? new KindView(name, shelf.Find(plant.FounderCode)?.LatinName) : null;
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
internal sealed record WeatherView(decimal Temperature, decimal RainMillimetres, bool IsReal);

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
internal sealed record PastPlantView(
    Guid Id, string? Name, KindView? Kind, DateTimeOffset PlantedAt, LifeStage Stage, DateTimeOffset? DiedAt, string? CauseOfDeath,
    DateTimeOffset? TakenOutAt, bool IsInGarden)
{
    public static PastPlantView Create(PlantSummary plant, SeedShelf shelf) => new(
        plant.PublicId, plant.Name, KindView.Create(plant, shelf), plant.PlantedAt, plant.Stage, plant.DiedAt, plant.CauseOfDeath,
        plant.TakenOutAt, plant.Place is not null);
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
    private static readonly string[] Shown = ["from", "to", "code", "cause", "reason", "trait", "branch_key"];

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
