namespace VirtualArboretum.Plant.Core.Genetics;

/// <summary>A trait a genome carries when every requirement is met.</summary>
/// <param name="EffectPhase">The project phase that builds the trait's effect (ADR 0009).</param>
/// <param name="SelfFeedsBelow">The nutrient level under which the trait feeds the plant, if it does (ADR 0007).</param>
public sealed record Trait(
    string Code,
    string Name,
    int EffectPhase,
    IReadOnlyList<TraitRequirement> Requirements,
    decimal? SelfFeedsBelow = null)
{
    /// <summary>How the trait arises.</summary>
    public required TraitMechanism Mechanism { get; init; }

    /// <summary>Its share of the shared chance that a dormant trait switches on. Zero if it doesn't arise that way.</summary>
    public required double Weight { get; init; }
}

/// <summary>How a trait arises (ADR 0007, 0009).</summary>
public enum TraitMechanism
{
    /// <summary>A combination of ordinary loci.</summary>
    Compound,

    /// <summary>One rare activation of a silent locus.</summary>
    SingleActivation,

    /// <summary>Two activations, the first of which shows nothing.</summary>
    TwoStepActivation,

    /// <summary>Recessive pieces at two loci, each showing nothing alone.</summary>
    RecessivePieces,
}

/// <summary>A condition on what one locus expresses, after dominance or blending (ADR 0013).</summary>
public abstract record TraitRequirement(string LocusCode);

/// <summary>The expressed allele must be this one.</summary>
public sealed record AlleleRequirement(string LocusCode, string Symbol) : TraitRequirement(LocusCode);

/// <summary>The expressed value must be within these limits, both inclusive.</summary>
public sealed record ValueRequirement(string LocusCode, decimal? Minimum, decimal? Maximum) : TraitRequirement(LocusCode);
