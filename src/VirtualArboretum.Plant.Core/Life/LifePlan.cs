using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Rules;

namespace VirtualArboretum.Plant.Core.Life;

/// <summary>
/// When each stage ends and each milestone falls, in biological seconds. Worked out from the rules the plant was
/// planted with, which hold for its whole life (ADR 0017, Decision 8). For a plant that flowers again and again these are
/// the ages of its first flowering; a later one is as much later as its offsets say.
/// </summary>
internal sealed class LifePlan
{
    private const double SecondsPerDay = 86400;

    private readonly long[] _stageEnds;

    public LifePlan(Phenotype phenotype, LifePattern pattern, Individuality individuality)
    {
        var shares = pattern.StageShares.InOrder;
        _stageEnds = new long[shares.Count];
        var end = 0.0;
        for (var i = 0; i < shares.Count; i++)
        {
            end += SecondsOf(shares[i]);
            _stageEnds[i] = (long)Math.Round(end);
        }

        if (pattern.LeavesBetween is { } leaves)
        {
            LeavesBetween = (long)Math.Round(SecondsOf(leaves));

            // However often it flowers, its life ends a LONG after its first flower.
            var longevity = (double)phenotype.GetValue("LONG") * individuality.Longevity * SecondsPerDay;
            var maturity = EndOf(LifeStage.Vegetative);
            _stageEnds[(int)LifeStage.Senescent] = maturity + (long)Math.Round(longevity);
            AgesFrom = maturity + (long)Math.Round((1 - pattern.StageShares.Senescent.Share) * longevity);
        }

        // Flowering is the only stage care can lengthen. Its milestones ignore that, so none can move and happen twice.
        Milestones = pattern.Milestones
            .Select(milestone => (milestone.Code, milestone.Stage, Age: AgeAt(milestone.Stage, milestone.At)))
            .OrderBy(milestone => milestone.Age)
            .ToList();

        double SecondsOf(StageShare share)
        {
            var factor = share.Of == "MAT" ? individuality.Maturity : individuality.Longevity;
            return share.Share * (double)phenotype.GetValue(share.Of) * factor * SecondsPerDay;
        }
    }

    public IReadOnlyList<(string Code, LifeStage Stage, long Age)> Milestones { get; }

    /// <summary>The time with leaves only between two flowerings, or null for a plant that flowers once.</summary>
    public long? LeavesBetween { get; }

    /// <summary>The age from which a plant that flowers again and again starts no more flowerings and grows old.</summary>
    public long AgesFrom { get; }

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
