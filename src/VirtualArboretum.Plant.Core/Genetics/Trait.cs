namespace VirtualArboretum.Plant.Core.Genetics;

/// <summary>A trait a genome carries when every requirement is met.</summary>
/// <param name="EffectPhase">The project phase that builds the trait's effect (ADR 0009).</param>
/// <param name="SelfFeedsBelow">The nutrient level under which the trait feeds the plant, if it does (ADR 0007).</param>
public sealed record Trait(
    string Code,
    string Name,
    int EffectPhase,
    IReadOnlyList<TraitRequirement> Requirements,
    decimal? SelfFeedsBelow = null);

/// <summary>A condition on what one locus expresses, after dominance or blending (ADR 0013).</summary>
public abstract record TraitRequirement(string LocusCode);

/// <summary>The expressed allele must be this one.</summary>
public sealed record AlleleRequirement(string LocusCode, string Symbol) : TraitRequirement(LocusCode);

/// <summary>The expressed value must be within these limits, both inclusive.</summary>
public sealed record ValueRequirement(string LocusCode, decimal? Minimum, decimal? Maximum) : TraitRequirement(LocusCode);
