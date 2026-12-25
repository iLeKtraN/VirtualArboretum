using System.Text.Json;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.State;

namespace VirtualArboretum.Plant.Core.Rules;

/// <summary>
/// One version of the care, stress and life cycle numbers (<c>rules/core-rules.vNNNN.json</c>). ADR 0020 gives the
/// formula behind each one. Rates are per real day unless the name says otherwise.
/// </summary>
public sealed record CoreRules(
    int Version,
    int FormatVersion,
    NeedRules Needs,
    StressRules Stress,
    DamageRules Damage,
    PruneRules Prune,
    QualityRules Quality,
    TraitRules Traits,
    SportRules Sports,
    IndividualityRules Individuality,
    IReadOnlyDictionary<string, GrowthFormRules> GrowthForms)
{
    private const int SupportedFormatVersion = 1;

    // Strict, as for the plant state: a misspelt or missing number must never fall back to zero.
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerOptions.Strict)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        Converters = { new LifeStageConverter() },
    };

    /// <summary>The rules for a growth form, by its <c>GF</c> allele.</summary>
    public GrowthFormRules GetGrowthForm(string code) =>
        GrowthForms.TryGetValue(code, out var form)
            ? form
            : throw new NotSupportedException($"Core rules version {Version} have no growth form '{code}'.");

    /// <summary>Reads the text of a rules file.</summary>
    /// <exception cref="FormatException">The text is not a usable rules file.</exception>
    public static CoreRules Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        CoreRules rules;
        try
        {
            rules = JsonSerializer.Deserialize<CoreRules>(json, JsonOptions) ?? throw new FormatException("Core rules: the file is null.");
        }
        catch (JsonException ex)
        {
            throw new FormatException($"Core rules: {ex.Message}", ex);
        }

        rules.Check();
        return rules;
    }

    // Only mistakes that would break the engine. Whether the numbers play well is for review.
    private void Check()
    {
        Require(FormatVersion == SupportedFormatVersion, $"format version {FormatVersion} is not supported");
        Require(Version >= 1, "version must be 1 or more");
        Require(Stress.Bands is { Stressed: > 0, Dying: < 1 } bands && bands.Stressed < bands.Wilting && bands.Wilting < bands.Dying,
            "stress bands must rise from above 0 to below 1");
        Require(Stress.BandMargin >= 0 && Stress.BandMargin < Stress.Bands.Stressed, "band_margin must be smaller than the first band");
        Require(Quality.AverageLow < Quality.AverageHigh, "quality average_low must be below average_high");
        Require(Sports.CompletesTraitShare is >= 0 and <= 1, "sports completes_trait_share must be from 0 to 1");
        Require(Individuality.Spread is >= 0 and <= 0.2, "individuality spread must be from 0 to 0.2");
        Require(GrowthForms.Count > 0, "there are no growth forms");

        foreach (var (code, form) in GrowthForms)
        {
            var shares = form.StageShares.InOrder;
            Require(shares.All(share => share.Of is "MAT" or "LONG" && share.Share > 0), $"growth form {code}: a stage share must be a positive share of MAT or LONG");

            // Otherwise the plant would not flower at MAT or live for LONG after it.
            Require(shares.GroupBy(share => share.Of).All(group => Math.Abs(group.Sum(share => share.Share) - 1) < 1e-9),
                $"growth form {code}: the shares of each gene must add up to 1");
            Require(form.Milestones.All(milestone => milestone.Code.Length > 0 && milestone.At is > 0 and < 1), $"growth form {code}: a milestone must have a code and lie inside its stage");
            Require(form.Milestones.DistinctBy(milestone => milestone.Code).Count() == form.Milestones.Count, $"growth form {code}: a milestone is repeated");
        }
    }

    private static void Require(bool condition, string problem)
    {
        if (!condition)
        {
            throw new FormatException($"Core rules: {problem}.");
        }
    }
}

/// <summary>Water and food.</summary>
public sealed record NeedRules(
    StartRules Start,
    DryingRules Drying,
    double DryBelow,
    WaterRules Water,
    double HungryBelow,
    FeedRules Feed,
    double NutrientWashOut);

/// <summary>The meters of a newly planted seed.</summary>
public sealed record StartRules(double Hydration, double Nutrients);

/// <summary>How fast hydration drains, and how much the genes slow it.</summary>
public sealed record DryingRules(double Base, double DrtEffect, double TriEffect);

/// <summary>Water given above the moist line overflows, up to the maximum.</summary>
public sealed record WaterRules(double MoistLine, double Max);

/// <summary>What one feed adds, and the most a plant can hold.</summary>
public sealed record FeedRules(double Amount, double Max);

/// <summary>How stress rises and falls.</summary>
public sealed record StressRules(
    StressRiseRules Rise,
    double OtherNeedsFactor,
    VigourRules RiseVigour,
    double SlowFrom,
    double SlowFactor,
    double Fall,
    VigourRules FallVigour,
    double DamageSlowsFall,
    BandRules Bands,
    double BandMargin,
    double LumVigourCost);

/// <summary>The rise for each unmet need.</summary>
public sealed record StressRiseRules(double Dry, double Hungry, double Waterlogged, double RootBurn);

/// <summary>A factor of <c>Base + VigEffect × VIG</c>.</summary>
public sealed record VigourRules(double Base, double VigEffect);

/// <summary>The stress at which each band starts.</summary>
public sealed record BandRules(double Stressed, double Wilting, double Dying);

/// <summary>Damaged growth and lasting size loss.</summary>
public sealed record DamageRules(double Wilting, double Dying, double ClearsWhenHealthy, double SizeLossDying, double SizeLossMax);

/// <summary>What pruning does.</summary>
public sealed record PruneRules(double MinimumTarget, HealthyCutRules HealthyCut, double SpentFlowersPerBiologicalDay);

/// <summary>The price of cutting healthy growth.</summary>
public sealed record HealthyCutRules(double Stress, double SizeLoss, double StressLimit);

/// <summary>How the life average becomes size and flowers.</summary>
public sealed record QualityRules(double AverageLow, double AverageHigh, double ShareLow);

/// <summary>Numbers behind the traits.</summary>
public sealed record TraitRules(StickyTrapRules Carn, ResurrectionRules Res, RebloomRules Rebloom, FullMoonRules FullMoon);

/// <summary>Sticky traps feed the plant in poor soil.</summary>
public sealed record StickyTrapRules(double PoorSoilBelow, double Gain, double SportShare);

/// <summary>Waking from drought dormancy.</summary>
public sealed record ResurrectionRules(double ReviveStress);

/// <summary>The second flush of flowers.</summary>
public sealed record RebloomRules(double AverageAtLeast, double FlushShare);

/// <summary>How near to full the moon must be.</summary>
public sealed record FullMoonRules(double PhaseWindow);

/// <summary>How sports are shared out (ADR 0021).</summary>
/// <param name="CompletesTraitShare">The share that complete a hidden trait the plant is one change away from.</param>
public sealed record SportRules(double CompletesTraitShare);

/// <summary>How much plants with the same genes differ (ADR 0025).</summary>
/// <param name="Spread">The standard deviation, as a share of what the genes give.</param>
public sealed record IndividualityRules(double Spread);

/// <summary>What differs between annuals, shrubs and trees.</summary>
public sealed record GrowthFormRules(
    NutrientUseRules NutrientUsePerBiologicalDay,
    double DeadheadCap,
    StageShareRules StageShares,
    IReadOnlyList<MilestoneRules> Milestones);

/// <summary>Use of <c>Base × (NutOffset + NUT)</c>.</summary>
public sealed record NutrientUseRules(double Base, double NutOffset);

/// <summary>The length of each stage.</summary>
public sealed record StageShareRules(StageShare Seed, StageShare Seedling, StageShare Vegetative, StageShare Flowering, StageShare Seeding, StageShare Senescent)
{
    /// <summary>The shares in the order of <see cref="LifeStage"/>.</summary>
    internal IReadOnlyList<StageShare> InOrder => [Seed, Seedling, Vegetative, Flowering, Seeding, Senescent];
}

/// <summary>A share of what a gene, <c>MAT</c> or <c>LONG</c>, expresses in biological days.</summary>
public sealed record StageShare(string Of, double Share);

/// <summary>A visible step part of the way through a stage.</summary>
/// <param name="Code">Its name in the event.</param>
/// <param name="Stage">The stage it falls in.</param>
/// <param name="At">Share of the stage, before any deadheading or rebloom.</param>
public sealed record MilestoneRules(string Code, LifeStage Stage, double At);
