namespace VirtualArboretum.Plant.Core.Life;

/// <summary>One thing the gardener did. It counts from the start of the step it falls in (ADR 0017, Decision 2).</summary>
/// <param name="OccurredAt">World time, UTC.</param>
/// <param name="Action">What was done.</param>
public sealed record CareEvent(DateTimeOffset OccurredAt, CareAction Action)
{
    /// <summary>For a cut of the spent flowers: the plant's own flowers that bore a pod by then, which it leaves (ADR 0041).</summary>
    public IReadOnlyList<PodHead> Pods { get; init; } = [];
}

/// <summary>What the gardener can do (ADR 0008, 0021).</summary>
public enum CareAction
{
    /// <summary>Fill the hydration meter.</summary>
    Water,

    /// <summary>Add nutrients.</summary>
    Feed,

    /// <summary>Prune spent flowers (deadhead).</summary>
    PruneSpentFlowers,

    /// <summary>Prune damaged growth (trim).</summary>
    PruneDamage,

    /// <summary>Cut off the sport branch, for good.</summary>
    PruneSport,

    /// <summary>The first tap that makes touch-closing leaves close. No other tap is recorded (ADR 0021).</summary>
    Touch,
}
