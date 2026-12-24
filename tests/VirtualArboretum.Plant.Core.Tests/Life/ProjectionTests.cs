using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.State;
using static VirtualArboretum.Plant.Core.Tests.Life.TestLife;

namespace VirtualArboretum.Plant.Core.Tests.Life;

/// <summary>What a gardener sees between two saved hours, and what they are told is coming.</summary>
public class ProjectionTests
{
    [Fact]
    public void ThePlantDriesBetweenTheHours()
    {
        var life = new TestLife().Live(1);
        var hourly = life.Now.State.Needs.Hydration - life.Project(60).State.Needs.Hydration;

        Assert.True(hourly > 0);
        Assert.Equal(life.Now.State.Needs.Hydration, life.Project(0).State.Needs.Hydration);
        Assert.Equal(life.Now.State.Needs.Hydration - (hourly / 2), life.Project(30).State.Needs.Hydration, 0.000002);
    }

    [Fact]
    public void AWholeHourAheadIsWhatACatchUpWillFind()
    {
        for (var hour = 1; hour < 60; hour += 7)
        {
            var life = new TestLife().Live(5 + (hour / 24.0), Every(2, 7));
            var next = life.Advance(life.Now, life.Now.AsOf + StepGrid.Step).Checkpoint;
            var seen = life.Project(60);
            Assert.Equal(next.State.Write(), seen.State.Write());
            Assert.Equal(next with { State = seen.State }, seen);
        }
    }

    [Fact]
    public void CareShowsAtOnce()
    {
        var life = new TestLife().Live(2);
        var water = new CareEvent(life.Now.AsOf.AddMinutes(23), CareAction.Water);
        Assert.InRange(life.Project(24, water).State.Needs.Hydration, 0.98, 1);

        // Even before the plant's life has started.
        var seed = new TestLife();
        Assert.True(seed.Project(-30, new CareEvent(seed.Now.AsOf.AddMinutes(-31), CareAction.Feed)).State.Needs.Nutrients > seed.Now.State.Needs.Nutrients);
    }

    [Fact]
    public void APlantInItsLastHourCanStillBeSaved()
    {
        var life = new TestLife();
        while (life.Advance(life.Now, life.Now.AsOf + StepGrid.Step).Checkpoint.IsAlive)
        {
            life.Live((life.Now.AsOf - life.PlantedAt).TotalDays + (1 / 24.0));
        }

        var seen = life.Project(59.9);
        Assert.True(seen.IsAlive);
        Assert.Equal(ConditionBand.Dying, seen.State.Condition.Band);

        var water = new CareEvent(life.Now.AsOf.AddMinutes(59), CareAction.Water);
        Assert.True(life.Advance(life.Now, life.Now.AsOf + StepGrid.Step, water).Checkpoint.IsAlive);
    }

    [Fact]
    public void OnlyOneHourCanBeProjected() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new TestLife().Project(61));

    [Fact]
    public void NeedsAreForetoldEachOnTheirOwn()
    {
        var life = new TestLife();
        var forecast = life.PredictNeeds();
        life.Live(3);
        Assert.Equal(life.Events.First(e => e.Kind == "needs_water").OccurredAt, forecast.WaterAt);

        // Already thirsty: there is nothing left to foretell until it is watered.
        Assert.Null(life.PredictNeeds().WaterAt);
        var water = new CareEvent(life.Now.AsOf.AddMinutes(5), CareAction.Water);
        Assert.InRange(life.PredictNeeds(water).WaterAt!.Value, life.Now.AsOf.AddDays(2), life.Now.AsOf.AddDays(3));

        // Hunger behind thirst: watered every other day, looked at the day before.
        var hungryOn = new TestLife().Live(20, Every(2)).DayOf("needs_food");
        var cared = new TestLife().Live(hungryOn - 1, Every(2));
        Assert.Equal(hungryOn, (cared.PredictNeeds().FoodAt!.Value - cared.PlantedAt).TotalDays, 0.1);
    }
}
