using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.State;

namespace VirtualArboretum.Plant.Core.Life;

/// <summary>A plant as of one step boundary: the state document and the values stored in columns beside it.</summary>
public sealed record PlantCheckpoint
{
    /// <summary>The step boundary this describes. A dead plant stays at the end of the step it died in.</summary>
    public required DateTimeOffset AsOf { get; init; }

    /// <summary>How far through its life the plant is, or was when it died.</summary>
    public required LifeStage Stage { get; init; }

    /// <summary>False once dead, for good.</summary>
    public required bool IsAlive { get; init; }

    /// <summary>Accumulated biological age in whole seconds (ADR 0017, S1).</summary>
    public required long BiologicalAgeSeconds { get; init; }

    /// <summary>Steps spent resting, as a seed out of season (ADR 0030) or asleep in the cold (ADR 0037). They don't count in its average.</summary>
    public int RestedSteps { get; init; }

    /// <summary>When it last woke from a winter, or null if it never did or is asleep. Its leaves come out from then on (ADR 0037).</summary>
    public DateTimeOffset? WokeAt { get; init; }

    /// <summary>
    /// The share of its own full height, leaves and flowers that its care lets it reach. It can fall only as fast as the
    /// plant grows, so that no part that has grown is lost, and no more once it is in full leaf (ADR 0040). Null for a
    /// plant saved before this was kept, which goes on from its average.
    /// </summary>
    public double? SizeShare { get; init; }

    /// <summary>How many of this flowering's heads were pruned, from the oldest up (ADR 0040).</summary>
    public int PrunedHeads { get; init; }

    /// <summary>How many new heads have grown in place of pruned ones in this flowering. A fraction is one that is still growing (ADR 0040).</summary>
    public double NewHeads { get; init; }

    /// <summary>
    /// How far its height has come, in biological seconds: along with its age up to the first full bloom, and then only while it
    /// has leaves alone (ADR 0043). Null for a plant saved before this was kept, whose height goes by its age.
    /// </summary>
    public long? HeightSeconds { get; init; }

    /// <summary>For how many biological seconds it has grown nodes since its first flowering. It does so while it has leaves alone (ADR 0043).</summary>
    public long NodeSeconds { get; init; }

    /// <summary>Whether a branch has ever mutated, cut or not.</summary>
    public required bool HasSport { get; init; }

    /// <summary>Everything else.</summary>
    public required PlantState State { get; init; }
}

/// <summary>What a catch-up produced.</summary>
/// <param name="Checkpoint">The plant at the end of it.</param>
/// <param name="Events">What happened on the way, in order.</param>
/// <param name="NewSport">The branch that mutated on the way, if one did.</param>
public sealed record PlantAdvance(PlantCheckpoint Checkpoint, IReadOnlyList<PlantEvent> Events, SportBranch? NewSport = null);

/// <summary>A branch with its own genome (ADR 0005).</summary>
/// <param name="Key">Names the branch on its plant.</param>
/// <param name="Genome">The mutated genome.</param>
/// <param name="AroseAt">The start of the step it appeared in.</param>
public sealed record SportBranch(string Key, Genome Genome, DateTimeOffset AroseAt)
{
    /// <summary>A plant has at most one sport, so one key is enough.</summary>
    public const string OnlyKey = "sport-1";
}

/// <summary>What happens to a plant next if it gets no more care.</summary>
/// <param name="Event">The event exactly as a catch-up will produce it.</param>
/// <param name="ReadyAt">
/// The end of the step it falls in, which is the earliest a catch-up can produce it. A job looking for plants to
/// advance must wait for this, not for the event's own time, which is the start of that step.
/// </param>
public sealed record PredictedEvent(PlantEvent Event, DateTimeOffset ReadyAt);

/// <summary>When a plant will next need care if it gets none.</summary>
/// <param name="WaterAt">When it becomes thirsty.</param>
/// <param name="FoodAt">When it becomes hungry.</param>
public sealed record NeedForecast(DateTimeOffset? WaterAt, DateTimeOffset? FoodAt);

/// <summary>How a plant was planted.</summary>
public enum PlantStart
{
    /// <summary>As a seed.</summary>
    Seed,

    /// <summary>With its first leaves, some weeks ahead of a seed (ADR 0037, S8).</summary>
    Sapling,
}
