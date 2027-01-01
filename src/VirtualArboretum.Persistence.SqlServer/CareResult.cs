using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.State;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>A plant brought up to the current step, and saved.</summary>
/// <param name="Plant">The plant at the last step boundary.</param>
/// <param name="PendingCare">Care given since that boundary, which the plant hasn't lived yet.</param>
/// <param name="NewEvents">What happened since it was last saved, in order.</param>
/// <param name="Seen">The plant at this moment, care included, to show and never to save.</param>
/// <param name="Needs">When it will next need water and food.</param>
/// <param name="Looks">What can be seen of it at this moment.</param>
/// <param name="Dna">The same in the plant language: its genes that show, and how far it has grown.</param>
/// <param name="Spot">Where it is, and what the weather there means for it.</param>
public sealed record PlantVisit(
    PlantCheckpoint Plant, IReadOnlyList<CareEvent> PendingCare, IReadOnlyList<PlantEvent> NewEvents, PlantCheckpoint Seen, NeedForecast Needs,
    PlantLooks Looks, PlantDna Dna, SpotVisit Spot)
{
    /// <summary>Whether it has an open flower: from its first one until its seeding stage begins (ADR 0036, B1), or in that time only near the full moon (B28).</summary>
    public bool HasOpenFlower => IsInFlower && !IsWaitingForMoon(Looks.Plant);

    /// <summary>The same for its mutated branch, once that is large enough to show.</summary>
    public bool HasOpenFlowerOnBranch => IsInFlower && HasOpenBranch(Looks);

    /// <summary>Which of its flowers can get pollen now, by their numbers, oldest first (ADR 0041, T1).</summary>
    /// <param name="onBranch">Whether those of its mutated branch are meant.</param>
    /// <param name="pods">The pods that it bears from this flowering.</param>
    public IReadOnlyList<int> FlowersForPollen(bool onBranch, IEnumerable<PodSite> pods)
    {
        var withPod = PodSite.HeadsOf(pods, onBranch);
        return onBranch
            ? HasOpenFlowerOnBranch ? FlowerHeads.ForPollenOnBranch(Looks, withPod) : []
            : HasOpenFlower ? FlowerHeads.ForPollen(Looks.Flowers, withPod) : [];
    }

    private bool IsInFlower => Seen is { IsAlive: true, Stage: LifeStage.Flowering };

    /// <summary>Whether the branch of a plant in flower has an open one too.</summary>
    internal static bool HasOpenBranch(PlantLooks looks) => looks.Branch is { Size: > 0.5, Part: { } part } && !IsWaitingForMoon(part);

    /// <summary>Whether these flowers open for the full moon only, and it isn't one. Until that has been found they are like any others.</summary>
    internal static bool IsWaitingForMoon(PartLooks part) => part.MoonBloom is { IsOpen: false };

    /// <summary>Which of its flowerings it is in, or comes to next, from 1.</summary>
    public int Flowering => Seen.State.Development.Cycle;

    /// <summary>Whether it sleeps through the cold (ADR 0037).</summary>
    public bool IsAsleep => Seen is { IsAlive: true, State.Dormancy.Reason: DormancyReason.Winter };

    /// <summary>Whether the pods of one of its flowerings can be opened: once that is over. A dead plant's too, if it got that far (F20).</summary>
    public bool HasRipePods(int flowering) => flowering <= LastRipeFlowering(Seen);

    /// <summary>The last of a plant's flowerings that is over.</summary>
    internal static int LastRipeFlowering(PlantCheckpoint plant) => plant.State.Development.Cycle - (plant.Stage >= LifeStage.Seeding ? 0 : 1);
}

/// <summary>On which flower a pod grows.</summary>
/// <param name="IsOnBranch">Whether that is on the mutated branch.</param>
/// <param name="Head">The flower's number in its flowering, from 0, or null for a pod from before that was kept (ADR 0041, T5).</param>
public sealed record PodSite(bool IsOnBranch, int? Head)
{
    /// <summary>The numbers of the flowers that bear one, on the branch or on the plant itself.</summary>
    internal static HashSet<int> HeadsOf(IEnumerable<PodSite> pods, bool onBranch) => [.. pods.Where(pod => pod.IsOnBranch == onBranch).Select(pod => pod.Head).OfType<int>()];
}

/// <summary>Where a plant is at this moment.</summary>
/// <param name="Spot">Which spot.</param>
/// <param name="IsFreezing">Whether frost is harming it.</param>
/// <param name="FrostAt">When it freezes next, if that is within two days and harms it. In a frost, this hour.</param>
/// <param name="IsResting">Whether it is a seed that waits for its season.</param>
/// <param name="SproutsFrom">The first day of that season, or null if it isn't resting or never can sprout there.</param>
/// <param name="Weather">This hour's weather, or null in the greenhouse.</param>
/// <param name="IsRealWeather">Whether that is real, or made up because none was known.</param>
/// <param name="Winter">When it rests in the cold, or null if a plant like it never does.</param>
public sealed record SpotVisit(
    Spot Spot, bool IsFreezing, DateTimeOffset? FrostAt, bool IsResting, DateOnly? SproutsFrom, WeatherHour? Weather, bool IsRealWeather, WinterRest? Winter);

/// <summary>When a plant usually rests where it is. The weather decides, so every year is different (ADR 0037, Decision 3).</summary>
/// <param name="SleepsOn">The next usual day to fall asleep, or null where it usually stays awake, as in the greenhouse.</param>
/// <param name="WakesOn">The next usual day to wake, or null likewise.</param>
public sealed record WinterRest(DateOnly? SleepsOn, DateOnly? WakesOn);

/// <summary>What came of moving a plant.</summary>
/// <param name="Outcome">Whether it stands there now.</param>
/// <param name="Visit">The plant, or null if it wasn't looked at.</param>
public sealed record MoveResult(MoveOutcome Outcome, PlantVisit? Visit);

/// <summary>Whether a plant was moved, and why not.</summary>
public enum MoveOutcome
{
    /// <summary>It is there now, or was there already.</summary>
    Moved,

    /// <summary>A dead plant stays where it died (R7).</summary>
    PlantIsDead,

    /// <summary>The gardener has set no place, so there is no outdoors yet.</summary>
    NoPlace,

    /// <summary>A dead plant is there, or there is no free place.</summary>
    PlaceIsTaken,

    /// <summary>It is too tall for the greenhouse, or the plant that would change places with it is (ADR 0043).</summary>
    TooTall,

    /// <summary>There is no such plant in a garden.</summary>
    NoSuchPlant,
}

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

    /// <summary>Another plant is there, or there is no free place.</summary>
    PlaceIsTaken,

    /// <summary>There is no such founder.</summary>
    UnknownFounder,

    /// <summary>It was to come from the drawer, but there is none in it.</summary>
    NotInDrawer,

    /// <summary>It was to go outdoors, but the gardener has set no place.</summary>
    NoPlace,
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

    /// <summary>A seed that waits for its season needs nothing (R10).</summary>
    PlantIsResting,

    /// <summary>The care was for all plants, and this one has no room for it.</summary>
    NoRoom,
}
