using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Rules;
using VirtualArboretum.Plant.Core.State;

namespace VirtualArboretum.Plant.Core.Life;

/// <summary>
/// Ages one plant (ADR 0001, 0017). Everything that stays the same through a catch-up is given here; the plant itself
/// goes in and comes out as a <see cref="PlantCheckpoint"/>. Nothing is saved and no clock is read, so the same inputs
/// always give the same life, however the time is split.
/// </summary>
public sealed class PlantLife
{
    private readonly DateTimeOffset _plantedAt;
    private readonly int _lifeRulesVersion;
    private readonly double _spread;
    private readonly PlantStart _start;
    private readonly double? _startWater;
    private readonly Func<PlantLife> _typical;

    /// <param name="genome">The plant's germline genome.</param>
    /// <param name="randomSeed">The plant's own seed, which settles how it differs from others and whether it will have a sport.</param>
    /// <param name="plantedAt">When its life starts, on a step boundary (ADR 0017, Decision 4).</param>
    /// <param name="rules">The rules in force now.</param>
    /// <param name="lifeRules">The rules it was planted with, which fix its stages, milestones and differences for life.</param>
    /// <param name="compressionFactor">Biological time per world time, before the pace gene (ADR 0002).</param>
    /// <param name="start">How it was planted.</param>
    /// <param name="startWater">The water it starts with, if it came up by itself, or null for one that was watered while it was planted (ADR 0044, E4).</param>
    /// <exception cref="NotSupportedException">The rules don't cover the plant's genes.</exception>
    public PlantLife(
        Genome genome, long randomSeed, DateTimeOffset plantedAt, CoreRules rules, CoreRules lifeRules, double compressionFactor,
        PlantStart start = PlantStart.Seed, double? startWater = null)
    {
        ArgumentNullException.ThrowIfNull(genome);
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(lifeRules);
        RequireOnGrid(plantedAt, nameof(plantedAt));
        if (!(compressionFactor > 0 && double.IsFinite(compressionFactor)))
        {
            throw new ArgumentOutOfRangeException(nameof(compressionFactor), compressionFactor, "Must be a positive number.");
        }

        _plantedAt = plantedAt;
        _lifeRulesVersion = lifeRules.Version;
        _start = start;
        _startWater = startWater;
        _spread = lifeRules.Individuality.Spread;
        Catalogue = genome.Catalogue;
        Phenotype = Phenotype.Express(genome);
        Rules = rules;

        Pattern = LifePattern.Of(rules, Phenotype);
        Genes = LifeGenes.Of(Phenotype);
        var individuality = Individuality.Draw(randomSeed, lifeRules.Individuality.Spread);
        FullHeightCm = (double)Phenotype.GetValue("HGT") * individuality.Height;
        Plan = new LifePlan(Phenotype, LifePattern.Of(lifeRules, Phenotype), individuality);
        Sport = new SportOptions(genome).Draw(randomSeed, Plan, lifeRules.Sports);
        GrowthSecondsPerStep = (long)Math.Round(StepGrid.Step.TotalSeconds * compressionFactor * (double)Phenotype.GetValue("PACE"));
        Portrait = new Portrait(this);
        _typical = () => new PlantLife(
            genome, randomSeed, plantedAt, rules, lifeRules with { Individuality = new IndividualityRules(Spread: 0) }, compressionFactor, start, startWater);
    }

    internal GeneCatalogue Catalogue { get; }

    internal Phenotype Phenotype { get; }

    internal CoreRules Rules { get; }

    internal LifePattern Pattern { get; }

    internal LifeGenes Genes { get; }

    /// <summary>The height this plant reaches if it is kept well.</summary>
    internal double FullHeightCm { get; }

    internal LifePlan Plan { get; }

    /// <summary>The sport this plant will have if it lives long enough, or null. The same for its whole life.</summary>
    internal Sport? Sport { get; }

    internal Portrait Portrait { get; }

    /// <summary>Biological seconds gained in one step of growth.</summary>
    internal long GrowthSecondsPerStep { get; }

    /// <summary>When it rests in the cold, for which the weather of the ten days before counts, or null if it never does (ADR 0037).</summary>
    public RestRules? Rest => Pattern.Rest;

    /// <summary>How woody it is, from 0 for a green plant to 1. The soil goes by it (ADR 0044).</summary>
    public double Woodiness => Genes.Woodiness;

    /// <summary>How much food it takes while it grows older by some biological seconds, in full meters.</summary>
    public double FoodTakenIn(long biologicalSeconds) => Pattern.NutrientsPerBiologicalDay * biologicalSeconds / 86400;

    /// <summary>The plant at the moment its life starts. A sapling has its time as a seedling behind it.</summary>
    public PlantCheckpoint Start() => new()
    {
        AsOf = _plantedAt,
        Stage = _start == PlantStart.Sapling ? LifeStage.Vegetative : LifeStage.Seed,
        IsAlive = true,
        BiologicalAgeSeconds = _start == PlantStart.Sapling ? Plan.EndOf(LifeStage.Seedling) : 0,
        HasSport = false,
        State = new PlantState
        {
            Needs = new PlantNeeds(_startWater ?? Rules.Needs.Start.Hydration, Rules.Needs.Start.Nutrients),
            Condition = new PlantCondition(ConditionBand.Healthy, Stress: 0, Average: 1, SizeLoss: 0),
            Development = new PlantDevelopment(Cycle: 1, Flush: 1, DeadheadOffsetSeconds: 0, RebloomOffsetSeconds: 0, _lifeRulesVersion),
            Pruning = new PlantPruning(SpentFlowers: 0, DamagedGrowth: 0, RemovedBranches: []),
            Dormancy = null,
            DiscoveredTraits = [],
        },
        SizeShare = 1,
    };

    /// <summary>Lives the hours from a checkpoint to a later step boundary, or to the plant's death.</summary>
    /// <param name="from">Where to start.</param>
    /// <param name="to">The step boundary to stop at.</param>
    /// <param name="care">
    /// Every care event since the checkpoint, oldest first. Later ones than <paramref name="to"/> are left for the next
    /// catch-up. Care given in the hour before a new plant's life starts counts in its first step.
    /// </param>
    /// <param name="environment">The world, already set up for the plant's place.</param>
    public PlantAdvance Advance(PlantCheckpoint from, DateTimeOffset to, IReadOnlyList<CareEvent> care, IEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(from);
        RequireOnGrid(to, nameof(to));
        if (from.IsAlive && to < from.AsOf)
        {
            throw new ArgumentException("Can't go back in time.", nameof(to));
        }

        var walk = Walk(from, to, care, environment, stopAtEvent: false);
        return new PlantAdvance(walk.ToCheckpoint(), walk.Events, walk.NewSport);
    }

    /// <summary>
    /// Finds what happens to the plant next if nobody does anything more, by living ahead without saving (ADR 0017,
    /// Decision 6). Null if nothing does within <see cref="EnvironmentPort.Horizon"/>, or the plant is dead. Sports and
    /// trait discoveries stay a surprise, so they are passed over.
    /// </summary>
    /// <param name="from">The checkpoint to look ahead from.</param>
    /// <param name="care">Every care event since the checkpoint, as for <see cref="Advance"/>.</param>
    /// <param name="environment">The world, already set up for the plant's place.</param>
    public PredictedEvent? PredictNext(PlantCheckpoint from, IReadOnlyList<CareEvent> care, IEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(from);

        var walk = Walk(from, from.AsOf + EnvironmentPort.Horizon, care, environment, stopAtEvent: true);
        return walk.FirstExpectedEvent is { } next ? new PredictedEvent(next, walk.AsOf) : null;
    }

    /// <summary>
    /// The plant at a moment inside the step after a checkpoint, to show and never to save (ADR 0017, Decision 3).
    /// Care given in that step already counts.
    /// </summary>
    /// <remarks>
    /// A plant about to die is shown as still alive until the step is over, because care given before then still
    /// counts from the start of the step and can save it.
    /// </remarks>
    /// <param name="from">The latest checkpoint.</param>
    /// <param name="now">The moment to show, no more than one step after the checkpoint.</param>
    /// <param name="care">Every care event since the checkpoint, as for <see cref="Advance"/>.</param>
    /// <param name="environment">The world, already set up for the plant's place.</param>
    public PlantCheckpoint Project(PlantCheckpoint from, DateTimeOffset now, IReadOnlyList<CareEvent> care, IEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(care);
        ArgumentNullException.ThrowIfNull(environment);
        EnvironmentPort.RequireUtc(now);

        if (!from.IsAlive)
        {
            return from;
        }

        if (now > from.AsOf + StepGrid.Step)
        {
            throw new ArgumentOutOfRangeException(nameof(now), now, "Catch the plant up first; only one step can be projected.");
        }

        // A new plant can be looked at before its life starts.
        var share = Math.Max(0, (now - from.AsOf) / StepGrid.Step);
        var walk = StartWalk(from, care);
        walk.Step(environment.Sample(from.AsOf), care, share);
        return walk.ToCheckpoint() with { AsOf = now, IsAlive = true };
    }

    /// <summary>
    /// When the plant will next become thirsty and hungry if nobody does anything more, each looked for on its own up to
    /// <see cref="EnvironmentPort.Horizon"/> ahead. Null for a need that doesn't come, or that is already there.
    /// </summary>
    /// <param name="from">The checkpoint to look ahead from.</param>
    /// <param name="care">Every care event since the checkpoint, as for <see cref="Advance"/>.</param>
    /// <param name="environment">The world, already set up for the plant's place.</param>
    public NeedForecast PredictNeeds(PlantCheckpoint from, IReadOnlyList<CareEvent> care, IEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(from);

        var events = Walk(from, from.AsOf + EnvironmentPort.Horizon, care, environment, stopAtEvent: false).Events;
        return new NeedForecast(First(PlantEventKinds.NeedsWater), First(PlantEventKinds.NeedsFood));

        DateTimeOffset? First(string kind) => events.FirstOrDefault(item => item.Kind == kind)?.OccurredAt;
    }

    /// <summary>
    /// Whether a touch now would be the first to make leaves close, which is the only touch to record (ADR 0021,
    /// Decision 2). It lives the coming step with the touch and without it, so it agrees with what a catch-up will find.
    /// </summary>
    /// <param name="from">The latest checkpoint.</param>
    /// <param name="care">Every care event since the checkpoint, as for <see cref="Advance"/>.</param>
    /// <param name="touchedAt">When the touch happened, within the step after the checkpoint.</param>
    /// <param name="environment">The world, already set up for the plant's place.</param>
    public bool IsFirstTouch(PlantCheckpoint from, IReadOnlyList<CareEvent> care, DateTimeOffset touchedAt, IEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(care);

        return !ShowsTouch(care) && ShowsTouch([.. care, new CareEvent(touchedAt, CareAction.Touch)]);

        bool ShowsTouch(IReadOnlyList<CareEvent> given) =>
            Walk(from, from.AsOf + StepGrid.Step, given, environment, stopAtEvent: false)
                .ToCheckpoint().State.DiscoveredTraits.Contains("TCH");
    }

    /// <summary>
    /// Lives a life again from its start and shows the plant at each step boundary on the way (ADR 0028). It is always
    /// day in the pictures, so that a replay doesn't flicker.
    /// </summary>
    /// <param name="to">The step boundary to stop at.</param>
    /// <param name="care">Every care event since planting, oldest first. Later ones than <paramref name="to"/> are left out.</param>
    /// <param name="environment">The world, already set up for the plant's place.</param>
    public PlantReplay Replay(DateTimeOffset to, IReadOnlyList<CareEvent> care, IEnvironment environment)
    {
        RequireOnGrid(to, nameof(to));

        var cold = new ColdAhead(this, environment);
        var start = Start();
        var moments = new List<PlantMoment> { Show(start) };
        var end = Walk(start, to, care, environment, stopAtEvent: false, afterStep: walk => moments.Add(Show(walk.ToCheckpoint()))).ToCheckpoint();
        return new PlantReplay(moments, end);

        PlantMoment Show(PlantCheckpoint plant)
        {
            // Few plants look at the moon, so it is only asked for those.
            var isFullMoon = plant.State.DiscoveredTraits.Contains("MNB") && IsFullMoon(environment.Sample(plant.AsOf));
            return new(plant.AsOf, plant.Stage, plant.State.Development.Cycle, Portrait.Draw(plant, isDaylight: true, cold.AutumnOf(plant), isFullMoon));
        }
    }

    /// <summary>
    /// A healthy plant of these genes at some point of its life, for one that grows wild and isn't lived hour by hour (ADR 0046). Nothing
    /// hidden has been found on it, and its flowers are told only while it has some. Pods tell where they were.
    /// </summary>
    /// <param name="state">What it is doing.</param>
    /// <param name="through">How far through that it is, from 0 to 1.</param>
    /// <param name="years">How old it is among those that flower again and again, from 0 to 1.</param>
    public (PlantLooks Looks, PlantDna Dna) ShowGrown(GrownState state, double through, double years)
    {
        var start = Start();
        var flowers = Plan.EndOf(LifeStage.Vegetative);
        var (cycle, offset, leavesAlone, leafyFrom) = (1, 0L, 0L, Plan.EndOf(LifeStage.Seedling));
        if (Plan.LeavesBetween is { } leaves)
        {
            // Full-grown or nearly so, and not old yet.
            var round = Plan.EndOf(LifeStage.Seeding) - flowers + leaves;
            var most = Math.Max(2, (int)((Plan.AgesFrom - flowers) / round));
            cycle = 2 + (int)((0.3 + (0.6 * years)) * (most - 2));
            offset = (cycle - 1) * round;
            leafyFrom = flowers + offset - leaves;
            leavesAlone = (cycle - 1) * Math.Max(0, Math.Min(leaves, Portrait.BudsFormAt(offset) - leafyFrom));
        }

        var (from, to, stage, spent) = state switch
        {
            GrownState.Flowers => (Portrait.FullBloom + offset, Plan.EndOf(LifeStage.Flowering) + offset, LifeStage.Flowering, 0.5 * through),

            // All pods are there once it is halfway.
            GrownState.Pods => (Halfway(LifeStage.Seeding) + offset, Plan.EndOf(LifeStage.Seeding) + offset - 1, LifeStage.Seeding, 1),
            _ => (Cycles ? leafyFrom : Halfway(LifeStage.Vegetative), Math.Max(leafyFrom, Portrait.BudsFormAt(offset) - 1), LifeStage.Vegetative, 0.0),
        };
        var growth = Portrait.GrownTo((long)double.Lerp(from, Math.Max(from, to), through), leavesAlone);
        var plant = start with
        {
            Stage = stage,
            BiologicalAgeSeconds = growth.Age,
            HeightSeconds = growth.HeightSeconds,
            NodeSeconds = growth.NodeSeconds,
            State = start.State with
            {
                Development = start.State.Development with { Cycle = cycle, RebloomOffsetSeconds = offset },
                Pruning = start.State.Pruning with { SpentFlowers = PlantState.Round(spent) },
                Dormancy = state == GrownState.Asleep && Rest is not null ? new PlantDormancy(DormancyReason.Winter, start.AsOf) : null,
            },
        };
        var looks = Portrait.Draw(plant, isDaylight: true, autumn: 0);
        var dna = Portrait.ReadDna(plant, looks, autumn: 0);
        return state == GrownState.Flowers
            ? (looks, dna)
            : (looks with { Plant = looks.Plant with { FlowerColour = null, PetalForm = null } },
                state == GrownState.Pods ? dna with { Genes = ShownGenes.WithPodsOnly(dna.Genes) } : dna.WithoutFlowers());

        long Halfway(LifeStage part) => (Plan.EndOf(part - 1) + Plan.EndOf(part)) / 2;
    }

    private bool Cycles => Plan.LeavesBetween is not null;

    /// <summary>What can be seen of the plant (SPEC §6).</summary>
    /// <param name="plant">A checkpoint, or the plant as projected to this moment.</param>
    /// <param name="now">The moment. Day and night change with the steps, as they do for growth.</param>
    /// <param name="environment">The world, already set up for the plant's place.</param>
    public PlantLooks Look(PlantCheckpoint plant, DateTimeOffset now, IEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(plant);
        ArgumentNullException.ThrowIfNull(environment);
        var conditions = environment.Sample(StepGrid.AtOrBefore(now));
        return Portrait.Draw(plant, conditions.IsDaylight, new ColdAhead(this, environment).AutumnOf(plant), IsFullMoon(conditions));
    }

    /// <summary>The genes of the plant that show and how far it has grown (contract/plant-language.md).</summary>
    /// <param name="plant">A checkpoint, or the plant as projected to this moment.</param>
    /// <param name="looks">What <see cref="Look"/> says of it at the same moment.</param>
    /// <param name="environment">The world, already set up for the plant's place.</param>
    public PlantDna ReadDna(PlantCheckpoint plant, PlantLooks looks, IEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(plant);
        ArgumentNullException.ThrowIfNull(looks);
        ArgumentNullException.ThrowIfNull(environment);
        return Portrait.ReadDna(plant, looks, new ColdAhead(this, environment).AutumnOf(plant));
    }

    /// <summary>
    /// What a visitor may see of the plant: by their own time of day, and without what its owner hasn't seen yet (ADR 0047, 1A and Y8). What is held
    /// back is taken from the plant before it is drawn, so that nothing can tell of it.
    /// </summary>
    /// <param name="plant">The plant as projected to this moment.</param>
    /// <param name="now">The moment.</param>
    /// <param name="environment">The world, already set up for the plant's place.</param>
    /// <param name="isDaylight">Whether it is day for the visitor.</param>
    /// <param name="heldBack">What the owner hasn't seen.</param>
    public (PlantLooks Looks, PlantDna Dna) ShowVisitor(PlantCheckpoint plant, DateTimeOffset now, IEnvironment environment, bool isDaylight, HeldBack heldBack)
    {
        ArgumentNullException.ThrowIfNull(plant);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(heldBack);

        var shown = plant with
        {
            HasSport = plant.HasSport && !heldBack.Branch,
            State = plant.State with { DiscoveredTraits = [.. plant.State.DiscoveredTraits.Except(heldBack.Traits)] },
        };
        var autumn = new ColdAhead(this, environment).AutumnOf(plant);
        var looks = Portrait.Draw(shown, isDaylight, autumn, IsFullMoon(environment.Sample(StepGrid.AtOrBefore(now))));
        var dna = Portrait.ReadDna(shown, looks, autumn);
        if (!heldBack.Flowers)
        {
            return (looks, dna);
        }

        // Every head is still a bud, and nothing tells what will come out of it.
        looks = looks with
        {
            Flowers = looks.Flowers with { Opened = 0, Spent = 0, Pods = 0 },
            Plant = WithoutFlowers(looks.Plant),
            Branch = looks.Branch is { Part: { } part } branch ? branch with { Part = WithoutFlowers(part) } : looks.Branch,
        };
        return (looks, looks.Flowers.Buds > 0 ? dna.WithBudsOnly() : dna.WithoutFlowers());

        static PartLooks WithoutFlowers(PartLooks part) =>
            part with { FlowerColour = null, PetalForm = null, Iridescence = null, MoonBloom = null, Mimicry = null, Scent = null };
    }

    /// <summary>
    /// What the seed of such a plant says about itself before it is planted (SPEC §6.5). It tells of the kind, not of how
    /// this plant will differ from it (ADR 0025, I4).
    /// </summary>
    /// <param name="environment">The world it would live in.</param>
    public SeedPacket DescribeSeed(IEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        return _typical().DescribeItself(environment, _spread);
    }

    private SeedPacket DescribeItself(IEnvironment environment, double spread)
    {
        // Start is healthy, with no branch and nothing discovered, which is all the packet may show.
        var inBloom = Start() with { Stage = LifeStage.Flowering, BiologicalAgeSeconds = Portrait.FullBloom };
        var looks = Portrait.Draw(inBloom, isDaylight: true, autumn: 0);

        var growthSteps = Enumerable.Range(0, 24).Count(hour => environment.Sample(_plantedAt.AddHours(hour)).GrowthPermitted);
        var lifeDays = (double)Plan.EndOf(LifeStage.Senescent) / (GrowthSecondsPerStep * growthSteps);
        return new SeedPacket(
            looks, Math.Round(lifeDays, 1), HeightRange.Of(Phenotype.GetValue("HGT"), (decimal)spread), GrowsOnAfterFlowering: looks.HeightCm < Math.Round(FullHeightCm, 1));
    }

    /// <summary>Whether the moon is near enough to full for flowers that wait for it.</summary>
    internal bool IsFullMoon(EnvironmentSnapshot conditions) => Math.Abs(conditions.MoonPhase - 0.5) <= Rules.Traits.FullMoon.PhaseWindow;

    /// <summary>The share of its own full height, leaves and flowers that a plant with this life average grows to.</summary>
    internal double SizeShareOf(double average)
    {
        var quality = Math.Clamp((average - Rules.Quality.AverageLow) / (Rules.Quality.AverageHigh - Rules.Quality.AverageLow), 0, 1);
        return Rules.Quality.ShareLow + ((1 - Rules.Quality.ShareLow) * quality);
    }

    private PlantWalk Walk(
        PlantCheckpoint from, DateTimeOffset to, IReadOnlyList<CareEvent> care, IEnvironment environment, bool stopAtEvent, Action<PlantWalk>? afterStep = null)
    {
        ArgumentNullException.ThrowIfNull(care);
        ArgumentNullException.ThrowIfNull(environment);

        var walk = StartWalk(from, care);
        var next = 0;
        while (walk.IsAlive && walk.AsOf < to && !(stopAtEvent && walk.FirstExpectedEvent is not null))
        {
            var end = walk.AsOf + StepGrid.Step;
            var first = next;
            while (next < care.Count && care[next].OccurredAt < end)
            {
                next++;
            }

            walk.Step(environment.Sample(walk.AsOf), care.Skip(first).Take(next - first));
            afterStep?.Invoke(walk);
        }

        return walk;
    }

    private PlantWalk StartWalk(PlantCheckpoint from, IReadOnlyList<CareEvent> care)
    {
        RequireOnGrid(from.AsOf, nameof(from));

        if (from.State.Development.LifeRulesVersion != _lifeRulesVersion)
        {
            throw new ArgumentException($"The plant lives by rules version {from.State.Development.LifeRulesVersion}, not {_lifeRulesVersion}.", nameof(from));
        }

        if (from.AsOf < _plantedAt)
        {
            throw new ArgumentException("The checkpoint is from before the plant's life started.", nameof(from));
        }

        CheckCare(care, from.AsOf);
        return new PlantWalk(this, from, stepsLived: (from.AsOf - _plantedAt).Ticks / StepGrid.Step.Ticks);
    }

    // An event before the checkpoint would be silently lost, so it stops the catch-up (ADR 0017, Decision 7).
    private void CheckCare(IReadOnlyList<CareEvent> care, DateTimeOffset asOf)
    {
        var earliest = asOf == _plantedAt ? DateTimeOffset.MinValue : asOf;
        foreach (var item in care)
        {
            EnvironmentPort.RequireUtc(item.OccurredAt);
            if (item.OccurredAt < earliest)
            {
                throw new ArgumentException($"Care at {item.OccurredAt:O} is out of order or before the checkpoint.", nameof(care));
            }

            earliest = item.OccurredAt;
        }
    }

    private static void RequireOnGrid(DateTimeOffset worldTime, string parameter)
    {
        if (!StepGrid.IsOnGrid(worldTime))
        {
            throw new ArgumentException($"{worldTime:O} is not on a step boundary.", parameter);
        }
    }
}
