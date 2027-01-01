using VirtualArboretum.Environment.Fixed;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.State;
using VirtualArboretum.Plant.Core.Tests.Genetics;

namespace VirtualArboretum.Plant.Core.Tests.Life;

/// <summary>What a plant does with the food and water that come from the soil (ADR 0044). Without any it lives as it always did.</summary>
public class SoilTests
{
    [Fact]
    public void FoodFillsTheMeterButNeverAboveFull()
    {
        var alone = new TestLife().Live(3).Now.State.Needs.Nutrients;
        Assert.Equal(alone + 0.1, With(food: 0.1).Live(3).Now.State.Needs.Nutrients, 4);

        var full = With(food: 1).Live(2 + (1 / 24.0));
        Assert.InRange(full.Now.State.Needs.Nutrients, 0.98, 1);
        Assert.Equal(0, full.WorstStress);

        // What the gardener gave too much of stays too much, and no more.
        var (fed, alsoFromSoil) = (Overfed(new TestLife()), Overfed(With(food: 1)));
        Assert.True(fed > 1);
        Assert.Equal(fed, alsoFromSoil);

        static double Overfed(TestLife life) => life.Live(2 + (1 / 24.0), (hour, _) => hour == 47 ? [CareAction.Feed, CareAction.Feed, CareAction.Feed] : []).Now.State.Needs.Nutrients;
    }

    [Fact]
    public void WaterComesAndGoes()
    {
        var alone = new TestLife().Live(2 + (1 / 24.0)).Now.State.Needs.Hydration;
        Assert.Equal(alone + 0.05, With(water: 0.05).Live(2 + (1 / 24.0)).Now.State.Needs.Hydration, 5);
        Assert.Equal(alone - 0.05, With(water: -0.05).Live(2 + (1 / 24.0)).Now.State.Needs.Hydration, 5);
        Assert.Equal(0, With(water: -1).Live(2 + (1 / 24.0)).Now.State.Needs.Hydration);
    }

    [Fact]
    public void AProjectionGivesAShareOfIt()
    {
        var life = new PlantLife(TestGenetics.Founder, 0, new DateTimeOffset(2027, 3, 14, 9, 0, 0, TimeSpan.Zero), TestLife.Rules, TestLife.Rules, 9);
        var start = life.Start() with { State = life.Start().State with { Needs = new PlantNeeds(0.5, 0.5) } };
        var half = life.Project(start, start.AsOf.AddMinutes(30), [], new Soil(0.2, 0.1, _ => true)).State.Needs;
        var alone = life.Project(start, start.AsOf.AddMinutes(30), [], new FixedEnvironment()).State.Needs;
        Assert.Equal((alone.Hydration + 0.05, alone.Nutrients + 0.1), (Math.Round(half.Hydration, 6), Math.Round(half.Nutrients, 6)));
    }

    // Once the soil around it is moist again, a plant that dried up comes back as if it had rained.
    [Fact]
    public void WaterFromNeighboursWakesAPlantThatDriedUp()
    {
        var genome = TestGenetics.FounderWith("RES=R");
        var life = new TestLife(genome, environment: new Soil(0, 0.4, hour => hour > 24 * 20)).Live(25);
        Assert.True(life.Had("dormant"));
        Assert.True(life.Had("revived"));
        Assert.False(new TestLife(genome).Live(25).Had("revived"));
    }

    [Theory]
    [InlineData(-0.1, 0)]
    [InlineData(1.1, 0)]
    [InlineData(0, 1.1)]
    [InlineData(0, -1.1)]
    [InlineData(0, double.NaN)]
    public void WhatIsOutOfRangeIsRefused(double food, double water) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new FixedEnvironment().Sample(DateTimeOffset.UnixEpoch) with { FoodFromSoil = food, WaterFromNeighbours = water });

    private static TestLife With(double food = 0, double water = 0) => new(environment: new Soil(food, water, hour => hour == 48));

    private sealed class Soil(double food, double water, Func<int, bool> isGiven) : IEnvironment
    {
        private static readonly DateTimeOffset PlantedAt = new TestLife().PlantedAt;
        private readonly FixedEnvironment _world = new();

        public EnvironmentSnapshot Sample(DateTimeOffset worldTime) =>
            isGiven((int)Math.Floor((worldTime - PlantedAt).TotalHours)) ? _world.Sample(worldTime) with { FoodFromSoil = food, WaterFromNeighbours = water } : _world.Sample(worldTime);
    }

    // F40: it shows by a neighbour's stress, in leaf and awake, and nothing about the plant changes by that.
    [Fact]
    public void AWarningPlantIsFoundByTheStressOfItsNeighbour()
    {
        var beside = new Beside(hour => hour is 1 or 240 or 264);
        var life = new TestLife(TestGenetics.FounderWith("WRN=W"), environment: beside).Live(14, TestLife.WhenNeeded);
        var found = Assert.Single(life.Events, item => item.Kind == "trait_discovered" && item.Detail!.Contains("WRN", StringComparison.Ordinal));
        Assert.Equal(life.PlantedAt.AddHours(240), found.OccurredAt, TimeSpan.FromHours(1)); // as a seed it noticed nothing

        var alone = new TestLife(TestGenetics.FounderWith("WRN=W")).Live(14, TestLife.WhenNeeded);
        Assert.DoesNotContain(alone.Events, item => item.Detail?.Contains("WRN", StringComparison.Ordinal) == true);
        Assert.Equal((alone.Now.Stage, alone.Now.BiologicalAgeSeconds, alone.Now.State.Needs, alone.Now.State.Condition), (life.Now.Stage, life.Now.BiologicalAgeSeconds, life.Now.State.Needs, life.Now.State.Condition));

        var primed = new TestLife(TestGenetics.FounderWith("WRN=p"), environment: beside).Live(14, TestLife.WhenNeeded);
        Assert.DoesNotContain(primed.Events, item => item.Detail?.Contains("WRN", StringComparison.Ordinal) == true);
    }

    private sealed class Beside(Func<int, bool> isStressed) : IEnvironment
    {
        private static readonly DateTimeOffset PlantedAt = new TestLife().PlantedAt;
        private readonly FixedEnvironment _world = new();

        public EnvironmentSnapshot Sample(DateTimeOffset worldTime) =>
            _world.Sample(worldTime) with { IsNeighbourStressed = isStressed((int)Math.Floor((worldTime - PlantedAt).TotalHours)) };
    }

    // E4: only what comes up by itself starts with what the soil holds.
    [Fact]
    public void ASeedThatComesUpByItselfStartsWithTheWaterOfItsPlace()
    {
        var (planted, wild) = (Create(null), Create(0.64));
        Assert.Equal(TestLife.Rules.Needs.Start.Hydration, planted.Needs.Hydration);
        Assert.Equal(0.64, wild.Needs.Hydration);
        Assert.Equal(planted.Needs.Nutrients, wild.Needs.Nutrients);

        static Plant.Core.State.PlantState Create(double? water) => new PlantLife(
            TestGenetics.Founder, 0, new DateTimeOffset(2027, 3, 14, 9, 0, 0, TimeSpan.Zero), TestLife.Rules, TestLife.Rules, 9, startWater: water).Start().State;
    }
}
