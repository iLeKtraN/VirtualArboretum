using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.State;

namespace VirtualArboretum.Plant.Core.Life;

/// <summary>
/// Turns a plant into what can be seen of it (SPEC §6). The numbers here only shape the picture. They change nothing
/// about how the plant lives, so they aren't part of the versioned rules.
/// </summary>
internal sealed class Portrait(PlantLife life)
{
    private const double CmPerLeafPair = 10; // times the gene INT
    private const double FewestLeafPairs = 3;
    private const double MostNodes = 64;
    private const double SideShootsPerLeafPair = 0.6;
    private const double FlowersPerCm = 0.15;
    private const double NewHeadsPerFading = 2; // they come twice as fast as heads fade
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

    // Half of the stems beside the first are there at the first flower.
    private double StemsAtFirstFlower => 1 + ((life.Genes.Stems - 1) / 2.0);

    private bool FlowersAgain => life.Plan.LeavesBetween is not null;

    // The time with leaves alone in which it gets the rest of its height and nodes: that of 40% of its grown life, as for its stems.
    // Without such a time it is full-grown at its first full bloom, whatever its genes say.
    private readonly long _growsOnFor = life.Plan.LeavesBetween is > 0 and var leaves
        ? (long)(0.4 * (life.Plan.AgesFrom - life.Plan.EndOf(LifeStage.Vegetative))
            * leaves / (leaves + life.Plan.EndOf(LifeStage.Seeding) - life.Plan.EndOf(LifeStage.Vegetative)))
        : 0;

    /// <summary>
    /// What a plant's size share may fall to while it grows from one age to another, as a share of what it was, so that
    /// its height, leaves and side shoots all stay at least as they are.
    /// </summary>
    public double ShareKept(Growth from, Growth to)
    {
        return from.Age == to.Age ? 1 : Math.Max(
            Kept(HeightOf),
            Math.Max(
                Kept(grown => LeafPairsAt(grown.Age, FewestLeafPairs) * NodeShareOf(grown.NodeSeconds)),
                Kept(grown => SideShootsAt(grown.Age) * NodeShareOf(grown.NodeSeconds))));

        double Kept(Func<Growth, double> grownAt) => grownAt(from) is > 0 and var before ? before / grownAt(to) : 0;
    }

    /// <summary>
    /// One step of growth in height and nodes. After the first full bloom both wait while the plant has buds, flowers or seeds, so
    /// that no flower changes its place and their number stays (ADR 0043).
    /// </summary>
    /// <param name="before">Before the step.</param>
    /// <param name="age">The age after it.</param>
    /// <param name="hasLeavesAlone">Whether it is between two flowerings and has no buds yet.</param>
    public Growth Grow(Growth before, long age, bool hasLeavesAlone)
    {
        var grown = age - before.Age;
        var height = before.HeightSeconds;
        height = height < _fullBloom ? Math.Min(_fullBloom, height + grown)
            : hasLeavesAlone ? Math.Min(_fullBloom + _growsOnFor, height + grown)
            : height;
        return new Growth(age, height, hasLeavesAlone ? Math.Min(_growsOnFor, before.NodeSeconds + grown) : before.NodeSeconds);
    }

    /// <summary>The growth of a plant that was left to grow, with the biological seconds that it had leaves alone after its first flowering.</summary>
    public Growth GrownTo(long age, long leavesAlone) =>
        new(age, Math.Min(age, _fullBloom) + Math.Min(_growsOnFor, leavesAlone), Math.Min(_growsOnFor, leavesAlone));

    /// <summary>The height in cm of a plant that has grown so far.</summary>
    /// <param name="growth">How far it has grown.</param>
    /// <param name="sizeShare">The share of its full size that its care lets it reach.</param>
    /// <param name="sizeLoss">The share of it that was lost.</param>
    public double HeightCm(Growth growth, double sizeShare, double sizeLoss) => life.FullHeightCm * sizeShare * (1 - sizeLoss) * HeightOf(growth);

    /// <summary>The growth at which a plant that is too tall for its place is only just as tall as given. Its nodes stay.</summary>
    public Growth HoldAt(double heightCm, Growth growth, double sizeShare, double sizeLoss)
    {
        var (low, high) = (0L, growth.HeightSeconds);
        while (high - low > 1)
        {
            var middle = low + ((high - low) / 2);
            (low, high) = HeightCm(growth with { HeightSeconds = middle }, sizeShare, sizeLoss) <= heightCm ? (middle, high) : (low, middle);
        }

        return growth with { HeightSeconds = low };
    }

    /// <summary>The growth of a plant as it was saved.</summary>
    public Growth GrowthOf(PlantCheckpoint plant) => new(
        plant.BiologicalAgeSeconds, plant.HeightSeconds ?? Math.Min(plant.BiologicalAgeSeconds, _fullBloom), plant.NodeSeconds);

    /// <summary>The age at which the buds of a flowering start to form.</summary>
    public long BudsFormAt(long rebloomOffsetSeconds) => _budsForming + (FlowersAgain ? rebloomOffsetSeconds : 0);

    /// <summary>
    /// How many heads one cut of the spent flowers takes: as many as are more spent than not and bear no pod, and at least one if there
    /// is any without a pod (ADR 0041).
    /// </summary>
    public int CountSpentHeads(PlantCheckpoint plant, IReadOnlyCollection<int> withPod)
    {
        var flowers = Draw(plant, isDaylight: true, autumn: 0).Flowers;
        var opened = FlowerHeads.Left((int)Math.Ceiling(flowers.Opened), flowers.Pruned, withPod);
        var spent = opened.Take((int)Math.Round(flowers.Spent, MidpointRounding.AwayFromZero)).Count(IsFree);
        return Math.Min(opened.Count(IsFree), Math.Max(1, spent));

        bool IsFree(int head) => !withPod.Contains(head);
    }

    /// <summary>How many new heads there are after some more growth in flower: in the end one for each that was pruned, or fewer by the gene NBD.</summary>
    public double GrowNewHeads(PlantCheckpoint plant, double biologicalDays)
    {
        var most = plant.PrunedHeads * life.Genes.NewBuds;
        if (plant.NewHeads >= most)
        {
            return plant.NewHeads;
        }

        var flowers = Draw(plant, isDaylight: true, autumn: 0).Flowers;
        var ownHeads = Math.Max(1, flowers.Buds + flowers.Pruned - plant.NewHeads);
        return Math.Min(most, plant.NewHeads + (ownHeads * NewHeadsPerFading * life.Pattern.SpentFlowersPerBiologicalDay * biologicalDays));
    }

    public PlantLooks Draw(PlantCheckpoint plant, bool isDaylight, double autumn, bool isFullMoon = false)
    {
        var (age, condition) = (plant.BiologicalAgeSeconds, plant.State.Condition);
        var fullHeight = life.FullHeightCm * SizeShareOf(plant) * (1 - condition.SizeLoss);
        var growth = GrowthOf(plant);
        var fullLeafPairs = Math.Max(FewestLeafPairs, fullHeight / (CmPerLeafPair * life.Genes.NodeDistance) * NodeShareOf(growth.NodeSeconds));
        var leafPairs = LeafPairsAt(age, fullLeafPairs);
        var (seeding, ageing) = (ShareOf(LifeStage.Seeding, plant), ShareOf(LifeStage.Senescent, plant));

        return new PlantLooks
        {
            HeightCm = Math.Round(fullHeight * HeightOf(growth), 1),
            LeafPairs = Round(leafPairs),
            FallenLeafPairs = Round(leafPairs * ShareFallen(plant, autumn)),
            SideShoots = Round(SideShootsAt(age) * fullLeafPairs * SideShootsPerLeafPair),
            Flowers = FlowersAgain ? DrawFlowersOfNow(plant, seeding) : DrawFlowers(plant, seeding),
            Droop = Round(DrawDroop(plant)),
            Browning = Round(DrawBrowning(plant, ageing)),
            IsDaylight = isDaylight,
            Plant = DrawPart(life.Phenotype, plant, isDaylight, isFullMoon),
            Branch = DrawBranch(plant, isDaylight, isFullMoon),
            Bush = life.Genes is { Woodiness: >= 0.5 } or { Stems: > 1 } || life.Rest is not null ? DrawBush(plant, autumn) : null,
        };
    }

    /// <summary>The same plant in the plant language. The formulas are in contract/plant-language.md, section 4, "How far it is".</summary>
    public PlantDna ReadDna(PlantCheckpoint plant, PlantLooks looks, double autumn)
    {
        var age = plant.BiologicalAgeSeconds;
        var nodes = LeafPairsAt(age, FirstNodes) + ((FullNodes - FirstNodes) * ShareGrownOn(plant.NodeSeconds));
        var budsAt = BudsFormAt(plant.State.Development.RebloomOffsetSeconds);
        return new PlantDna
        {
            Genes = ShownGenes.Of(life.Phenotype, plant.State.DiscoveredTraits),
            State = new DnaState(
                looks.HeightCm,
                Round(nodes),
                Round(StemsAt(age)),
                nodes > BranchesFrom ? BranchesFrom : null,
                looks.Flowers.Buds > 0 ? Math.Max(1, (int)StemsAt(Math.Min(age, budsAt))) : null,
                Round(LeafSizeOf(plant)),
                Round(ShareFallen(plant, autumn)),
                looks.Droop),
            Branch = looks.Branch is { } branch && life.Sport is { } sport
                ? new DnaBranch(
                    $"1/{Math.Max(1, ((int)LeafPairsAt(sport.AgeSeconds, FirstNodes) + 1) / 2)}.0",
                    branch.Size,
                    branch.Part is null ? null : ShownGenes.Of(sport.Phenotype, plant.State.DiscoveredTraits))
                : null,
            HasBudded = age > _budsForming,
        };
    }

    // By the genes alone: a plant that differs in height or was kept badly has as many nodes, closer together or further apart.
    private double FullNodes => Math.Clamp((double)life.Phenotype.GetValue("HGT") / (CmPerLeafPair * life.Genes.NodeDistance), FewestLeafPairs, MostNodes);

    private double FirstNodes => _growsOnFor > 0 ? Math.Clamp(life.Genes.NodesAtFirstFlower * FullNodes, FewestLeafPairs, FullNodes) : FullNodes;

    private double NodeShareOf(long nodeSeconds) => double.Lerp(FirstNodes / FullNodes, 1, ShareGrownOn(nodeSeconds));

    private double HeightOf(Growth growth) => HeightAt(growth.HeightSeconds) * FurtherHeightAt(growth.HeightSeconds);

    // Of the height that comes after the first full bloom.
    private double FurtherHeightAt(long heightSeconds) =>
        _growsOnFor > 0 ? double.Lerp(life.Genes.HeightAtFirstFlower, 1, ShareGrownOn(heightSeconds - _fullBloom)) : 1;

    private double ShareGrownOn(long seconds) => _growsOnFor > 0 ? Math.Clamp((double)seconds / _growsOnFor, 0, 1) : 1;

    private int BranchesFrom => Math.Max(2, (int)Math.Ceiling(Math.Round(life.Genes.ClearShare * FullNodes, 9)));

    // How far each part has grown at an age. The share kept and the picture must follow the same lines.
    private double HeightAt(long age) => Along(age, (_germinated, 0), (_secondLeafPair, 0.1), (_halfHeight, 0.5), (_firstFlower, 0.9), (_fullBloom, 1));

    private double LeafPairsAt(long age, double full) => Along(age, (_trueLeaves, 0), (_secondLeafPair, 1), (_fullLeaf, full));

    private double SideShootsAt(long age) => Along(age, (_sideShoots, 0), (_budsForming, 1));

    private double SizeShareOf(PlantCheckpoint plant) => plant.SizeShare ?? life.SizeShareOf(plant.State.Condition.Average);

    private BushLooks DrawBush(PlantCheckpoint plant, double autumn)
    {
        var isAsleep = IsAsleep(plant);
        return new BushLooks(
            Round(StemsAt(plant.BiologicalAgeSeconds)),
            Round(LeafSizeOf(plant)),
            isAsleep ? 0 : Round(autumn),
            isAsleep);
    }

    // It has as many as it ever will after 40% of its grown life, which is about its third year.
    private double StemsAt(long age) => Along(
        age, (_sideShoots, 1), (_firstFlower, StemsAtFirstFlower), (_firstFlower + (0.4 * (life.Plan.AgesFrom - _firstFlower)), life.Genes.Stems));

    // After a rest, a plant that lost every leaf gets them all out again at once, small at first. One that kept some gets the others back.
    private double LeafSizeOf(PlantCheckpoint plant) => life.Genes.EvergreenShare > 0 ? 1 : IsAsleep(plant) ? 0 : LeafedOut(plant);

    private static double LeafedOut(PlantCheckpoint plant) => plant.WokeAt is { } woke ? Math.Clamp((plant.AsOf - woke).TotalDays / LeafingOutDays, 0, 1) : 1;

    // Most leaves fall in the last days before its rest, and the others when it begins.
    private double ShareFallen(PlantCheckpoint plant, double autumn)
    {
        var ageing = ShareOf(LifeStage.Senescent, plant);
        if (!FlowersAgain && life.Rest is null)
        {
            return (0.25 * ShareOf(LifeStage.Seeding, plant)) + (0.35 * ageing);
        }

        var evergreen = life.Genes.EvergreenShare;
        return IsAsleep(plant) ? 1 - evergreen : Math.Max(
            0.35 * ageing,
            (1 - evergreen) * Math.Max(0.8 * Along(autumn, (0.6, 0), (1, 1)), evergreen > 0 ? 1 - LeafedOut(plant) : 0));
    }

    private FlowerLooks DrawFlowers(PlantCheckpoint plant, double seeding)
    {
        var age = plant.BiologicalAgeSeconds;
        var most = Math.Max(1, Math.Round(life.FullHeightCm * FlowersPerCm * SizeShareOf(plant)));
        var opened = age < _firstFlower ? 0 : Along(age, (_firstFlower, Math.Min(1, most)), (_fullBloom, most));
        return CountHeads(plant, Along(age, (_budsForming, 0), (_firstFlower, most)), opened, seeding);
    }

    // For a plant that flowers again and again, these come and go. Between flowerings there is only the next one's buds.
    private FlowerLooks DrawFlowersOfNow(PlantCheckpoint plant, double seeding)
    {
        var (age, development) = (plant.BiologicalAgeSeconds, plant.State.Development);
        if (IsAsleep(plant) || plant.Stage == LifeStage.Senescent)
        {
            return new FlowerLooks(0, 0, 0, 0, 0);
        }

        // More stems bear more flowers.
        var most = Math.Max(1, Math.Round(
            life.FullHeightCm * FlowersPerCm * SizeShareOf(plant) * FurtherHeightAt(GrowthOf(plant).HeightSeconds) * Math.Max(1, StemsAt(age) / StemsAtFirstFlower)));
        var start = _firstFlower + development.RebloomOffsetSeconds;
        var opened = plant.Stage < LifeStage.Flowering ? 0
            : plant.Stage > LifeStage.Flowering || development.Flush > 1 ? most
            : Along(age, (start, 1), (start + _fullBloom - _firstFlower, most));
        var buds = plant.Stage > LifeStage.Vegetative ? most : Along(age, (start - _firstFlower + _budsForming, 0), (start, most));
        return CountHeads(plant, buds, opened, seeding);
    }

    // Pruned heads are gone, whatever becomes of the others. A plant in flower is never bare: when the last one is cut, a new one is there at once.
    private static FlowerLooks CountHeads(PlantCheckpoint plant, double formed, double opened, double seeding)
    {
        var openedEver = opened > 0 ? Math.Max(opened + plant.NewHeads, plant.PrunedHeads + 1) : 0;
        var left = Math.Max(0, openedEver - plant.PrunedHeads);
        return new FlowerLooks(
            Round(Math.Max(0, Math.Max(formed + plant.NewHeads, openedEver) - plant.PrunedHeads)),
            Round(left),
            Round(Math.Min(left, opened * plant.State.Pruning.SpentFlowers)),
            Round(left * Math.Min(1, 2 * seeding)),
            plant.PrunedHeads);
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

    private BranchLooks? DrawBranch(PlantCheckpoint plant, bool isDaylight, bool isFullMoon)
    {
        if (!plant.HasSport || life.Sport is not { } sport)
        {
            return null;
        }

        return new BranchLooks(
            Round(Along(plant.BiologicalAgeSeconds, (sport.AgeSeconds, 0), (sport.AgeSeconds + BranchGrowthSeconds, 1))),
            plant.State.Pruning.RemovedBranches.Contains(SportBranch.OnlyKey) ? null : DrawPart(sport.Phenotype, plant, isDaylight, isFullMoon));
    }

    /// <summary>
    /// A hidden trait is found in the hour it first shows (ADR 0021), so one that isn't found yet is left out. The rest
    /// is whether it can be seen at this moment.
    /// </summary>
    private static PartLooks DrawPart(Phenotype phenotype, PlantCheckpoint plant, bool isDaylight, bool isFullMoon)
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
            Iridescence = Has("IRI") ? Value("IRII") : null,
            MoonBloom = Has("MNB") ? new MoonBloomLooks(isFullMoon && plant.IsAlive && plant.Stage == LifeStage.Flowering) : null,
            SapHue = Has("XSP") ? Value("XSPH") : null,
            FollowsSun = Has("SUN") && isAwake,
            PodSound = Has("PODR") ? PodSound.Rattling : Has("PODX") ? PodSound.Popping : null,
            StemHabit = Has("FRMW") ? StemHabit.Weeping : Has("FRMK") ? StemHabit.Corkscrew : null,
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

/// <summary>How far a plant has grown, in biological seconds. Only the age always goes on.</summary>
/// <param name="Age">How old it is.</param>
/// <param name="HeightSeconds">How far its height has come, on the same line as its age up to the first full bloom.</param>
/// <param name="NodeSeconds">How long it has grown nodes since its first flowering.</param>
internal readonly record struct Growth(long Age, long HeightSeconds, long NodeSeconds);
