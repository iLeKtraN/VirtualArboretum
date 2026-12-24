using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Tests.Genetics;
using static VirtualArboretum.Plant.Core.Tests.Life.TestLife;

namespace VirtualArboretum.Plant.Core.Tests.Life;

/// <summary>The results Colin accepted in ADR 0020, "What the model showed". One test per row, in that order.</summary>
public class CarePatternTests
{
    private const double AnHour = 0.05;

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(9)]
    [InlineData(12)]
    [InlineData(18)]
    public void NoCare(int plantedHour)
    {
        var life = new TestLife(plantedHour: plantedHour).Live(30);

        Assert.Equal(2.5, life.DayOf("needs_water"), 0.1);
        Assert.Equal(3.2, life.DayOf("stressed"), AnHour);
        Assert.Equal(4.0, life.DayOf("wilted"), AnHour);
        Assert.Equal(5.8, life.DayOf("dying"), AnHour + 0.01);
        Assert.Equal(7.0, life.DayOf("died"), AnHour);
        Assert.Equal("""{"cause":"neglect"}""", life.Events[^1].Detail);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(2.5)]
    [InlineData(3)]
    public void WellKept(double waterDays)
    {
        var life = new TestLife().Live(60, Every(waterDays, 7));

        Assert.False(life.Had("stressed"));
        Assert.Equal(1, life.HeightShare, 0.005);
        Assert.Equal(17, life.DayOf("stage_changed", "\"to\":\"flowering\""), 0.5);
        Assert.Equal(26, life.DayOf("died", "old_age"), 0.5);
    }

    [Fact]
    public void Deadheaded() =>
        Assert.Equal(28, new TestLife().Live(60, Every(2.5, 7, 2)).DayOf("died", "old_age"), 0.5);

    [Fact]
    public void WaterEvery3AndAHalfDays()
    {
        var life = new TestLife().Live(60, Every(3.5, 7));

        Assert.True(life.Events.Count(e => e.Kind == "stressed") >= 4);
        Assert.False(life.Had("wilted"));
        Assert.Equal(0.95, life.HeightShare, 0.01);
    }

    [Fact]
    public void WaterEvery4Days()
    {
        var life = new TestLife().Live(60, Every(4, 7));

        Assert.True(life.Events.Count(e => e.Kind == "wilted") >= 4);
        Assert.False(life.Had("dying"));
        Assert.Equal(0.85, life.HeightShare, 0.01);
        Assert.Equal(29, life.DayOf("died", "old_age"), 0.5);
    }

    [Fact]
    public void WaterEvery5Days() => Assert.Equal(23, new TestLife().Live(60, Every(5, 7)).DayOf("died", "neglect"), 0.5);

    [Fact]
    public void FourDaysAwayInMidLife()
    {
        var usual = Every(2, 7);
        var life = new TestLife().Live(60, (hour, plant) => hour is > 240 and < 336 ? [] : usual(hour, plant));

        Assert.InRange(life.WorstStress, 0.5, 0.55);
        Assert.Equal(14, life.DayOf("wilted"), AnHour);
        Assert.InRange(life.DayOf("recovered", "\"to\":\"healthy\""), 14, 15);
    }

    [Fact]
    public void RescuedOnDay6()
    {
        TestLife Rescue(params CareAction[] care)
        {
            var usual = Every(2.5, 7);
            return new TestLife().Live(60, (hour, plant) => hour < 144 ? [] : hour == 144 ? care : usual(hour, plant));
        }

        var watered = Rescue(CareAction.Water);
        var trimmed = Rescue(CareAction.Water, CareAction.PruneDamage);

        Assert.Equal(0.87, watered.HeightShare, 0.01);
        Assert.Equal(0.91, trimmed.HeightShare, 0.01);
        Assert.Equal(1.7, watered.DayOf("recovered", "\"to\":\"healthy\"") - trimmed.DayOf("recovered", "\"to\":\"healthy\""), 0.1);
    }

    [Fact]
    public void NeverFed()
    {
        var life = new TestLife().Live(60, Every(2.5));

        Assert.Equal(9, life.DayOf("needs_food"), 0.5);
        Assert.Equal(12, life.DayOf("stressed"), 0.5);
        Assert.Equal(14, life.DayOf("wilted"), 0.5);
        Assert.Equal(24, life.DayOf("died", "neglect"), 0.5);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(10)]
    public void FedMoreOrLessOften(double feedDays) => Assert.Equal(1, new TestLife().Live(60, Every(2.5, feedDays)).HeightShare, 0.005);

    [Fact]
    public void FedOnTheDayOfPlanting()
    {
        var usual = Every(2.5, 7);
        var life = new TestLife().Live(60, (hour, plant) => hour == 1 ? [CareAction.Feed] : usual(hour, plant));

        Assert.InRange(life.DayOf("recovered") - life.DayOf("stressed"), 0.1, 0.5);
        Assert.Equal(1, life.HeightShare, 0.005);
    }

    [Fact]
    public void DoubleTapped()
    {
        var usual = Every(2.5, 7);
        var life = new TestLife().Live(60, (hour, plant) => hour == 24 ? [CareAction.Water, CareAction.Water] : usual(hour, plant));

        Assert.False(life.Had("stressed"));
        Assert.Equal(1, life.HeightShare, 0.005);
    }

    [Fact]
    public void WateredTwiceADay()
    {
        var life = new TestLife().Live(60, Every(0.5, 7));

        Assert.Equal(2.5, life.DayOf("stressed"), 0.1);
        Assert.Equal(4.1, life.DayOf("wilted"), 0.1);
        Assert.InRange(life.DayOf("died", "neglect"), 10, 11);
    }

    [Theory]
    [InlineData("0.00", 5.4)]
    [InlineData("1.00", 9.6)]
    public void WeakestAndToughestGenesWithoutCare(string gene, double day)
    {
        var genome = TestGenetics.FounderWith($"DRT={gene}", $"TRI={gene}", $"VIG={gene}");
        Assert.Equal(day, new TestLife(genome).Live(60).DayOf("died"), AnHour);
    }
}
