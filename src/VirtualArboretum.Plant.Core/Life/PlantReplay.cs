namespace VirtualArboretum.Plant.Core.Life;

/// <summary>A life shown again, hour by hour.</summary>
/// <param name="Moments">The plant at its start and after each step, oldest first.</param>
/// <param name="End">Where the life got to, to compare with the plant that was saved.</param>
public sealed record PlantReplay(IReadOnlyList<PlantMoment> Moments, PlantCheckpoint End);

/// <summary>What could be seen of a plant at one step boundary.</summary>
/// <param name="At">When.</param>
/// <param name="Stage">How far it was.</param>
/// <param name="Flowering">Which of its flowerings it was in, or came to next, from 1.</param>
/// <param name="Looks">What could be seen, by daylight.</param>
public sealed record PlantMoment(DateTimeOffset At, LifeStage Stage, int Flowering, PlantLooks Looks);
