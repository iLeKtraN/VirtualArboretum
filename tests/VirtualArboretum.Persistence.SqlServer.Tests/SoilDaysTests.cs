using VirtualArboretum.Environment.World;
using VirtualArboretum.Environment.World.Tests;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.State;
using VirtualArboretum.Tests.Shared;
using Climates = VirtualArboretum.Environment.World.Tests.Places;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>How a day is settled between the places outdoors (ADR 0044). They stand in two rows: 0 to 3 behind, 4 to 7 in front.</summary>
public class SoilDaysTests
{
    private static readonly DateTimeOffset Yesterday = new(2027, 6, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Today = Yesterday.AddDays(1);
    private static readonly OutdoorEnvironment Summer = Climates.Seattle.Outdoors();
    private static readonly SoilDays Soil = new(TestDatabase.GardenRules.Soil, TestDatabase.Rules.Needs);
    private static readonly SoilPlant?[] Nobody = new SoilPlant?[SoilDays.Places];

    // The example in Decision 5.
    [Fact]
    public void WaterMovesToDrierNeighbours()
    {
        var (soil, _) = Turn(index => index == 1 ? 1 : 0.4);

        Assert.Equal(0.9, soil[1].Moisture, 6); // 2.5 points to each of three beside it, and half of that across two corners
        Assert.Equal([0.425, 0.425, 0.425], new[] { 0, 2, 5 }.Select(index => soil[index].Moisture));
        Assert.Equal([0.4125, 0.4125], new[] { 4, 6 }.Select(index => soil[index].Moisture));
        Assert.Equal([0.4, 0.4], new[] { 3, 7 }.Select(index => soil[index].Moisture));
    }

    [Fact]
    public void NoWaterIsLostOrMadeAndDrySoilKeepsIts()
    {
        var random = new Random(1);
        var moisture = Enumerable.Range(0, SoilDays.Places).Select(_ => random.NextDouble()).ToArray();
        var (soil, _) = Turn(index => moisture[index]);
        Assert.Equal(moisture.Sum(), soil.Sum(place => place.Moisture), 4);

        (soil, _) = Turn(index => index / 16.0);
        Assert.Equal(Enumerable.Range(0, SoilDays.Places).Select(index => index / 16.0), soil.Select(place => place.Moisture));
    }

    [Fact]
    public void ATallPlantInLeafShadesWhatIsShorterBesideIt()
    {
        var (life, grown) = Grown("shrub-01", days: 400);
        var height = life.Look(grown, Today, Summer).HeightCm;
        Assert.True(height > 50);
        var full = Math.Min(1, height / 100);
        var plants = Nobody.ToArray();
        plants[1] = new SoilPlant(life, grown, LastDay: null);

        var (soil, days) = Turn(_ => 0.5, plants);
        Assert.All(new[] { 0, 2, 5 }, index => Assert.Equal(1 - (0.5 * full), soil[index].DryingShare, 5));
        Assert.All(new[] { 3, 4, 6, 7 }, index => Assert.Equal(1, soil[index].DryingShare));
        Assert.Equal(1 - (0.7 * life.Woodiness * full), days[1]!.DryingShare, 5); // its own roots

        // Two of the same height don't shade each other, and both shade the one between them.
        plants[3] = plants[1];
        (soil, _) = Turn(_ => 0.5, plants);
        Assert.Equal(1 - (0.5 * Math.Min(1, 2 * full)), soil[2].DryingShare, 5);
        Assert.Equal(soil[1].DryingShare, soil[3].DryingShare);

        // Asleep it has no leaves. It still has roots.
        plants[1] = plants[3] = new SoilPlant(life, Asleep(grown, Yesterday.AddDays(-9)), LastDay: null);
        (soil, _) = Turn(_ => 0.5, plants);
        Assert.Equal(1, soil[2].DryingShare);
        Assert.True(soil[1].DryingShare < 1);
    }

    [Fact]
    public void TheSoilTopsAPlantUpButNeverAboveFull()
    {
        var (life, grown) = Grown("annual-01", days: 10);
        Assert.Equal(0.15, Gift(0.3, food: 2));
        Assert.Equal(0.04, Gift(0.96, food: 2), 6);
        Assert.Equal(0.07, Gift(0.3, food: 0.07), 6);
        Assert.Equal(0, Gift(1.1, food: 2));
        Assert.Equal(0, Gift(0.3, food: 2, plant => Asleep(plant, Yesterday)));
        Assert.Equal(0, Gift(0.3, food: 2, plant => plant with { Stage = LifeStage.Seed }));

        double Gift(double nutrients, double food, Func<PlantCheckpoint, PlantCheckpoint>? change = null)
        {
            var plant = grown with { State = grown.State with { Needs = new PlantNeeds(0.6, nutrients) } };
            var plants = Nobody.ToArray();
            plants[0] = new SoilPlant(life, change?.Invoke(plant) ?? plant, LastDay: null);
            var (soil, days) = Turn(_ => 0.5, plants, food);
            Assert.Equal(food - days[0]!.Food, soil[0].Food, 6);
            return days[0]!.Food;
        }
    }

    // E13: side by side or one behind the other, not across a corner. One that sleeps or is dead is not stressed.
    [Fact]
    public void APlantIsBesideAStressedOne()
    {
        var (life, grown) = Grown("annual-01", days: 10);
        Assert.Equal([null, null, 7L, null, null, null, null, null], Beside(ConditionBand.Stressed));
        Assert.Equal([null, null, 7L, null, null, null, null, null], Beside(ConditionBand.Dying));
        Assert.All(Beside(ConditionBand.Healthy), Assert.Null);
        Assert.All(Beside(ConditionBand.Stressed, plant => Asleep(plant, Yesterday)), Assert.Null);
        Assert.All(Beside(ConditionBand.Stressed, plant => plant with { IsAlive = false }), Assert.Null);

        long?[] Beside(ConditionBand band, Func<PlantCheckpoint, PlantCheckpoint>? change = null)
        {
            var stressed = grown with { State = grown.State with { Condition = grown.State.Condition with { Band = band } } };
            var plants = Nobody.ToArray();
            plants[1] = new SoilPlant(life, change?.Invoke(stressed) ?? stressed, LastDay: null, Id: 7);
            plants[2] = new SoilPlant(life, grown, LastDay: null, Id: 8);
            plants[4] = new SoilPlant(life, grown, LastDay: null, Id: 9); // across the corner
            return [.. Turn(_ => 0.5, plants).Days.Select(day => day?.StressedNeighbour)];
        }
    }

    // E1: a third of a day's food falls on the same day, and three quarters of what falls becomes food again.
    [Fact]
    public void APlantGivesBackPartOfWhatItTook()
    {
        var (life, grown) = Grown("annual-01", days: 10);
        var before = new PlantDay(Yesterday, 1, 0, 0, grown.BiologicalAgeSeconds - (9 * 86400), FoodKept: 0.9);
        var taken = life.FoodTakenIn(9 * 86400);
        Assert.InRange(taken, 0.05, 0.3);

        var (soil, days) = Turn(_ => 0.5, With(grown));
        var shed = taken / 3 * 0.75;
        Assert.Equal(0.9 + (taken * 2 / 3), days[0]!.FoodKept, 4);
        Assert.Equal(shed / 2, soil[0].Leaves, 4);
        Assert.Equal(shed / 4, soil[1].Leaves, 4);
        Assert.Equal(shed / 4, soil[4].Leaves, 4);
        Assert.Equal(0, soil[5].Leaves);

        // Half of what it holds when it falls asleep, and all when it dies, but only once.
        (soil, days) = Turn(_ => 0.5, With(Asleep(grown, Yesterday.AddHours(5))));
        Assert.Equal((0.9 + (taken * 2 / 3)) / 2, days[0]!.FoodKept, 4);
        var dead = grown with { IsAlive = false, AsOf = Yesterday.AddHours(7) };
        (soil, days) = Turn(_ => 0.5, With(dead));
        Assert.Null(days[0]);
        Assert.Equal((0.9 + taken) * 0.75, soil.Sum(place => place.Leaves), 4);
        var (next, _) = Soil.Turn(soil, With(dead), Today, Today.AddDays(1), Summer);
        Assert.Equal(soil.Sum(place => place.Leaves + place.Food), next.Sum(place => place.Leaves + place.Food), 4); // it only rots

        SoilPlant?[] With(PlantCheckpoint plant)
        {
            var plants = Nobody.ToArray();
            plants[0] = new SoilPlant(life, plant, before);
            return plants;
        }
    }

    [Fact]
    public void LeavesCoverTheGroundAndTurnIntoFoodOnWarmDaysOnly()
    {
        var soil = Enumerable.Repeat(new SoilPlace(0.5, Today, Food: 0, Leaves: 0.25, DryingShare: 1), SoilDays.Places).ToArray();
        var at = Today;
        for (var day = 0; day < 42; day++)
        {
            (soil, _) = Soil.Turn(soil, Nobody, at, at.AddDays(1), Summer);
            Assert.Equal(1 - (0.5 * Math.Min(1, soil[0].Leaves / 0.5)), soil[0].DryingShare, 5);
            at = at.AddDays(1);
        }

        Assert.Equal(0.125, soil[0].Leaves, 3);
        Assert.Equal(0.125, soil[0].Food, 3);

        var winter = new DateTimeOffset(2027, 1, 10, 0, 0, 0, TimeSpan.Zero);
        var cold = Enumerable.Repeat(new SoilPlace(0.5, winter, 0, 0.25, 1), SoilDays.Places).ToArray();
        (cold, _) = Soil.Turn(cold, Nobody, winter.AddDays(-1), winter, Climates.Oslo.Outdoors());
        Assert.Equal(0.25, cold[0].Leaves);
    }

    [Fact]
    public void AnEmptyPlaceGoesOnWithTheWeather()
    {
        var start = new SoilPlace(0.5, Yesterday, 0, 0, DryingShare: 1);
        var dry = Enumerable.Range(0, 48).ToDictionary(hour => Yesterday.AddHours(hour), _ => new WeatherHour(20, 0, 0.1m));
        var rainy = dry.ToDictionary(hour => hour.Key, _ => new WeatherHour(20, 1, 0));
        var sun = Soil.DryOut(start, Today, Climates.Seattle.Outdoors(dry));
        Assert.InRange(sun.Moisture, 0.2, 0.45);
        Assert.Equal((0.5 - sun.Moisture) / 2, 0.5 - Soil.DryOut(start with { DryingShare = 0.5 }, Today, Climates.Seattle.Outdoors(dry)).Moisture, 5);
        Assert.Equal(1, Soil.DryOut(start, Today, Climates.Seattle.Outdoors(rainy)).Moisture, 1);

        // In two goes it is the same, and it never goes back.
        var half = Soil.DryOut(start, Yesterday.AddHours(7), Climates.Seattle.Outdoors(dry));
        Assert.Equal(sun.Moisture, Soil.DryOut(half, Today, Climates.Seattle.Outdoors(dry)).Moisture, 5);
        Assert.Equal(sun, Soil.DryOut(sun, Yesterday, Climates.Seattle.Outdoors(dry)));
    }

    private static (SoilPlace[] Soil, PlantDay?[] Days) Turn(Func<int, double> moisture, SoilPlant?[]? plants = null, double food = 0)
    {
        // A living plant's meter is the moisture of its place.
        plants = plants?.Select((plant, index) => plant is { Checkpoint: { IsAlive: true } lived }
            ? plant with { Checkpoint = lived with { AsOf = Today, State = lived.State with { Needs = lived.State.Needs with { Hydration = moisture(index) } } } }
            : plant).ToArray();
        var soil = Enumerable.Range(0, SoilDays.Places).Select(index => new SoilPlace(moisture(index), plants is null ? Today : Yesterday, food, 0, 1));
        return Soil.Turn([.. soil], plants ?? Nobody, Yesterday, Today, Summer);
    }

    private static PlantCheckpoint Asleep(PlantCheckpoint plant, DateTimeOffset since) =>
        plant with { State = plant.State with { Dormancy = new PlantDormancy(DormancyReason.Winter, since) } };

    // Grown in the greenhouse, where it needs only water and food.
    private static (PlantLife Life, PlantCheckpoint Plant) Grown(string founder, int days)
    {
        var start = Today.AddDays(-days);
        var life = new PlantLife(ReviewedFiles.Founder(founder), randomSeed: 1, start, TestDatabase.Rules, TestDatabase.Rules, compressionFactor: 9);
        var plant = life.Start();
        for (var day = start; day < Today; day = day.AddDays(1))
        {
            CareEvent[] care =
            [
                .. plant.State.Needs.Hydration < 0.6 ? new[] { new CareEvent(day, CareAction.Water) } : [],
                .. plant.State.Needs.Nutrients < 0.5 ? new[] { new CareEvent(day, CareAction.Feed) } : [],
            ];
            plant = life.Advance(plant, day.AddDays(1), care, TestDatabase.World.Greenhouse).Checkpoint;
        }

        Assert.True(plant.IsAlive);
        return (life, plant);
    }
}
