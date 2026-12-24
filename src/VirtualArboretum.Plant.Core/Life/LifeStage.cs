namespace VirtualArboretum.Plant.Core.Life;

/// <summary>
/// How far through its life a plant is, in order (ADR 0010). Alive, condition and dormancy are separate, so a dead
/// plant keeps the stage it died in.
/// </summary>
public enum LifeStage
{
    /// <summary>Planted, not yet germinated.</summary>
    Seed,

    /// <summary>Germinated.</summary>
    Seedling,

    /// <summary>Growing towards its first flower.</summary>
    Vegetative,

    /// <summary>In flower.</summary>
    Flowering,

    /// <summary>Setting seed.</summary>
    Seeding,

    /// <summary>Ageing towards death.</summary>
    Senescent,
}
