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

    /// <summary>Everything else.</summary>
    public required PlantState State { get; init; }
}

/// <summary>What a catch-up produced.</summary>
/// <param name="Checkpoint">The plant at the end of it.</param>
/// <param name="Events">What happened on the way, in order.</param>
public sealed record PlantAdvance(PlantCheckpoint Checkpoint, IReadOnlyList<PlantEvent> Events);

/// <summary>What happens to a plant next if it gets no more care.</summary>
/// <param name="Event">The event exactly as a catch-up will produce it.</param>
/// <param name="ReadyAt">
/// The end of the step it falls in, which is the earliest a catch-up can produce it. A job looking for plants to
/// advance must wait for this, not for the event's own time, which is the start of that step.
/// </param>
public sealed record PredictedEvent(PlantEvent Event, DateTimeOffset ReadyAt);
