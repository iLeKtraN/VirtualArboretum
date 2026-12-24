using VirtualArboretum.Plant.Core.State;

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

/// <summary>The codes stages are stored under.</summary>
public static class LifeStageCodes
{
    private static readonly LifeStageConverter Codes = new();

    /// <summary>The code for a stage.</summary>
    public static string ToCode(LifeStage stage) => Codes.ToCode(stage);

    /// <summary>The stage a code stands for.</summary>
    /// <exception cref="FormatException">No stage has this code.</exception>
    public static LifeStage FromCode(string code) =>
        Codes.TryFromCode(code, out var stage) ? stage : throw new FormatException($"Unknown life stage '{code}'.");
}
