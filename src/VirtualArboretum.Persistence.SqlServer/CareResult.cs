using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>A plant brought up to the current step, and saved.</summary>
/// <param name="Plant">The plant at the last step boundary.</param>
/// <param name="PendingCare">Care given since that boundary, which the plant hasn't lived yet.</param>
/// <param name="NewEvents">What happened since it was last saved, in order.</param>
/// <param name="Seen">The plant at this moment, care included, to show and never to save.</param>
/// <param name="Needs">When it will next need water and food.</param>
/// <param name="Looks">What can be seen of it at this moment.</param>
public sealed record PlantVisit(
    PlantCheckpoint Plant, IReadOnlyList<CareEvent> PendingCare, IReadOnlyList<PlantEvent> NewEvents, PlantCheckpoint Seen, NeedForecast Needs,
    PlantLooks Looks);

/// <summary>A plant's life, worked out again.</summary>
/// <param name="Moments">What could be seen at its start and after each hour, oldest first.</param>
/// <param name="IsExact">Whether it ends in exactly the plant that was saved. If not, the rules have changed since.</param>
public sealed record ReplayedLife(IReadOnlyList<PlantMoment> Moments, bool IsExact);

/// <summary>What came of planting a seed.</summary>
/// <param name="Outcome">Whether it was planted.</param>
/// <param name="PublicId">The new plant, if there is one.</param>
public sealed record PlantingResult(PlantingOutcome Outcome, Guid? PublicId);

/// <summary>Whether a seed was planted, and why not.</summary>
public enum PlantingOutcome
{
    /// <summary>There is a new plant.</summary>
    Planted,

    /// <summary>The gardener already has a living plant (ADR 0023).</summary>
    PlantIsAlive,

    /// <summary>There is no such founder.</summary>
    UnknownFounder,
}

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
