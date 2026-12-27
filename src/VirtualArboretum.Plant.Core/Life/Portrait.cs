using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.State;

namespace VirtualArboretum.Plant.Core.Life;

/// <summary>
/// Turns a plant into what can be seen of it (SPEC §6). The numbers here only shape the picture. They change nothing
/// about how the plant lives, so they aren't part of the versioned rules.
/// </summary>
internal sealed class Portrait(PlantLife life)
{
    private const double CmPerLeafPair = 10;
    private const double FewestLeafPairs = 3;
    private const double SideShootsPerLeafPair = 0.6;
    private const double FlowersPerCm = 0.15;
    private const double StemsAtFirstFlower = 5;
    private const double MostStems = 9;
    private const double LeafingOutDays = 12; // real ones
    private const long BranchGrowthSeconds = 10 * 86400; // biological

    private readonly long _germinated = life.Plan.EndOf(LifeStage.Seed);
    private readonly long _firstFlower = life.Plan.EndOf(LifeStage.Vegetative);
    private readonly long _trueLeaves = life.Plan.AgeOf("true_leaves");
    private readonly long _secondLeafPair = life.Plan.AgeOf("second_leaf_pair");
    private readonly long _sideShoots = life.Plan.AgeOf("side_shoots");
    private readonly long _halfHeight = life.Plan.AgeOf("half_height");
    private readonly long _fullLeaf = life.Plan.AgeOf("full_leaf");
    private readonly long _budsForming = life.Plan.AgeOf("buds_forming");
    private readonly long _fullBloom = life.Plan.AgeOf("full_bloom");

    /// <summary>The age at which the plant looks its best.</summary>
    public long FullBloom => _fullBloom;

    private bool FlowersAgain => life.Plan.LeavesBetween is not null;

    public PlantLooks Draw(PlantCheckpoint plant, bool isDaylight, double autumn)
    {
        var (age, condition) = (plant.BiologicalAgeSeconds, plant.State.Condition);
        var fullHeight = life.FullHeightCm * life.HeightShare(condition);
        var fullLeafPairs = Math.Max(FewestLeafPairs, fullHeight / CmPerLeafPair);
        var leafPairs = Along(age, (_trueLeaves, 0), (_secondLeafPair, 1), (_fullLeaf, fullLeafPairs));
        var (seeding, ageing) = (ShareOf(LifeStage.Seeding, plant), ShareOf(LifeStage.Senescent, plant));

        return new PlantLooks
        {
            HeightCm = Math.Round(fullHeight * Along(age, (_germinated, 0), (_secondLeafPair, 0.1), (_halfHeight, 0.5), (_firstFlower, 0.9), (_fullBloom, 1)), 1),
            LeafPairs = Round(leafPairs),
            FallenLeafPairs = Round(leafPairs * (FlowersAgain ? ShareFallenFromBush(plant, autumn, ageing) : (0.25 * seeding) + (0.35 * ageing))),
            SideShoots = Round(Along(age, (_sideShoots, 0), (_budsForming, fullLeafPairs * SideShootsPerLeafPair))),
            Flowers = FlowersAgain ? DrawFlowersOfNow(plant, seeding) : DrawFlowers(plant, seeding),
            Droop = Round(DrawDroop(plant)),
            Browning = Round(DrawBrowning(plant, ageing)),
            IsDaylight = isDaylight,
            Plant = DrawPart(life.Phenotype, plant, isDaylight),
            Branch = DrawBranch(plant, isDaylight),
            Bush = FlowersAgain ? DrawBush(plant, autumn) : null,
        };
    }

    private BushLooks DrawBush(PlantCheckpoint plant, double autumn)
    {
        var isAsleep = IsAsleep(plant);
        return new BushLooks(
            Round(StemsOf(plant)),
            isAsleep ? 0 : plant.WokeAt is { } woke ? Round(Math.Clamp((plant.AsOf - woke).TotalDays / LeafingOutDays, 0, 1)) : 1,
            isAsleep ? 0 : Round(autumn),
            isAsleep);
    }

    // It has as many as it ever will after 40% of its grown life, which is about its third year.
    private double StemsOf(PlantCheckpoint plant) => Along(
        plant.BiologicalAgeSeconds, (_sideShoots, 1), (_firstFlower, StemsAtFirstFlower), (_firstFlower + (0.4 * (life.Plan.AgesFrom - _firstFlower)), MostStems));

    // Most leaves fall in the last days before its rest, and the others when it begins.
    private static double ShareFallenFromBush(PlantCheckpoint plant, double autumn, double ageing) =>
        IsAsleep(plant) ? 1 : Math.Max(0.35 * ageing, 0.8 * Along(autumn, (0.6, 0), (1, 1)));

    private FlowerLooks DrawFlowers(PlantCheckpoint plant, double seeding)
    {
        var age = plant.BiologicalAgeSeconds;
        var most = Math.Max(1, Math.Round(life.FullHeightCm * FlowersPerCm * life.FlowerShare(plant.State.Condition)));
        var opened = age < _firstFlower ? 0 : Along(age, (_firstFlower, Math.Min(1, most)), (_fullBloom, most));
        return new FlowerLooks(
            Round(Along(age, (_budsForming, 0), (_firstFlower, most))),
            Round(opened),
            Round(opened * plant.State.Pruning.SpentFlowers),
            Round(opened * Math.Min(1, 2 * seeding)));
    }

    // For a plant that flowers again and again, these come and go. Between flowerings there is only the next one's buds.
    private FlowerLooks DrawFlowersOfNow(PlantCheckpoint plant, double seeding)
    {
        var (age, development) = (plant.BiologicalAgeSeconds, plant.State.Development);
        if (IsAsleep(plant) || plant.Stage == LifeStage.Senescent)
        {
            return new FlowerLooks(0, 0, 0, 0);
        }

        // More stems bear more flowers.
        var most = Math.Max(1, Math.Round(
            life.FullHeightCm * FlowersPerCm * life.FlowerShare(plant.State.Condition) * Math.Max(1, StemsOf(plant) / StemsAtFirstFlower)));
        var start = _firstFlower + development.RebloomOffsetSeconds;
        var opened = plant.Stage < LifeStage.Flowering ? 0
            : plant.Stage > LifeStage.Flowering || development.Flush > 1 ? most
            : Along(age, (start, 1), (start + _fullBloom - _firstFlower, most));
        return new FlowerLooks(
            Round(plant.Stage > LifeStage.Vegetative ? most : Along(age, (start - _firstFlower + _budsForming, 0), (start, most))),
            Round(opened),
            Round(opened * plant.State.Pruning.SpentFlowers),
            Round(opened * Math.Min(1, 2 * seeding)));
    }

    private static bool IsAsleep(PlantCheckpoint plant) => plant.State.Dormancy is { Reason: DormancyReason.Winter };

    // Leaves sink with stress. Stress takes days to fall, but water lifts them part of the way at once.
    private double DrawDroop(PlantCheckpoint plant)
    {
        if (plant.State.Dormancy is not null)
        {
            return IsAsleep(plant) ? 0 : 1;
        }

        var bands = life.Rules.Stress.Bands;
        var sunk = Along(plant.State.Condition.Stress, (0, 0), (bands.Stressed, 0.25), (bands.Wilting, 0.6), (bands.Dying, 0.9), (1, 1));
        var dryBelow = life.Rules.Needs.DryBelow;
        return sunk * Along(plant.State.Needs.Hydration, (dryBelow, 1), (dryBelow + 0.25, 0.6));
    }

    private double DrawBrowning(PlantCheckpoint plant, double ageing)
    {
        if (!plant.IsAlive || plant.State.Dormancy is { Reason: DormancyReason.Drought })
        {
            return 1;
        }

        var dying = Along(plant.State.Condition.Stress, (life.Rules.Stress.Bands.Dying, 0), (1, 0.9));
        return 1 - ((1 - (0.6 * plant.State.Pruning.DamagedGrowth)) * (1 - dying) * (1 - (0.9 * ageing)));
    }

    private BranchLooks? DrawBranch(PlantCheckpoint plant, bool isDaylight)
    {
        if (!plant.HasSport || life.Sport is not { } sport)
        {
            return null;
        }

        return new BranchLooks(
            Round(Along(plant.BiologicalAgeSeconds, (sport.AgeSeconds, 0), (sport.AgeSeconds + BranchGrowthSeconds, 1))),
            plant.State.Pruning.RemovedBranches.Contains(SportBranch.OnlyKey) ? null : DrawPart(sport.Phenotype, plant, isDaylight));
    }

    /// <summary>
    /// A hidden trait is found in the hour it first shows (ADR 0021), so one that isn't found yet is left out. The rest
    /// is whether it can be seen at this moment.
    /// </summary>
    private static PartLooks DrawPart(Phenotype phenotype, PlantCheckpoint plant, bool isDaylight)
    {
        var isAwake = plant.IsAlive && plant.State.Dormancy is null;
        var character = Character.Of(phenotype);
        return new PartLooks
        {
            LeafForm = character.LeafForm,
            HasGlands = character.HasGlands,
            Hairs = Value("TRI"),
            FlowerColour = character.FlowerColour,
            PetalForm = character.PetalForm,
            HasStickyTraps = Has("CARN"),
            Glow = Has("LUM") && isAwake && !isDaylight
                ? new GlowLooks(Value("LUMH"), Value("LUMI"), phenotype.GetAllele("LUMP").Symbol == "p")
                : null,
            Mimicry = Has("MIME") ? Mimic(MimicryPattern.EyeSpots) : Has("MIMB") ? Mimic(MimicryPattern.Bee) : Has("MIMM") ? Mimic(MimicryPattern.MothWing) : null,
            ClosingSpeed = Has("TCH") && isAwake ? Value("TCHS") : null,
            Scent = Has("NFR") && isAwake && !isDaylight && plant.Stage == LifeStage.Flowering ? Value("NFRI") : null,
            MoodHue = Has("MOOD") && isAwake && plant.State.Condition.Band >= ConditionBand.Stressed ? Value("MOODH") : null,
            ThornLength = Has("THN") ? Value("THNL") : null,
            FrostPattern = Has("FRS") ? Value("FRSD") : null,
        };

        bool Has(string trait) => phenotype.HasTrait(trait) && plant.State.DiscoveredTraits.Contains(trait);

        double Value(string locus) => (double)phenotype.GetValue(locus);

        MimicryLooks Mimic(MimicryPattern pattern) => new(pattern, Value("MIMF"));
    }

    /// <summary>How far through one of the last two stages the plant is, 0 to 1. Deadheading and a rebloom put both off.</summary>
    private double ShareOf(LifeStage stage, PlantCheckpoint plant)
    {
        if (plant.Stage < stage)
        {
            return 0;
        }

        if (FlowersAgain && stage == LifeStage.Senescent)
        {
            return Along(plant.BiologicalAgeSeconds, (life.Plan.AgesFrom, 0), (life.Plan.EndOf(stage), 1));
        }

        var development = plant.State.Development;
        var delay = development.DeadheadOffsetSeconds + development.RebloomOffsetSeconds;
        return Along(plant.BiologicalAgeSeconds, (life.Plan.EndOf(stage - 1) + delay, 0), (life.Plan.EndOf(stage) + delay, 1));
    }

    /// <summary>A value on the line through these points, level before the first and after the last.</summary>
    private static double Along(double at, params ReadOnlySpan<(double At, double Value)> points)
    {
        for (var i = 0; i < points.Length; i++)
        {
            if (at < points[i].At)
            {
                return i == 0
                    ? points[0].Value
                    : double.Lerp(points[i - 1].Value, points[i].Value, (at - points[i - 1].At) / (points[i].At - points[i - 1].At));
            }
        }

        return points[^1].Value;
    }

    private static double Round(double value) => Math.Round(value, 3);
}
