using VirtualArboretum.Environment.World.Tests;
using VirtualArboretum.Tests.Shared;
using Climates = VirtualArboretum.Environment.World.Tests.Places;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>
/// Whole years of gardens in real weather (docs/spec/phase-3.md, C10; ADR 0044).
/// </summary>
public class GardenYearsTests
{
    private const int Gardens = 24;

    // Decisions 1, 3, 5 and 6: about 60 waterings a year in place of 275, and a garden that lives on for longer.
    [Fact]
    public void SoilAndShadeSaveMostOfTheCareAndLeaveSomethingToDo()
    {
        var weather = GardenTrial.ReadWeather("seattle");
        var with = Try(TestDatabase.GardenRules.Soil);
        var without = Try(null);

        Assert.InRange(without.Water, 240, 310);
        Assert.InRange(with.Water, 40, 95);
        Assert.InRange(with.Feed, 20, without.Feed / 2);
        Assert.True(with.Alone > 3 * without.Alone, $"Left alone, its plants lived {with.Alone} days in place of {without.Alone}.");

        (double Water, double Feed, double Alone) Try(SoilRules? rules)
        {
            var gardens = Enumerable.Range(0, Gardens).AsParallel()
                .Select(number => (Tended: Live(number, isTended: true).Care, Alone: Live(number, isTended: false).PlantDays)).ToList();
            return (gardens.Average(garden => garden.Tended.Water), gardens.Average(garden => garden.Tended.Feed), gardens.Average(garden => garden.Alone));

            GardenTrial Live(int number, bool isTended) => new GardenTrial(Climates.Seattle.Outdoors(weather), new Random(number), rules)
                .Live(new DateTimeOffset(2016 + (number % 7), 4, 15, 9, 0, 0, TimeSpan.Zero), 365, isTended);
        }
    }

    // The aim of Decision 2: three years alone, and on 60 days or more of each at least three living plants, in 9 of 10 gardens.
    [Fact]
    public void AGardenLeftAloneForThreeYearsSowsItself()
    {
        var weather = GardenTrial.ReadWeather("seattle");
        var gardens = Enumerable.Range(0, 36).AsParallel().Select(number => new GardenTrial(Climates.Seattle.Outdoors(weather), new Random(number), TestDatabase.GardenRules.Soil)
            .Live(new DateTimeOffset(2016 + (number % 5), 4, 15, 9, 0, 0, TimeSpan.Zero), 3 * 365, isTended: false).GoodDays).ToList();

        Assert.All(gardens, garden => Assert.Equal(3, garden.Count));
        var good = gardens.Count(garden => garden.All(days => days >= 60));
        Assert.True(good >= 0.9 * gardens.Count, $"{good} of {gardens.Count} gardens: {string.Join(", ", gardens.Select(garden => string.Join("/", garden)))}");
    }
}
