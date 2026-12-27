using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace VirtualArboretum.Plant.Core.State;

/// <summary>
/// The core-owned state document, format version 1 (SPEC §8, ADR 0015). Only the core reads or writes it. Values
/// the database queries (stage, alive, biological age, checkpoint time) are typed columns and never repeated here.
/// </summary>
public sealed record PlantState
{
    /// <summary>The format version stored beside the document.</summary>
    public const int FormatVersion = 1;

    /// <summary>Decimal places every fractional value is rounded to at the end of every step.</summary>
    public const int Decimals = 6;

    // Strict: every key required, unknown and duplicate keys refused, exact case, no unexpected nulls.
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerOptions.Strict)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        Converters = { new PlainDecimalConverter(), new WorldTimeConverter(), new ConditionBandConverter(), new DormancyReasonConverter() },
    };

    /// <summary>Water and food.</summary>
    public required PlantNeeds Needs { get; init; }

    /// <summary>Stress and what it has done.</summary>
    public required PlantCondition Condition { get; init; }

    /// <summary>Progress that biological age alone doesn't tell.</summary>
    public required PlantDevelopment Development { get; init; }

    /// <summary>What the gardener can prune, or has.</summary>
    public required PlantPruning Pruning { get; init; }

    /// <summary>Why and since when the plant is dormant, or null.</summary>
    public required PlantDormancy? Dormancy { get; init; }

    /// <summary>Codes of the traits already announced, in discovery order.</summary>
    public required ImmutableArray<string> DiscoveredTraits { get; init; }

    /// <summary>Rounds a value as every step must before the state is kept.</summary>
    public static double Round(double value) => Math.Round(value, Decimals) + 0.0; // adding zero turns -0 into 0

    /// <summary>Reads a stored document.</summary>
    /// <param name="formatVersion">The version stored beside it.</param>
    /// <param name="json">The document.</param>
    /// <exception cref="FormatException">The version is unknown, or the document isn't exactly that format.</exception>
    public static PlantState Read(int formatVersion, string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        if (formatVersion != FormatVersion)
        {
            throw new FormatException($"Plant state: format version {formatVersion} is not supported.");
        }

        PlantState state;
        try
        {
            state = JsonSerializer.Deserialize<PlantState>(json, JsonOptions)
                ?? throw new FormatException("Plant state: the document is null.");
        }
        catch (JsonException ex)
        {
            throw new FormatException($"Plant state: {ex.Message}", ex);
        }

        return state.FindProblem() is { } problem ? throw new FormatException($"Plant state: {problem}.") : state;
    }

    /// <summary>Writes the document to store. The same state always gives the same text.</summary>
    /// <exception cref="InvalidOperationException">A value is out of range or not rounded, which is a bug in the core.</exception>
    public string Write() =>
        FindProblem() is { } problem
            ? throw new InvalidOperationException($"Plant state: {problem}.")
            : JsonSerializer.Serialize(this, JsonOptions);

    private string? FindProblem() =>
        FindNumberProblem("hydration", Needs.Hydration, double.MaxValue)
        ?? FindNumberProblem("nutrients", Needs.Nutrients, double.MaxValue)
        ?? FindNumberProblem("stress", Condition.Stress, 1)
        ?? FindNumberProblem("average", Condition.Average, 1)
        ?? FindNumberProblem("size_loss", Condition.SizeLoss, 1)
        ?? FindNumberProblem("spent_flowers", Pruning.SpentFlowers, 1)
        ?? FindNumberProblem("damaged_growth", Pruning.DamagedGrowth, 1)
        ?? (Development.Cycle < 1 ? "cycle must be 1 or more" : null)
        ?? (Development.Flush is not (1 or 2) ? "flush must be 1 or 2" : null)
        ?? (Development.DeadheadOffsetSeconds < 0 ? "deadhead_offset_s must not be negative" : null)
        ?? (Development.RebloomOffsetSeconds < 0 ? "rebloom_offset_s must not be negative" : null)
        ?? (Development.LifeRulesVersion < 1 ? "life_rules_version must be 1 or more" : null)
        ?? (Dormancy is { } dormancy && !StepGrid.IsOnGrid(dormancy.Since) ? "dormancy since must be on the step grid" : null)
        ?? FindCodesProblem("removed_branches", Pruning.RemovedBranches)
        ?? FindCodesProblem("discovered_traits", DiscoveredTraits);

    private static string? FindNumberProblem(string name, double value, double maximum)
    {
        if (!(value >= 0 && value <= maximum)) // also catches NaN
        {
            return $"{name} is out of range";
        }

        return Round(value) == value ? null : $"{name} is not rounded to {Decimals} places";
    }

    private static string? FindCodesProblem(string name, ImmutableArray<string> codes)
    {
        if (codes.IsDefault || codes.Any(string.IsNullOrEmpty))
        {
            return $"{name} has a missing code";
        }

        return codes.Distinct(StringComparer.Ordinal).Count() == codes.Length ? null : $"{name} repeats a code";
    }
}

/// <summary>The two needs, as meters where 1 is full.</summary>
/// <param name="Hydration">Drains on world time. Above 1 is waterlogged.</param>
/// <param name="Nutrients">Used by growth. Above 1 is root burn.</param>
public sealed record PlantNeeds(double Hydration, double Nutrients);

/// <summary>Stress and its lasting effects.</summary>
/// <param name="Band">Frozen at death; whether the plant is alive is a column.</param>
/// <param name="Stress">0 to 1.</param>
/// <param name="Average">Mean over life of 1 - stress, taken once a step.</param>
/// <param name="SizeLoss">Share of the height potential lost for good.</param>
public sealed record PlantCondition(ConditionBand Band, double Stress, double Average, double SizeLoss);

/// <summary>Flowering progress and the rules the plant lives by.</summary>
/// <param name="Cycle">Which flowering this is, or which one comes next; annuals stay at 1.</param>
/// <param name="Flush">1, or 2 after a rebloom.</param>
/// <param name="DeadheadOffsetSeconds">Biological seconds added to this flowering by deadheading.</param>
/// <param name="RebloomOffsetSeconds">
/// Biological seconds added by a rebloom. For a plant that flowers again and again also the time from its first flowering
/// to this one, so that every stage is still told from the age and the two offsets (ADR 0037).
/// </param>
/// <param name="LifeRulesVersion">The rules file the plant was planted with; its stage shares and milestones hold for life.</param>
public sealed record PlantDevelopment(
    int Cycle,
    int Flush,
    [property: JsonPropertyName("deadhead_offset_s")] long DeadheadOffsetSeconds,
    [property: JsonPropertyName("rebloom_offset_s")] long RebloomOffsetSeconds,
    int LifeRulesVersion);

/// <summary>What pruning can act on.</summary>
/// <param name="SpentFlowers">Share of flowers that can be deadheaded.</param>
/// <param name="DamagedGrowth">Share of growth that can be trimmed.</param>
/// <param name="RemovedBranches">Keys of the sport branches the gardener cut.</param>
public sealed record PlantPruning(double SpentFlowers, double DamagedGrowth, ImmutableArray<string> RemovedBranches);

/// <summary>Dormancy: development is paused and the stage is kept.</summary>
/// <param name="Reason">Why.</param>
/// <param name="Since">The start of the step it began in.</param>
public sealed record PlantDormancy(DormancyReason Reason, DateTimeOffset Since);

/// <summary>How the plant is doing (ADR 0008). Dead is not a band.</summary>
public enum ConditionBand
{
    /// <summary>Normal growth.</summary>
    Healthy,

    /// <summary>Drooping slightly, still growing.</summary>
    Stressed,

    /// <summary>Development is paused.</summary>
    Wilting,

    /// <summary>Losing size for good.</summary>
    Dying,
}

/// <summary>Why a plant is dormant.</summary>
public enum DormancyReason
{
    /// <summary>A resurrection plant that dried out (ADR 0009).</summary>
    Drought,

    /// <summary>A plant of several years that sleeps through the cold (ADR 0037).</summary>
    Winter,
}
