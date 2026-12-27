using VirtualArboretum.Environment.Fixed;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Rules;
using VirtualArboretum.Plant.Core.State;
using VirtualArboretum.Plant.Core.Tests.Genetics;
using static VirtualArboretum.Plant.Core.Tests.Life.TestLife;

namespace VirtualArboretum.Plant.Core.Tests.Life;

public class PlantLifeTests
{
    [Fact]
    public void StagesAndMilestonesComeInOrder()
    {
        var life = new TestLife().Live(60, Every(2.5, 7));

        string[] expected =
        [
            """{"from":"seed","to":"seedling","germinated":true}""", """{"code":"true_leaves"}""",
            """{"from":"seedling","to":"vegetative"}""", """{"code":"second_leaf_pair"}""", """{"code":"side_shoots"}""",
            """{"code":"half_height"}""", """{"code":"full_leaf"}""", """{"code":"buds_forming"}""",
            """{"from":"vegetative","to":"flowering"}""", """{"code":"full_bloom"}""",
            """{"from":"flowering","to":"seeding"}""", """{"from":"seeding","to":"senescent"}""", """{"cause":"old_age"}""",
        ];
        Assert.Equal(expected, life.Events.Where(e => e.Kind is "stage_changed" or "milestone" or "died").Select(e => e.Detail));
        Assert.Equal(LifeStage.Senescent, life.Now.Stage);
        Assert.All(life.Events, e => Assert.True(StepGrid.IsOnGrid(e.OccurredAt)));
    }

    [Theory]
    [InlineData(2.5, 7, 2)]
    [InlineData(4, 7, 2)]
    [InlineData(5, 7, 0)]
    [InlineData(0, 0, 0)]
    public void OneCatchUpEqualsHourlyVisits(double water, double feed, double deadhead)
    {
        var hourly = new TestLife().Live(40, Every(water, feed, deadhead));
        var once = hourly.InOneGo(hourly.PlantedAt.AddDays(40));

        Assert.Equal(hourly.Now.State.Write(), once.Checkpoint.State.Write());
        Assert.Equal(hourly.Now with { State = once.Checkpoint.State }, once.Checkpoint);
        Assert.Equal(hourly.Events, once.Events);
    }

    // The average is stored rounded, so it could wander from the true mean over a long life.
    [Theory]
    [InlineData(2.5, 7)]
    [InlineData(3.5, 7)]
    [InlineData(4, 7)]
    public void RoundedAverageStaysTrue(double water, double feed)
    {
        var life = new TestLife().Live(60, Every(water, feed));
        Assert.Equal(life.ExactAverage, life.Now.State.Condition.Average, 0.0001);
    }

    [Fact]
    public void WiltingPlantDoesNotAge()
    {
        var life = new TestLife().Live(4.5);
        var age = life.Now.BiologicalAgeSeconds;

        Assert.Equal(ConditionBand.Wilting, life.Now.State.Condition.Band);
        Assert.Equal(age, life.Live(6).Now.BiologicalAgeSeconds);
    }

    [Fact]
    public void DeathIsFinalAndFreezesThePlant()
    {
        var life = new TestLife().Live(30);
        var later = life.Advance(life.Now, life.Now.AsOf.AddDays(300), new CareEvent(life.Now.AsOf.AddDays(1), CareAction.Water));

        Assert.False(life.Now.IsAlive);
        Assert.Equal(life.Now with { State = later.Checkpoint.State }, later.Checkpoint);
        Assert.Equal(life.Now.State.Write(), later.Checkpoint.State.Write());
        Assert.Empty(later.Events);
    }

    [Fact]
    public void WaterFillsAndOnlyOverflowsWhenMoist()
    {
        Assert.InRange(Watered(0.10), 0.98, 1);
        Assert.InRange(Watered(0.75), 0.98, 1);
        Assert.InRange(Watered(0.95), 1.18, 1.2);
        Assert.InRange(Watered(1.45), 1.48, 1.5);

        static double Watered(double hydration) =>
            AfterOneHour(state => state with { Needs = state.Needs with { Hydration = hydration } }, CareAction.Water).State.Needs.Hydration;
    }

    [Fact]
    public void HealthyCutHurtsButNeverKills()
    {
        var cut = AfterOneHour(state => state, CareAction.PruneDamage).State.Condition;
        Assert.InRange(cut.Stress, 0.03, 0.05);
        Assert.Equal(0.05, cut.SizeLoss);

        var many = AfterOneHour(state => state, [.. Enumerable.Repeat(CareAction.PruneDamage, 50)]);
        Assert.True(many.IsAlive);
        Assert.InRange(many.State.Condition.Stress, 0.7, 0.75);
        Assert.Equal(0.5, many.State.Condition.SizeLoss);
    }

    [Fact]
    public void DeadheadingDelaysSeedingUpToTheCap()
    {
        // 30% of the 60% share of a LONG of 42.5 days.
        const long Cap = 660_960;
        var life = new TestLife().Live(17.5, Every(2.5, 7));
        Assert.Equal(LifeStage.Flowering, life.Now.Stage);

        life.With(state => state with { Pruning = state.Pruning with { SpentFlowers = 0.5 } }).Live(17.5 + (1 / 24.0), Give(CareAction.PruneSpentFlowers));
        Assert.Equal(Cap / 2, life.Now.State.Development.DeadheadOffsetSeconds);

        life.With(state => state with { Pruning = state.Pruning with { SpentFlowers = 1 } }).Live(17.5 + (2 / 24.0), Give(CareAction.PruneSpentFlowers));
        Assert.Equal(Cap, life.Now.State.Development.DeadheadOffsetSeconds);
    }

    [Fact]
    public void DeadheadingAfterFloweringChangesNoStage()
    {
        var life = new TestLife().Live(24, Every(2.5, 7));
        Assert.Equal(LifeStage.Seeding, life.Now.Stage);
        Assert.True(life.Now.State.Pruning.SpentFlowers > 0.05);

        life.Live(24 + (1 / 24.0), Give(CareAction.PruneSpentFlowers));
        Assert.Equal(LifeStage.Seeding, life.Now.Stage);
        Assert.Equal(0, life.Now.State.Development.DeadheadOffsetSeconds);
        Assert.Equal(0, life.Now.State.Pruning.SpentFlowers);
    }

    [Fact]
    public void ResurrectionPlantSleepsThroughDroughtAndWakesWilting()
    {
        var life = new TestLife(TestGenetics.FounderWith("RES=R")).Live(100);
        Assert.True(life.Now.IsAlive);
        Assert.Equal(7, life.DayOf("dormant"), 0.1);
        Assert.Equal(new PlantDormancy(DormancyReason.Drought, life.Events[^1].OccurredAt), life.Now.State.Dormancy);
        var (age, sizeLoss) = (life.Now.BiologicalAgeSeconds, life.Now.State.Condition.SizeLoss);

        life.Live(100 + (1 / 24.0), Give(CareAction.Water));
        Assert.Equal("revived", life.Events[^1].Kind);
        Assert.Null(life.Now.State.Dormancy);
        Assert.Equal(ConditionBand.Wilting, life.Now.State.Condition.Band);
        Assert.InRange(life.Now.State.Condition.Stress, 0.73, 0.75);
        Assert.Equal((age, sizeLoss), (life.Now.BiologicalAgeSeconds, life.Now.State.Condition.SizeLoss));

        life.Live(150, Every(2, 7));
        Assert.Equal(1, life.Events.Count(e => e.Kind == "dormant"));
        Assert.Contains("old_age", life.Events[^1].Detail);
    }

    [Fact]
    public void ResurrectionPlantStillDiesOfHungerOrWaterlogging()
    {
        var genome = TestGenetics.FounderWith("RES=R");
        Assert.Contains("neglect", new TestLife(genome).Live(60, Every(2.5)).Events[^1].Detail);
        Assert.Contains("neglect", new TestLife(genome).Live(60, Every(0.5, 7)).Events[^1].Detail);
    }

    [Fact]
    public void WellKeptRebloomerFlowersOnceMoreForHalfAsLong()
    {
        var genome = TestGenetics.FounderWith("RBL1=b", "RBL2=b");
        var well = new TestLife(genome).Live(60, Every(2.5, 7));
        var badly = new TestLife(genome).Live(60, Every(4, 7));

        // Half of 60% of 42.5 biological days.
        Assert.Equal((2, 1_101_600L), (well.Now.State.Development.Flush, well.Now.State.Development.RebloomOffsetSeconds));
        Assert.Equal((1, 0L), (badly.Now.State.Development.Flush, badly.Now.State.Development.RebloomOffsetSeconds));
        Assert.Equal(1, well.Events.Count(e => e.Detail == """{"code":"full_bloom"}"""));
        Assert.Contains("old_age", well.Events[^1].Detail);
    }

    [Fact]
    public void GlowCostsSomeVigour()
    {
        var plain = new TestLife().Live(30).DayOf("died");
        var glowing = new TestLife(TestGenetics.FounderWith("LUM=L", "LUMI=1.00")).Live(30).DayOf("died");
        Assert.InRange(plain - glowing, 0.05, 0.5);
    }

    [Fact]
    public void StickyTrapsFeedThePlantOnlyInPoorSoil()
    {
        var genome = TestGenetics.FounderWith("GLD=g");
        var poor = new TestLife(genome).Live(60, Every(2.5));
        var rich = new TestLife(genome, settings: new FixedEnvironmentSettings { SoilNutrients = 0.8 }).Live(60, Every(2.5));

        Assert.Contains("old_age", poor.Events[^1].Detail);
        Assert.Contains("neglect", rich.Events[^1].Detail);
    }

    [Fact]
    public void FastPlantPassesThroughEveryStage()
    {
        var life = new TestLife(TestGenetics.FounderWith("PACE=32.00", "LONG=20")).Live(20, (_, plant) =>
            plant.State.Needs.Nutrients < 0.4 ? [CareAction.Feed] : plant.State.Needs.Hydration < 0.4 ? [CareAction.Water] : []);

        Assert.Equal(5, life.Events.Count(e => e.Kind == "stage_changed"));
        Assert.Equal(7, life.Events.Count(e => e.Kind == "milestone"));
        Assert.Contains("old_age", life.Events[^1].Detail);
    }

    [Fact]
    public void CareCountsFromTheStartOfItsStep()
    {
        var life = new TestLife().Live(2);
        var from = life.Now;
        var to = from.AsOf.AddHours(1);

        var early = life.Advance(from, to, new CareEvent(from.AsOf, CareAction.Water));
        var late = life.Advance(from, to, new CareEvent(to.AddMilliseconds(-1), CareAction.Water));
        var next = life.Advance(from, to, new CareEvent(to, CareAction.Water));

        Assert.Equal(early.Checkpoint.State.Write(), late.Checkpoint.State.Write());
        Assert.True(early.Checkpoint.State.Needs.Hydration > 0.9);
        Assert.True(next.Checkpoint.State.Needs.Hydration < 0.9);
    }

    [Fact]
    public void CareBeforeANewPlantsFirstStepIsNotLost()
    {
        var life = new TestLife();
        var advance = life.Advance(life.Now, life.PlantedAt.AddHours(1), new CareEvent(life.PlantedAt.AddMinutes(-20), CareAction.Feed));
        Assert.True(advance.Checkpoint.State.Needs.Nutrients > 1);
    }

    [Fact]
    public void MistakesInTheHostAreRefused()
    {
        var life = new TestLife().Live(1);
        var now = life.Now;

        Assert.Throws<ArgumentException>(() => life.Advance(now, now.AsOf.AddMinutes(30)));
        Assert.Throws<ArgumentException>(() => life.Advance(now, now.AsOf.AddHours(-1)));
        Assert.Throws<ArgumentException>(() => life.Advance(now, now.AsOf.AddHours(1), new CareEvent(now.AsOf.AddMinutes(-1), CareAction.Water)));
        Assert.Throws<ArgumentException>(() => life.Advance(
            now, now.AsOf.AddHours(5), new CareEvent(now.AsOf.AddHours(2), CareAction.Water), new CareEvent(now.AsOf.AddHours(1), CareAction.Feed)));

        life.With(state => state with { Development = state.Development with { LifeRulesVersion = 99 } });
        Assert.Throws<ArgumentException>(() => life.Advance(life.Now, now.AsOf.AddHours(1)));
        Assert.Throws<NotSupportedException>(() => new TestLife(TestGenetics.FounderWith("GF=t")));
    }

    // Stages come from the rules a plant was planted with; everything else from the rules in force (ADR 0017).
    [Fact]
    public void OnlyStagesAndMilestonesArePinnedForLife()
    {
        var slowSeeds = CoreRules.Parse(RulesJson
            .Replace("\"version\": 2,", "\"version\": 3,")
            .Replace("\"share\": 0.03", "\"share\": 0.12")
            .Replace("\"of\": \"MAT\", \"share\": 0.12 },\n        \"vegetative\"", "\"of\": \"MAT\", \"share\": 0.03 },\n        \"vegetative\"")
            .Replace("\"base\": 0.36", "\"base\": 0.72"));
        var plantedAt = new DateTimeOffset(2027, 3, 14, 9, 0, 0, TimeSpan.Zero);
        var environment = new FixedEnvironment();

        PlantAdvance Live(CoreRules now, CoreRules planted)
        {
            var life = new PlantLife(TestGenetics.Founder, 0, plantedAt, now, planted, 9);
            return life.Advance(life.Start(), plantedAt.AddDays(3), [], environment);
        }

        var old = Live(TestLife.Rules, TestLife.Rules);
        var retuned = Live(slowSeeds, TestLife.Rules);
        var planted = Live(slowSeeds, slowSeeds);

        Assert.Equal(StageDay(old), StageDay(retuned));
        Assert.True(StageDay(planted) > StageDay(old));
        Assert.True(retuned.Checkpoint.State.Needs.Hydration < old.Checkpoint.State.Needs.Hydration);
        Assert.Equal(3, planted.Checkpoint.State.Development.LifeRulesVersion);

        static DateTimeOffset StageDay(PlantAdvance advance) => advance.Events.First(e => e.Kind == "stage_changed").OccurredAt;
    }

    private static Func<int, PlantCheckpoint, IEnumerable<CareAction>> Give(params CareAction[] actions) => (_, _) => actions;

    private static PlantCheckpoint AfterOneHour(Func<PlantState, PlantState> start, params CareAction[] care) =>
        new TestLife().With(start).Live(1 / 24.0, Give(care)).Now;

    [Fact]
    public void EveryStageHasACodeThatReadsBack()
    {
        Assert.Equal(
            ["seed", "seedling", "vegetative", "flowering", "seeding", "senescent"],
            Enum.GetValues<LifeStage>().Select(LifeStageCodes.ToCode));
        Assert.All(Enum.GetValues<LifeStage>(), stage => Assert.Equal(stage, LifeStageCodes.FromCode(LifeStageCodes.ToCode(stage))));
        Assert.Throws<FormatException>(() => LifeStageCodes.FromCode("Seed"));
    }
}
