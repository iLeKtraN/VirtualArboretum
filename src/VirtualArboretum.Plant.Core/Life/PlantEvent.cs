namespace VirtualArboretum.Plant.Core.Life;

/// <summary>A notable moment in a plant's life, ready for the append-only log (ADR 0005).</summary>
/// <param name="OccurredAt">The start of the step it happened in (ADR 0017, S6).</param>
/// <param name="Kind">One of <see cref="PlantEventKinds"/>.</param>
/// <param name="Detail">A small json object, or null.</param>
public sealed record PlantEvent(DateTimeOffset OccurredAt, string Kind, string? Detail = null);

/// <summary>The event codes the core produces.</summary>
public static class PlantEventKinds
{
    /// <summary>Hydration fell below the dry line.</summary>
    public const string NeedsWater = "needs_water";

    /// <summary>Nutrients fell below the hungry line.</summary>
    public const string NeedsFood = "needs_food";

    /// <summary>Condition worsened to stressed.</summary>
    public const string Stressed = "stressed";

    /// <summary>Condition worsened to wilting.</summary>
    public const string Wilted = "wilted";

    /// <summary>Condition worsened to dying.</summary>
    public const string Dying = "dying";

    /// <summary>Condition improved by a band or more; the detail says from what to what.</summary>
    public const string Recovered = "recovered";

    /// <summary>The plant died; the detail gives the cause, <c>neglect</c>, <c>frost</c> or <c>old_age</c>.</summary>
    public const string Died = "died";

    /// <summary>The plant moved to its next stage.</summary>
    public const string StageChanged = "stage_changed";

    /// <summary>A small visible step inside a stage (ADR 0017, Decision 9).</summary>
    public const string Milestone = "milestone";

    /// <summary>The plant went dormant, instead of dying (ADR 0009) or for the winter (ADR 0037); the detail gives the reason.</summary>
    public const string Dormant = "dormant";

    /// <summary>The plant woke from dormancy; the detail says so if it was from winter.</summary>
    public const string Revived = "revived";

    /// <summary>A branch mutated; the detail gives its key and the locus.</summary>
    public const string SportArose = "sport_arose";

    /// <summary>A hidden trait showed itself for the first time; the detail gives its code, and the branch if only that has it.</summary>
    public const string TraitDiscovered = "trait_discovered";

    /// <summary>The plant is nearly as tall as its place allows; the detail gives its height and how tall it can get there.</summary>
    public const string Outgrowing = "outgrowing";

    /// <summary>Whether predictions must keep quiet about it (ADR 0017, Decision 5b; ADR 0021, T7).</summary>
    internal static bool IsSurprise(string kind) => kind is SportArose or TraitDiscovered;
}
