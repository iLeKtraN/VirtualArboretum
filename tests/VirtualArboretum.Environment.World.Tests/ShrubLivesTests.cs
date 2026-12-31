using System.Diagnostics;
using VirtualArboretum.Environment.Fixed;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Rules;
using VirtualArboretum.Plant.Core.State;

namespace VirtualArboretum.Environment.World.Tests;

/// <summary>Lives of the first shrub (ADR 0037; phase 3, F31 to F33 and C9), in the greenhouse, outdoors and in weather made for a test.</summary>
public class ShrubLivesTests
{
    private static readonly DateTimeOffset April = new(2027, 4, 15, 9, 0, 0, TimeSpan.Zero);
    private static readonly CoreRules RealRules = ReviewedFiles.ReadRules(4);

    // Without the small differences between plants, so that days can be named.
    private static readonly CoreRules Rules = RealRules with { Individuality = new IndividualityRules(Spread: 0) };

    [Fact]
    public void InTheGreenhouseItFlowersEveryTwoMonthsForFourYears()
    {
        var shrub = new Shrub(new FixedEnvironment()).LookAfter(365 * 5);

        var flowerings = shrub.DaysOf("stage_changed", "\"to\":\"flowering\"");
        Assert.InRange(flowerings[0], 74, 76);
        Assert.Equal(22, flowerings.Count); // its gene CYC
        Assert.All(flowerings.Zip(flowerings.Skip(1)), pair => Assert.InRange(pair.Second - pair.First, 58, 60));
        Assert.InRange(shrub.DaysOf("stage_changed", "\"to\":\"seeding\"")[0] - flowerings[0], 21, 23);

        Assert.Equal((LifeStage.Senescent, false), (shrub.Now.Stage, shrub.Now.IsAlive));
        Assert.InRange(shrub.Days / 365.25, 3.9, 4.1);
        Assert.Contains("old_age", shrub.Events[^1].Detail);
        Assert.Empty(shrub.DaysOf("dormant"));

        // Water every 6 days and food every 3 weeks, for one that never goes short.
        Assert.InRange(shrub.Days / shrub.Waterings, 5.5, 6.5);
        Assert.InRange(shrub.Days / shrub.Feedings, 19, 24);
    }

    [Fact]
    public void LeftAloneWhileAwakeItLastsTwoWeeks()
    {
        var shrub = new Shrub(new FixedEnvironment()).LookAfter(40).Care(CareAction.Water, CareAction.Feed);
        var left = shrub.Days;

        shrub.LeaveAlone(60);

        Assert.False(shrub.Now.IsAlive);
        Assert.InRange(shrub.Days - left, 13, 17);
        Assert.Contains("neglect", shrub.Events[^1].Detail);
    }

    [Fact]
    public void AWinterCostsItNothingButItsFlowers()
    {
        // In flower when the cold comes, with half a year of nobody there and frost every night.
        var shrub = new Shrub(new Weather(day => day is < 80 or >= 260 ? 15 : day is < 85 or > 230 ? 8 : 2, day => day is > 90 and < 200)).LookAfter(80);
        var before = shrub.Now;
        Assert.Equal(LifeStage.Flowering, before.Stage);

        shrub.LookAfter(5);
        Assert.Null(shrub.Now.State.Dormancy); // 8 degrees isn't cold enough to fall asleep
        before = shrub.Now;

        shrub.LeaveAlone(150);
        var asleep = shrub.Now;
        Assert.Equal(DormancyReason.Winter, asleep.State.Dormancy!.Reason); // nor warm enough to wake
        Assert.Equal((LifeStage.Vegetative, 2), (asleep.Stage, asleep.State.Development.Cycle));
        Assert.Equal(before.BiologicalAgeSeconds, asleep.BiologicalAgeSeconds);
        Assert.Equal(before.State.Condition.Average, asleep.State.Condition.Average, 2);
        Assert.Equal((0, 0, ConditionBand.Healthy), (asleep.State.Condition.Stress, asleep.State.Condition.SizeLoss, asleep.State.Condition.Band));
        Assert.True(before.State.Needs.Nutrients - asleep.State.Needs.Nutrients < 0.05);
        Assert.InRange(asleep.RestedSteps, 149 * 24, 150 * 24);

        var bare = shrub.Look();
        Assert.Equal((true, 0), (bare.Bush!.IsAsleep, bare.Bush.LeafSize));
        Assert.Equal((bare.LeafPairs, 0, 0, 0.0, 0.0), (bare.FallenLeafPairs, bare.Flowers.Opened, bare.Flowers.Buds, bare.Droop, bare.Browning));

        shrub.LookAfter(90);
        var woke = Assert.Single(shrub.DaysOf("revived"));
        Assert.Equal(260, woke, 0.1);
        Assert.InRange(shrub.DaysOf("stage_changed", "\"to\":\"flowering\"")[1] - woke, 27, 29);
        Assert.Contains(woke, shrub.DaysOf("needs_water")); // its soil had dried out, which it says once it is awake
    }

    [Fact]
    public void ItsLeavesTurnBeforeItsRestAndComeOutAfterIt()
    {
        var shrub = new Shrub(new Weather(day => day is < 80 or >= 200 ? 15 : 2, _ => false)).LookAfter(65);
        Assert.Equal((0, 1, 0), (shrub.Look().Bush!.Autumn, shrub.Look().Bush!.LeafSize, shrub.Look().FallenLeafPairs));

        var turning = new List<PlantLooks>();
        for (var day = 66; day < 80; day++)
        {
            turning.Add(shrub.LookAfter(1).Look());
        }

        Assert.All(turning.Zip(turning.Skip(1)), pair => Assert.InRange(pair.Second.Bush!.Autumn - pair.First.Bush!.Autumn, 0.05, 0.1));
        Assert.InRange(turning[^1].Bush!.Autumn, 0.9, 1);
        Assert.InRange(turning[^1].FallenLeafPairs / turning[^1].LeafPairs, 0.6, 0.8);

        shrub.LookAfter(127);
        Assert.InRange(shrub.Look().Bush!.LeafSize, 0.4, 0.6);
        Assert.Equal((0, 0), (shrub.Look().Bush!.Autumn, shrub.Look().FallenLeafPairs));
        Assert.Equal(1, shrub.LookAfter(10).Look().Bush!.LeafSize);

        // A replay shows the same.
        var replayed = shrub.Replay().Moments;
        Assert.Equal(turning[5], replayed.Single(moment => moment.At == April.AddDays(71)).Looks with { IsDaylight = turning[5].IsDaylight });
    }

    [Fact]
    public void ItGetsFullerEachYear()
    {
        var shrub = new Shrub(new FixedEnvironment()).LookAfter(12);
        Assert.Equal(1, shrub.Look().Bush!.Stems);
        Assert.InRange(shrub.LookAfter(64).Look().Bush!.Stems, 5, 5.1);
        Assert.InRange(shrub.LookAfter(365).Look().Bush!.Stems, 7, 8.5);
        Assert.Equal(9, shrub.LookAfter(365).Look().Bush!.Stems);
    }

    [Fact]
    public void WaterDoesNotWakeItButIndoorsDoes()
    {
        var cold = new Weather(_ => 0, _ => true);
        var shrub = new Shrub(new MovingEnvironment([(April, new FixedEnvironment()), (April.AddDays(30), cold), (April.AddDays(60), new FixedEnvironment())]));
        shrub.LookAfter(50).Care(CareAction.Water);
        Assert.Equal(DormancyReason.Winter, shrub.Now.State.Dormancy?.Reason);

        shrub.LookAfter(20);
        Assert.Equal(30, Assert.Single(shrub.DaysOf("dormant")), 0.1);
        Assert.Equal(60, Assert.Single(shrub.DaysOf("revived")), 0.1);
        Assert.True(shrub.Now.IsAlive);
    }

    [Fact]
    public void FrostHurtsItButNeverKillsIt()
    {
        var shrub = new Shrub(new Weather(_ => 12, day => day >= 40)).LookAfter(41);
        Assert.InRange(shrub.Now.State.Condition.Stress, 0.3, 0.75);

        shrub.LookAfter(60, waterBelow: 0.6); // never thirsty, so that this is the frost's doing
        Assert.True(shrub.Now.IsAlive);
        Assert.InRange(shrub.Now.State.Condition.Stress, 0.75, 0.8);

        // Going without water as well still does.
        shrub.LeaveAlone(30);
        Assert.False(shrub.Now.IsAlive);
        Assert.Contains("neglect", shrub.Events[^1].Detail);
    }

    [Fact]
    public void CuttingSpentFlowersLengthensOnlyThatFlowering()
    {
        var plain = new Shrub(new FixedEnvironment()).LookAfter(400);
        var cut = new Shrub(new FixedEnvironment()).LookAfter(85).Care(CareAction.PruneSpentFlowers);
        Assert.True(cut.Now.State.Development.DeadheadOffsetSeconds > 0);
        cut.LookAfter(315);

        var (first, second) = (Lengths(plain), Lengths(cut));
        Assert.InRange(second[0] - first[0], 2, 7);
        Assert.Equal(first[1], second[1], 0.6); // it doesn't grow at night, so the hour it starts at counts
        Assert.Equal(0, cut.Now.State.Development.DeadheadOffsetSeconds);

        static List<double> Lengths(Shrub shrub) =>
            [.. shrub.DaysOf("stage_changed", "\"to\":\"flowering\"").Zip(shrub.DaysOf("stage_changed", "\"to\":\"seeding\""), (from, to) => to - from)];
    }

    // The figures of the climates are rough ones, and so are these ranges.
    [Theory]
    [InlineData("Seattle", 55, 70, 5, 7, true)]
    [InlineData("Oslo", 65, 80, 6, 8, true)]
    [InlineData("Phoenix", 55, 70, 3.7, 4.5, false)]
    [InlineData("Singapore", 65, 80, 3.7, 4.3, false)]
    public void ItLivesForYearsInEveryClimate(string name, double earliest, double latest, double fewest, double most, bool rests)
    {
        var place = name switch { "Seattle" => Places.Seattle, "Oslo" => Places.Oslo, "Phoenix" => Places.Phoenix, _ => Places.Singapore };
        var shrub = new Shrub(place.Outdoors()).LookAfter(365 * 10);

        Assert.InRange(shrub.DaysOf("stage_changed", "\"to\":\"flowering\"")[0], earliest, latest);
        Assert.InRange(shrub.Days / 365.25, fewest, most);
        Assert.Contains("old_age", shrub.Events[^1].Detail);
        Assert.Equal(rests, shrub.Now.RestedSteps > 0);
        Assert.True(shrub.Now.State.Condition.Average > 0.95);

        // The same life in one go, which also has to be quick (C9).
        var clock = Stopwatch.StartNew();
        var again = shrub.InOneGo(April.AddYears(2), place.Outdoors());
        Assert.InRange(clock.ElapsedMilliseconds, 0, 1000);
        Assert.True(again.IsAlive);
        Assert.Equal(shrub.Now.State.Write(), shrub.InOneGo(shrub.Now.AsOf, place.Outdoors()).State.Write());
    }

    [Fact]
    public void ItIsLeftAloneForAWinterOutdoorsInOslo()
    {
        var shrub = new Shrub(Places.Oslo.Outdoors()).LookAfter(200);
        Assert.NotNull(shrub.Now.State.Dormancy);

        shrub.LeaveAlone(165);
        Assert.True(shrub.Now.IsAlive);
        Assert.Equal(ConditionBand.Healthy, shrub.Now.State.Condition.Band);
    }

    [Fact]
    public void ItsPacketTellsOfYears()
    {
        var genome = ReviewedFiles.Founder("shrub-01");
        var packet = new PlantLife(genome, 0, April, RealRules, RealRules, 9).DescribeSeed(new FixedEnvironment());

        Assert.InRange(packet.LifeDays / 365.25, 3.9, 4.1);
        Assert.InRange(packet.Looks.HeightCm, 128, 132);
        Assert.Equal(FlowerColour.White, packet.Looks.Plant.FlowerColour);
        Assert.True(packet.Looks.Flowers.Opened > 10);
    }

    // F30: planted beside a seed, it is the same plant some days ahead.
    [Fact]
    public void ASaplingHasItsFirstWeeksBehindIt()
    {
        var (seed, sapling) = (new Shrub(new FixedEnvironment()).LookAfter(100), new Shrub(new FixedEnvironment(), PlantStart.Sapling));
        Assert.Equal((LifeStage.Vegetative, true), (sapling.Now.Stage, sapling.Look().HeightCm > 0));
        sapling.LookAfter(100);

        var ahead = seed.DaysOf("stage_changed", "\"to\":\"flowering\"")[0] - sapling.DaysOf("stage_changed", "\"to\":\"flowering\"")[0];
        Assert.InRange(ahead, 11, 13);
        Assert.All(sapling.DaysOf("stage_changed", "\"to\":\"vegetative\""), day => Assert.True(day > 60)); // only after its flowers
        Assert.Contains(sapling.Events, item => item.Detail?.Contains("second_leaf_pair") == true);
        Assert.Equal(sapling.Now.State.Write(), sapling.Replay().End.State.Write());
    }

    /// <summary>A greenhouse with a temperature of its own for each day since planting.</summary>
    private sealed class Weather(Func<int, double> tenDays, Func<int, bool> freezes) : IEnvironment
    {
        private readonly FixedEnvironment _greenhouse = new();

        public EnvironmentSnapshot Sample(DateTimeOffset worldTime)
        {
            var day = (int)Math.Floor((worldTime - April).TotalDays);
            return _greenhouse.Sample(worldTime) with { TenDayTemperature = tenDays(day), IsFreezing = freezes(day) };
        }
    }

    /// <summary>One shrub, looked at once a day.</summary>
    private sealed class Shrub(IEnvironment environment, PlantStart start = PlantStart.Seed)
    {
        private readonly PlantLife _life = new(ReviewedFiles.Founder("shrub-01"), randomSeed: 0, April, Rules, Rules, compressionFactor: 9, start);
        private readonly List<CareEvent> _care = [];

        public PlantCheckpoint Now { get => field ?? _life.Start(); private set; }

        public List<PlantEvent> Events { get; } = [];

        public double Days => (Now.AsOf - April).TotalDays;

        public double Waterings => _care.Count(item => item.Action == CareAction.Water);

        public double Feedings => _care.Count(item => item.Action == CareAction.Feed);

        public Shrub LookAfter(int days, double waterBelow = 0.42) => Live(days, plant => plant.State.Dormancy is not null ? [] :
        [
            .. plant.State.Needs.Hydration < waterBelow ? [CareAction.Water] : Array.Empty<CareAction>(),
            .. plant.State.Needs.Nutrients < 0.25 ? [CareAction.Feed] : Array.Empty<CareAction>(),
        ]);

        public Shrub LeaveAlone(int days) => Live(days, _ => []);

        public Shrub Care(params CareAction[] actions) => Live(1, _ => actions);

        public PlantLooks Look() => _life.Look(Now, Now.AsOf, environment);

        public PlantReplay Replay() => _life.Replay(Now.AsOf, _care, environment);

        public PlantCheckpoint InOneGo(DateTimeOffset to, IEnvironment world) =>
            _life.Advance(_life.Start(), to, [.. _care.Where(item => item.OccurredAt < to)], world).Checkpoint;

        public List<double> DaysOf(string kind, string detail = "") =>
            [.. Events.Where(item => item.Kind == kind && (item.Detail ?? "").Contains(detail)).Select(item => (item.OccurredAt - April).TotalDays)];

        private Shrub Live(int days, Func<PlantCheckpoint, CareAction[]> choose)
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
}
