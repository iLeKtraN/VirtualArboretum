using VirtualArboretum.Environment.Fixed;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Environment.World.Tests;

/// <summary>Lives of the first tree (ADR 0043), which waits in <c>founders/next/</c>.</summary>
public class TreeLivesTests
{
    private static readonly FixedEnvironment Greenhouse = new(new FixedEnvironmentSettings { HeadroomCentimetres = 180 });

    [Fact]
    public void InTheGreenhouseItMeetsTheCeilingBeforeItFlowers()
    {
        var tree = Tree(Greenhouse).LookAfter(365 * 12);

        Assert.InRange(Assert.Single(tree.DaysOf("outgrowing")), 115, 123);
        Assert.InRange(tree.DaysOf("stage_changed", "\"to\":\"flowering\"")[0], 195, 205);
        Assert.Equal(16, tree.DaysOf("stage_changed", "\"to\":\"flowering\"").Count); // its gene CYC
        Assert.InRange(tree.Days / 365.25, 9, 10.5);
        Assert.Contains("old_age", tree.Events[^1].Detail);

        var inFlower = Tree(Greenhouse).LookAfter(206).Look();
        Assert.Equal(180, inFlower.HeightCm, 0.1);
        Assert.Equal(48, inFlower.Flowers.Buds);
    }

    // The figures of the climates are rough ones, and so are these ranges.
    [Theory]
    [InlineData("Seattle", 150, 185, 12, 17)]
    [InlineData("Oslo", 150, 200, 14, 22)]
    public void OutdoorsItGrowsToEightMetresOverSomeYears(string name, double earliest, double latest, double fewest, double most)
    {
        var tree = Tree((name == "Oslo" ? Places.Oslo : Places.Seattle).Outdoors()).LookAfter((int)latest);
        Assert.InRange(tree.DaysOf("stage_changed", "\"to\":\"flowering\"")[0], earliest, latest);
        Assert.InRange(tree.Look().HeightCm, 300, 330);

        tree.LookAfter(365 * 8);
        Assert.Equal(800, tree.Look().HeightCm, 0.5);

        tree.LookAfter(365 * 20);
        Assert.InRange(tree.Days / 365.25, fewest, most);
        Assert.Contains("old_age", tree.Events[^1].Detail);
        Assert.True(tree.Now.State.Condition.Average > 0.95);
        Assert.True(tree.Now.RestedSteps > 0);
    }

    [Fact]
    public void LeftAloneWhileAwakeItLastsTwoWeeks()
    {
        var tree = Tree(Greenhouse).LookAfter(60).Care(CareAction.Water, CareAction.Feed);
        var left = tree.Days;

        Assert.False(tree.LeaveAlone(60).Now.IsAlive);
        Assert.InRange(tree.Days - left, 12, 18);
    }

    private static TendedPlant Tree(IEnvironment environment) => new(environment, founder: "goldenbough-01");
}
