using VirtualArboretum.Environment.Fixed;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Rules;
using VirtualArboretum.Plant.Core.State;
using VirtualArboretum.Plant.Core.Tests.Genetics;

namespace VirtualArboretum.Plant.Core.Tests.Life;

/// <summary>What rain, frost and the season do to a plant (docs/spec/phase-2.md, R10 to R14 and D1).</summary>
public class WeatherTests
{
    private static readonly DateTimeOffset PlantedAt = new(2027, 3, 14, 9, 0, 0, TimeSpan.Zero);

    // D1: a plant from Phase 1 keeps its first rules for its stages, while the rules in force are now version 2.
    [Theory]
    [InlineData(1, 2.0)]
    [InlineData(2, 2.5)]
    [InlineData(3, 4.0)] // neglected now and then
    [InlineData(4, 0)] // left alone
    public void AGreenhouseLifeIsTheSameUnderBothVersionsOfTheRules(long seed, double waterDays)
    {
        var first = CoreRules.Parse(TestLife.ReadRules(1));
        var second = CoreRules.Parse(TestLife.ReadRules(2));
        var environment = new FixedEnvironment();
        var before = new PlantLife(TestGenetics.Founder, seed, PlantedAt, first, first, 9);
        var after = new PlantLife(TestGenetics.Founder, seed, PlantedAt, second, first, 9);
        var care = TestLife.Every(waterDays, feedDays: waterDays * 2);

        var (old, now) = (before.Start(), after.Start());
        for (var hour = 0; old.IsAlive && hour < 60 * 24; hour++)
        {
            CareEvent[] given = [.. care(hour, old).Select(action => new CareEvent(old.AsOf.AddMinutes(5), action))];
            var to = old.AsOf.AddHours(1);
            var (oldStep, newStep) = (before.Advance(old, to, given, environment), after.Advance(now, to, given, environment));
            (old, now) = (oldStep.Checkpoint, newStep.Checkpoint);

            Assert.Equal(oldStep.Events, newStep.Events);
            Assert.Equal(old.State.Write(), now.State.Write());
            Assert.Equal(old, now with { State = old.State });
        }

        Assert.False(old.IsAlive);
    }

    [Fact]
    public void RainFillsAPlantButNeverBeyondFull()
    {
        var life = new TestLife(environment: new TestWeather(rain: hour => hour < 24 ? 0 : 1)).Live(1);
        var dry = life.Now.State.Needs.Hydration;

        life.Live(1 + (1 / 24.0));
        Assert.InRange(life.Now.State.Needs.Hydration, dry + 0.04, dry + 0.065);

        life.Live(3);
        Assert.InRange(life.Now.State.Needs.Hydration, 0.98, 1);
        Assert.False(life.Had("needs_water"));
        Assert.Equal(0, life.WorstStress);
    }

    [Fact]
    public void RainTakesNothingFromAWateredPlant()
    {
        var life = new TestLife(environment: new TestWeather(rain: _ => 5)).Live(0.5, (hour, _) => hour == 0 ? [CareAction.Water] : []);
        Assert.True(life.Now.State.Needs.Hydration > 1);
    }

    [Fact]
    public void NeedsAreWorkedOutWithTheRainToCome()
    {
        var dry = new TestLife().PredictNeeds().WaterAt!.Value;
        var rainOnDayTwo = new TestLife(environment: new TestWeather(rain: hour => hour is >= 48 and < 58 ? 1 : 0)).PredictNeeds().WaterAt!.Value;

        Assert.InRange((rainOnDayTwo - dry).TotalDays, 1.5, 3);
    }

    // R13: one night leaves it stressed, not wilting; about 36 hours without a break kill it.
    [Fact]
    public void OneNightOfFrostStressesAndADayAndAHalfKills()
    {
        var night = new TestLife(environment: new TestWeather(frost: hour => hour is >= 240 and < 250)).Live(11, TestLife.WhenNeeded);
        Assert.InRange(night.WorstStress, 0.35, 0.45);
        Assert.True(night.Had("stressed"));
        Assert.False(night.Had("wilted"));

        var winter = new TestLife(environment: new TestWeather(frost: hour => hour >= 240)).Live(15, TestLife.WhenNeeded);
        Assert.False(winter.Now.IsAlive);
        Assert.InRange((winter.Now.AsOf - winter.PlantedAt).TotalHours - 240, 30, 40);
        Assert.Contains("frost", winter.Events[^1].Detail);
    }

    // F29: the first frost that finds leaves draws the pattern, and it stays.
    [Fact]
    public void TheFirstFrostDrawsItsPatternOnLeavesThatCanCarryIt()
    {
        var environment = new TestWeather(frost: hour => hour is < 3 or (>= 240 and < 244) or (>= 300 and < 302));
        var life = new TestLife(TestGenetics.FounderWith("FRS=F"), environment: environment).Live(10, TestLife.WhenNeeded);
        Assert.False(life.Had("trait_discovered")); // the seed had frost, but no leaves
        Assert.Null(life.Look().Plant.FrostPattern);

        life.Live(14, TestLife.WhenNeeded);
        var found = Assert.Single(life.Events, item => item.Kind == "trait_discovered");
        Assert.Contains("FRS", found.Detail);
        Assert.InRange((found.OccurredAt - PlantedAt).TotalHours, 240, 241);
        Assert.InRange(life.Look().Plant.FrostPattern!.Value, 0, 1);

        var primed = new TestLife(TestGenetics.FounderWith("FRS=p"), environment: environment).Live(14, TestLife.WhenNeeded);
        Assert.False(primed.Had("trait_discovered"));
        Assert.Null(primed.Look().Plant.FrostPattern);
    }

    [Fact]
    public void ASeedOutOfSeasonRestsAndThenLivesAsIfPlantedThen()
    {
        const int Rest = 24 * 100;
        var resting = new TestLife(environment: new TestWeather(frost: hour => hour < Rest, maySprout: hour => hour >= Rest));
        resting.Live(100, (hour, _) => hour == 50 ? [CareAction.Water] : []);
        Assert.Empty(resting.Events);
        Assert.Equal(new TestLife().Now.State.Write(), resting.Now.State.Write());
        Assert.Equal(Rest, resting.Now.RestedSteps);

        resting.Live(160, Shifted(TestLife.Every(2.5, 6), Rest));
        var other = new TestLife(environment: new TestWeather()).Live(60, TestLife.Every(2.5, 6));

        Assert.Equal(other.Now.State.Write(), resting.Now.State.Write());
        Assert.Equal(other.Events.Select(item => (item.Kind, item.OccurredAt.AddHours(Rest))), resting.Events.Select(item => (item.Kind, item.OccurredAt)));
        Assert.Equal(resting.Now with { State = null! }, resting.InOneGo(resting.Now.AsOf).Checkpoint with { State = null! });

        static Func<int, PlantCheckpoint, IEnumerable<CareAction>> Shifted(Func<int, PlantCheckpoint, IEnumerable<CareAction>> care, int by) =>
            (hour, plant) => care(hour - by, plant);
    }

    [Fact]
    public void RainWakesASleepingPlant()
    {
        var genome = TestGenetics.FounderWith("RES=R");
        var life = new TestLife(genome, environment: new TestWeather(rain: hour => hour is >= 480 and < 490 ? 1 : 0)).Live(20);
        Assert.True(life.Had("dormant"));
        Assert.False(life.Had("revived"));

        life.Live(21);
        Assert.True(life.Had("revived"));
    }

    /// <summary>The fixed environment, but for what a test sets by the hour since planting.</summary>
    private sealed class TestWeather(Func<int, double>? rain = null, Func<int, bool>? frost = null, Func<int, bool>? maySprout = null) : IEnvironment
    {
        private readonly FixedEnvironment _rest = new();

        public EnvironmentSnapshot Sample(DateTimeOffset worldTime)
        {
            var hour = (int)Math.Floor((worldTime - PlantedAt).TotalHours);
            return _rest.Sample(worldTime) with
            {
                RainMillimetres = rain?.Invoke(hour) ?? 0,
                IsFreezing = frost?.Invoke(hour) ?? false,
                SeedsMaySprout = maySprout?.Invoke(hour) ?? true,
            };
        }
    }
}
