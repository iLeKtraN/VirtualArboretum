using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>A plant brought up to the current step, and saved.</summary>
/// <param name="Plant">The plant at the last step boundary.</param>
/// <param name="PendingCare">Care given since that boundary, which the plant hasn't lived yet.</param>
/// <param name="NewEvents">What happened since it was last saved, in order.</param>
public sealed record PlantVisit(PlantCheckpoint Plant, IReadOnlyList<CareEvent> PendingCare, IReadOnlyList<PlantEvent> NewEvents);

/// <summary>What came of a care request.</summary>
/// <param name="Outcome">Whether the care was recorded.</param>
/// <param name="Visit">The plant, which every care request catches up first.</param>
public sealed record CareResult(CareOutcome Outcome, PlantVisit Visit);

/// <summary>Whether care was recorded, and why not.</summary>
public enum CareOutcome
{
    /// <summary>The care is in the log.</summary>
    Recorded,

    /// <summary>The same request came before and was recorded then.</summary>
    AlreadyRecorded,

    /// <summary>The plant is dead, so the care was refused (ADR 0017, S4).</summary>
    PlantIsDead,

    /// <summary>The touch closed no leaves for the first time, so there is nothing to record (ADR 0021, Decision 2).</summary>
    TouchNotRecorded,
}
