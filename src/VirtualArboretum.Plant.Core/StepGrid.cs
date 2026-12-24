namespace VirtualArboretum.Plant.Core;

/// <summary>
/// The fixed grid on which plants age: one-hour steps on UTC hour boundaries (ADR 0017, Decision 1). Changing the
/// step changes how plants live.
/// </summary>
public static class StepGrid
{
    /// <summary>The length of one step.</summary>
    public static readonly TimeSpan Step = TimeSpan.FromHours(1);

    /// <summary>Whether a time is UTC and falls exactly on a step boundary.</summary>
    public static bool IsOnGrid(DateTimeOffset worldTime) =>
        worldTime.Offset == TimeSpan.Zero && worldTime.UtcTicks % Step.Ticks == 0;
}
