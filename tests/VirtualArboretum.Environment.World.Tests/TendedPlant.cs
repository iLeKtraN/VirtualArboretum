using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Rules;
using VirtualArboretum.Plant.Core.State;

namespace VirtualArboretum.Environment.World.Tests;

/// <summary>One plant, looked at once a day, without the small differences between plants, so that days can be named.</summary>
internal sealed class TendedPlant(IEnvironment environment, PlantStart start = PlantStart.Seed, string founder = "shrub-01")
{
    private static readonly DateTimeOffset April = new(2027, 4, 15, 9, 0, 0, TimeSpan.Zero);
    private static readonly CoreRules Rules = ReviewedFiles.ReadRules(4) with { Individuality = new IndividualityRules(Spread: 0) };

    private readonly PlantLife _life = new(ReviewedFiles.Founder(founder), randomSeed: 0, April, Rules, Rules, compressionFactor: 9, start);
    private readonly List<CareEvent> _care = [];

    public PlantCheckpoint Now { get => field ?? _life.Start(); private set; }

    public List<PlantEvent> Events { get; } = [];

    public double Days => (Now.AsOf - April).TotalDays;

    public double Waterings => _care.Count(item => item.Action == CareAction.Water);

    public double Feedings => _care.Count(item => item.Action == CareAction.Feed);

    public TendedPlant LookAfter(int days, double waterBelow = 0.42) => Live(days, plant => plant.State.Dormancy is not null ? [] :
    [
        .. plant.State.Needs.Hydration < waterBelow ? [CareAction.Water] : Array.Empty<CareAction>(),
        .. plant.State.Needs.Nutrients < 0.25 ? [CareAction.Feed] : Array.Empty<CareAction>(),
    ]);

    public TendedPlant LeaveAlone(int days) => Live(days, _ => []);

    public TendedPlant Care(params CareAction[] actions) => Live(1, _ => actions);

    public PlantLooks Look() => _life.Look(Now, Now.AsOf, environment);

    public PlantReplay Replay() => _life.Replay(Now.AsOf, _care, environment);

    public PlantCheckpoint InOneGo(DateTimeOffset to, IEnvironment world) =>
        _life.Advance(_life.Start(), to, [.. _care.Where(item => item.OccurredAt < to)], world).Checkpoint;

    public List<double> DaysOf(string kind, string detail = "") =>
        [.. Events.Where(item => item.Kind == kind && (item.Detail ?? "").Contains(detail)).Select(item => (item.OccurredAt - April).TotalDays)];

    private TendedPlant Live(int days, Func<PlantCheckpoint, CareAction[]> choose)
    {
        for (var day = 0; day < days && Now.IsAlive; day++)
        {
            List<CareEvent> given = [.. choose(Now).Select(action => new CareEvent(Now.AsOf.AddMinutes(5), action))];
            _care.AddRange(given);
            var advance = _life.Advance(Now, Now.AsOf.AddDays(1), given, environment);
            Now = advance.Checkpoint;
            Events.AddRange(advance.Events);
        }

        return this;
    }
}
