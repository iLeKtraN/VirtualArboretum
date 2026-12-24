namespace VirtualArboretum.Plant.Core;

/// <summary>
/// The fixed grid on which plants age: one-hour steps on UTC hour boundaries (ADR 0017, Decision 1). Changing the
/// step changes how plants live.
/// </summary>
public static class StepGrid
{
    /// <summary>The length of one step.</summary>
    public static readonly TimeSpan Step = TimeSpan.FromHours(1);

    /// <summary>The last step boundary at or before a UTC time: as far as a catch-up can go.</summary>
    public static DateTimeOffset AtOrBefore(DateTimeOffset worldTime)
    {
        EnvironmentPort.RequireUtc(worldTime);
        return worldTime.AddTicks(-(worldTime.UtcTicks % Step.Ticks));
    }

    /// <summary>The first step boundary at or after a UTC time: when the life of a plant planted then starts.</summary>
    public static DateTimeOffset AtOrAfter(DateTimeOffset worldTime)
    {
        var before = AtOrBefore(worldTime);
        return before == worldTime ? before : before + Step;
    }

    /// <summary>Whether a time is UTC and falls exactly on a step boundary.</summary>
    public static bool IsOnGrid(DateTimeOffset worldTime) =>
        worldTime.Offset == TimeSpan.Zero && worldTime.UtcTicks % Step.Ticks == 0;
}
