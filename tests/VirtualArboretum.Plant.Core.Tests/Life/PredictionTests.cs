using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.State;
using VirtualArboretum.Plant.Core.Tests.Genetics;
using static VirtualArboretum.Plant.Core.Tests.Life.TestLife;

namespace VirtualArboretum.Plant.Core.Tests.Life;

public class PredictionTests
{
    // Follows the predictions from planting to death: each must come true, and none may be skipped.
    [Fact]
    public void PredictionsWithoutCareTellTheWholeLife()
    {
        var actual = new TestLife().Live(30).Events;
        var life = new TestLife();
        var told = new List<PlantEvent>();
        while (life.Predict(life.Now) is { } next)
        {
            told.Add(next.Event);
            life.Live((next.ReadyAt - life.PlantedAt).TotalDays);
            Assert.Equal(next.Event, life.Events[^1]);
        }

        Assert.False(life.Now.IsAlive);
        Assert.Equal(actual, told);
    }

    [Fact]
    public void EventIsReadyExactlyWhenACatchUpCanProduceIt()
    {
        var life = new TestLife();
        var next = life.Predict(life.Now)!;

        Assert.Equal(next.Event.OccurredAt.AddHours(1), next.ReadyAt);
        Assert.Empty(life.Advance(life.Now, next.Event.OccurredAt).Events);
        Assert.Equal([next.Event], life.Advance(life.Now, next.ReadyAt).Events);
    }

    // Care tapped this hour isn't in the checkpoint yet, but must already move the prediction.
    [Fact]
    public void CareSinceTheCheckpointCounts()
    {
        var life = new TestLife().Live(2.4);
        var dry = life.Predict(life.Now)!;
        Assert.Equal("needs_water", dry.Event.Kind);

        var watered = life.Predict(life.Now, new CareEvent(life.Now.AsOf.AddMinutes(23), CareAction.Water))!;
        Assert.True(watered.ReadyAt > dry.ReadyAt.AddDays(1));
    }

    [Fact]
    public void DeadAndSleepingPlantsPredictNothing()
    {
        Assert.Null(Predict(new TestLife().Live(30)));
        Assert.Null(Predict(new TestLife(TestGenetics.FounderWith("RES=R")).Live(30)));

        static PredictedEvent? Predict(TestLife life) => life.Predict(life.Now);
    }

    [Fact]
    public void LooksNoFurtherThanTheHorizon()
    {
        // Permanent night: no growth, and no drying either.
        var still = new TestLife(settings: new() { DaylightStart = TimeSpan.Zero, DaylightEnd = TimeSpan.Zero, Evaporation = 0 });
        Assert.Null(still.Predict(still.Now));

        // Dry in 2.51 days at normal speed, so just over 13 and just over 15 at these.
        Assert.Equal("needs_water", First(0.19)?.Kind);
        Assert.Null(First(0.165));

        static PlantEvent? First(double evaporation)
        {
            var life = new TestLife(settings: new() { DaylightStart = TimeSpan.Zero, DaylightEnd = TimeSpan.Zero, Evaporation = evaporation });
            return life.Predict(life.Now)?.Event;
        }
    }
}
