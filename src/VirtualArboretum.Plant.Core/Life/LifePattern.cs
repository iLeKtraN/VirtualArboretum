using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Rules;

namespace VirtualArboretum.Plant.Core.Life;

/// <summary>What the rules make of one plant's genes: the course of its life, and how it stands thirst, hunger and cold.</summary>
/// <param name="LeavesBetween">The time with leaves only between two flowerings, or null for a plant that flowers once and then ages.</param>
/// <param name="FrostStressLimit">The stress above which frost adds no more, or null if it can kill.</param>
/// <param name="Rest">When it rests in the cold, or null if it never does.</param>
internal sealed record LifePattern(
    double NutrientsPerBiologicalDay,
    double DryingFactor,
    double StressRiseFactor,
    double DeadheadCap,
    double SpentFlowersPerBiologicalDay,
    StageShareRules StageShares,
    StageShare? LeavesBetween,
    double? FrostStressLimit,
    RestRules? Rest,
    IReadOnlyList<MilestoneRules> Milestones)
{
    /// <exception cref="NotSupportedException">The rules don't cover the plant's genes.</exception>
    public static LifePattern Of(CoreRules rules, Phenotype phenotype) =>
        rules.Life is { } life ? FromGenes(rules, life, phenotype) : FromGrowthForm(rules, phenotype);

    private static LifePattern FromGenes(CoreRules rules, LifeRules life, Phenotype phenotype)
    {
        // Only an annual was ever planted while plants had a growth form.
        if (phenotype.GrowthForm is { } form and not "a")
        {
            throw new NotSupportedException($"Core rules version {rules.Version} have no growth form '{form}'.");
        }

        var genes = LifeGenes.Of(phenotype);
        var ageing = life.Ageing.Base + (life.Ageing.WodEffect * genes.Woodiness);
        var cycle = (1 - ageing) / genes.Flowerings;
        var (flowering, seeding) = life.FloweringToSeeding;
        var inFlower = cycle * (1 - genes.LeafyShare) * flowering / (flowering + seeding);
        var floweringDays = inFlower * (double)phenotype.GetValue("LONG");
        var first = life.UntilFirstFlower;
        var frostLimit = life.FrostStressLimit.Base + (life.FrostStressLimit.HrdEffect * genes.Hardiness);
        var use = life.NutrientUse;
        return new LifePattern(
            use.Base * (1 + (use.WodEffect * genes.Woodiness)) * (use.NutOffset + (double)phenotype.GetValue("NUT")) / (double)phenotype.GetValue("PACE"),
            1 + (life.DryingWodEffect * genes.Woodiness),
            1 + (life.StressRiseWodEffect * genes.Woodiness),
            life.DeadheadCap,
            rules.Prune.SpentFlowersPerBiologicalDay * Math.Min(1, life.FadesSlowerAfterDays / floweringDays),
            new StageShareRules(
                new StageShare("MAT", first.Seed), new StageShare("MAT", first.Seedling), new StageShare("MAT", first.Vegetative),
                new StageShare("LONG", inFlower), new StageShare("LONG", inFlower * seeding / flowering), new StageShare("LONG", ageing)),
            genes is { Flowerings: 1, LeafyShare: 0 } ? null : new StageShare("LONG", cycle * genes.LeafyShare),
            frostLimit < 1 ? frostLimit : null,
            genes.RestsBelow > 0 ? new RestRules(genes.RestsBelow, genes.RestsBelow + life.Rest.WakesWarmerBy, life.Rest.DryingFactor) : null,
            life.Milestones);
    }

    private static LifePattern FromGrowthForm(CoreRules rules, Phenotype phenotype)
    {
        var form = rules.GetGrowthForm(phenotype.GrowthForm ?? throw new NotSupportedException($"Core rules version {rules.Version} need a growth form."));
        var use = form.NutrientUsePerBiologicalDay;
        return new LifePattern(
            use.Base * (use.NutOffset + (double)phenotype.GetValue("NUT")),
            form.Perennial?.DryingFactor ?? 1,
            form.Perennial?.StressRiseFactor ?? 1,
            form.DeadheadCap,
            form.Perennial?.SpentFlowersPerBiologicalDay ?? rules.Prune.SpentFlowersPerBiologicalDay,
            form.StageShares,
            form.Perennial?.LeavesBetween,
            form.Perennial?.FrostStressLimit,
            form.Perennial?.Rest,
            form.Milestones);
    }
}
