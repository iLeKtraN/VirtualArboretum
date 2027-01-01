using VirtualArboretum.Environment.Fixed;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Rules;
using VirtualArboretum.Plant.Core.State;
using VirtualArboretum.Plant.Core.Tests.Genetics;

namespace VirtualArboretum.Plant.Core.Tests.Life;

/// <summary>One plant in the fixed environment, cared for by a rule that sees the plant every hour.</summary>
internal sealed class TestLife
{
    private readonly PlantLife _life;
    private readonly IEnvironment _environment;

    public TestLife(Genome? genome = null, CoreRules? rules = null, FixedEnvironmentSettings? settings = null, int plantedHour = 9, long seed = 0,
        IEnvironment? environment = null)
    {
        PlantedAt = new DateTimeOffset(2027, 3, 14, plantedHour, 0, 0, TimeSpan.Zero);
        _life = new PlantLife(genome ?? TestGenetics.Founder, seed, PlantedAt, rules ?? Rules, rules ?? Rules, compressionFactor: 9);
        _environment = environment ?? new FixedEnvironment(settings);
        Now = _life.Start();
    }

    public static string RulesJson { get; } = ReadRules(4);

    /// <summary>The rules as they are, with every plant a little different.</summary>
    public static CoreRules RealRules { get; } = CoreRules.Parse(RulesJson);

    /// <summary>The same without those differences (ADR 0025), so that a test can name exact days and heights.</summary>
    public static CoreRules Rules { get; } = RealRules with { Individuality = new IndividualityRules(Spread: 0) };

    public DateTimeOffset PlantedAt { get; }

    public PlantCheckpoint Now { get; private set; }

    public List<PlantEvent> Events { get; } = [];

    public List<CareEvent> Care { get; } = [];

    public List<SportBranch> Sports { get; } = [];

    /// <summary>The sport this seed brings, whether or not the plant lives to grow it. Seed 0 brings none.</summary>
    public Sport? ComingSport => _life.Sport;

    public double WorstStress { get; private set; }

    /// <summary>The exact mean that <c>condition.average</c> keeps rounded.</summary>
    public double ExactAverage { get; private set; }

    public double HeightShare => Now.SizeShare!.Value * (1 - Now.State.Condition.SizeLoss);

    /// <summary>Lives an hour at a time until the day given, or death.</summary>
    public TestLife Live(double days, Func<int, PlantCheckpoint, IEnumerable<CareAction>>? care = null)
    {
        for (var hour = Hours(Now.AsOf - PlantedAt); Now.IsAlive && hour < days * 24; hour++)
        {
            List<CareEvent> given = [.. (care?.Invoke(hour, Now) ?? []).Select(action => new CareEvent(Now.AsOf.AddMinutes(23), action))];
            Care.AddRange(given);

            var advance = _life.Advance(Now, Now.AsOf + StepGrid.Step, given, _environment);
            Now = advance.Checkpoint;
            Events.AddRange(advance.Events);
            Sports.AddRange(advance.NewSport is { } sport ? [sport] : Array.Empty<SportBranch>());
            WorstStress = Math.Max(WorstStress, Now.State.Condition.Stress);
            ExactAverage += (1 - Now.State.Condition.Stress - ExactAverage) / (hour + 1);
        }

        return this;
    }

    /// <summary>The same life in one catch-up, from the care recorded so far.</summary>
    public PlantAdvance InOneGo(DateTimeOffset to) => _life.Advance(_life.Start(), to, Care, _environment);

    public PlantAdvance Advance(PlantCheckpoint from, DateTimeOffset to, params CareEvent[] care) => _life.Advance(from, to, care, _environment);

    public PredictedEvent? Predict(PlantCheckpoint from, params CareEvent[] care) => _life.PredictNext(from, care, _environment);

    public PlantCheckpoint Project(double minutes, params CareEvent[] care) => _life.Project(Now, Now.AsOf.AddMinutes(minutes), care, _environment);

    public NeedForecast PredictNeeds(params CareEvent[] care) => _life.PredictNeeds(Now, care, _environment);

    public PlantDna ReadDna() => _life.ReadDna(Now, Look(), _environment);

    public (PlantLooks Looks, PlantDna Dna) ShowVisitor(bool isDaylight, DateTimeOffset? seenAt, DateTimeOffset? seenInDarkAt) =>
        _life.ShowVisitor(Now, Now.AsOf, _environment, isDaylight, HeldBack.Find(Now, Events, seenAt, seenInDarkAt));

    public PlantLooks Look() => _life.Look(Now, Now.AsOf, _environment);

    public PlantReplay Replay(DateTimeOffset to, params CareEvent[] care) => _life.Replay(to, care, _environment);

    public PlantLooks LookByDay(PlantCheckpoint plant) => _life.Look(plant, new DateTimeOffset(PlantedAt.UtcDateTime.Date.AddHours(12), TimeSpan.Zero), _environment);

    public SeedPacket DescribeSeed() => _life.DescribeSeed(_environment);

    public bool IsFirstTouch(params CareEvent[] care) => _life.IsFirstTouch(Now, care, Now.AsOf.AddMinutes(30), _environment);

    /// <summary>Puts the plant in some other state.</summary>
    public TestLife With(Func<PlantState, PlantState> change)
    {
        Now = Now with { State = change(Now.State) };
        return this;
    }

    /// <summary>The text of one version of the rules file.</summary>
    public static string ReadRules(int version) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", $"core-rules.v{version:0000}.json"));

    /// <summary>Real days from planting to the first event of this kind.</summary>
    public double DayOf(string kind, string? detailPart = null) =>
        (Events.First(e => e.Kind == kind && (detailPart is null || e.Detail!.Contains(detailPart))).OccurredAt - PlantedAt).TotalDays;

    public bool Had(string kind) => Events.Any(e => e.Kind == kind);

    /// <summary>Water and feed on fixed days, and optionally deadhead when there is something to cut.</summary>
    public static Func<int, PlantCheckpoint, IEnumerable<CareAction>> Every(double waterDays, double feedDays = 0, double deadheadDays = 0) => (hour, plant) =>
    [
        .. Due(hour, waterDays) ? [CareAction.Water] : Array.Empty<CareAction>(),
        .. Due(hour, feedDays) ? [CareAction.Feed] : Array.Empty<CareAction>(),
        .. Due(hour, deadheadDays) && plant.State.Pruning.SpentFlowers >= 0.05 ? [CareAction.PruneSpentFlowers] : Array.Empty<CareAction>(),
    ];

    /// <summary>Good care, as often as it is needed.</summary>
    public static IEnumerable<CareAction> WhenNeeded(int hour, PlantCheckpoint plant) =>
    [
        .. plant.State.Needs.Hydration < 0.5 ? [CareAction.Water] : Array.Empty<CareAction>(),
        .. plant.State.Needs.Nutrients < 0.3 ? [CareAction.Feed] : Array.Empty<CareAction>(),
    ];

    public static int Hours(TimeSpan time) => (int)(time / StepGrid.Step);

    /// <summary>The first seed that gives this plant a sport of the kind wanted.</summary>
    public static long SeedWithSport(Genome genome, Func<Sport, bool> wanted)
    {
        var options = new SportOptions(genome);
        var plan = new LifePlan(Phenotype.Express(genome), LifePattern.Of(Rules, Phenotype.Express(genome)), Individuality.None);
        for (var seed = 0L; ; seed++)
        {
            if (options.Draw(seed, plan, Rules.Sports) is { } sport && wanted(sport))
            {
                return seed;
            }
        }
    }

    private static bool Due(int hour, double days) => days > 0 && hour > 0 && hour % (int)(days * 24) == 0;
}
