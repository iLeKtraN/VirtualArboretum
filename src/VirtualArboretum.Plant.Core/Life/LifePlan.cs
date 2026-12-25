using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Rules;

namespace VirtualArboretum.Plant.Core.Life;

/// <summary>
/// When each stage ends and each milestone falls, in biological seconds. Worked out from the rules the plant was
/// planted with, which hold for its whole life (ADR 0017, Decision 8).
/// </summary>
internal sealed class LifePlan
{
    private const double SecondsPerDay = 86400;

    private readonly long[] _stageEnds;

    public LifePlan(Phenotype phenotype, GrowthFormRules form, Individuality individuality)
    {
        var shares = form.StageShares.InOrder;
        _stageEnds = new long[shares.Count];
        var end = 0.0;
        for (var i = 0; i < shares.Count; i++)
        {
            var factor = shares[i].Of == "MAT" ? individuality.Maturity : individuality.Longevity;
            end += shares[i].Share * (double)phenotype.GetValue(shares[i].Of) * factor * SecondsPerDay;
            _stageEnds[i] = (long)Math.Round(end);
        }

        // Flowering is the only stage care can lengthen. Its milestones ignore that, so none can move and happen twice.
        Milestones = form.Milestones
            .Select(milestone => (milestone.Code, milestone.Stage, Age: AgeAt(milestone.Stage, milestone.At)))
            .OrderBy(milestone => milestone.Age)
            .ToList();
    }

    public IReadOnlyList<(string Code, LifeStage Stage, long Age)> Milestones { get; }

    /// <summary>The length of flowering before any deadheading or rebloom.</summary>
    public long FloweringSeconds => EndOf(LifeStage.Flowering) - EndOf(LifeStage.Vegetative);

    /// <summary>The age at which a stage ends, before any deadheading or rebloom.</summary>
    public long EndOf(LifeStage stage) => _stageEnds[(int)stage];

    /// <summary>The age at which a milestone falls.</summary>
    /// <exception cref="KeyNotFoundException">The plant's rules have no such milestone.</exception>
    public long AgeOf(string milestone)
    {
        foreach (var (code, _, age) in Milestones)
        {
            if (code == milestone)
            {
                return age;
            }
        }

        throw new KeyNotFoundException($"The rules have no milestone '{milestone}'.");
    }

    private long AgeAt(LifeStage stage, double share)
    {
        var start = stage == LifeStage.Seed ? 0 : EndOf(stage - 1);
        return start + (long)Math.Round(share * (EndOf(stage) - start));
    }
}
