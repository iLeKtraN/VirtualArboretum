namespace VirtualArboretum.Environment.World.Tests;

/// <summary>When seasonal seed is on the shelf (docs/spec/phase-2.md, R26, R27, D8).</summary>
public sealed class SeedCalendarTests
{
    private const string Sydney = "84be0e3ffffffff";

    private static readonly SeedCalendar North = SeedCalendar.For(Places.Seattle.Place, Places.Seattle.Climate);
    private static readonly SeedCalendar South = SeedCalendar.For(Hexagon.Parse(Sydney), Places.Seattle.Climate);
    private static readonly SeedCalendar Tropics = SeedCalendar.For(Places.Singapore.Place, Places.Singapore.Climate);

    [Theory]
    [InlineData("2027-02-28", Season.Winter, "2026-12-01", "2027-03-01")]
    [InlineData("2027-03-01", Season.Spring, "2027-03-01", "2027-06-01")]
    [InlineData("2027-08-31", Season.Summer, "2027-06-01", "2027-09-01")]
    [InlineData("2027-11-30", Season.Autumn, "2027-09-01", "2027-12-01")]
    [InlineData("2028-02-29", Season.Winter, "2027-12-01", "2028-03-01")]
    public void TheNorthHasItsSeasons(string date, Season season, string start, string end)
    {
        Assert.Equal(new SeasonDates(season, DateOnly.Parse(start), DateOnly.Parse(end)), North.On(DateOnly.Parse(date)));
        Assert.Equal(North.On(DateOnly.Parse(date)), SeedCalendar.Usual.On(DateOnly.Parse(date)));
    }

    [Fact]
    public void TheSouthHasThemTheOtherWayRound()
    {
        for (var day = new DateOnly(2027, 1, 1); day.Year == 2027; day = day.AddDays(1))
        {
            var (north, south) = (North.On(day), South.On(day));
            Assert.Equal(((int)north.Season + 2) % 4, (int)south.Season);
            Assert.Equal(north.Start, south.Start);
        }
    }

    [Fact]
    public void InTheTropicsTheYearStartsWithTheRains() =>
        Assert.Equal(new SeasonDates(Season.Spring, new DateOnly(2026, 11, 1), new DateOnly(2027, 2, 1)), Tropics.On(new DateOnly(2027, 1, 15)));

    [Theory]
    [InlineData(new[] { 200, 200, 10, 10, 10, 10, 10, 10, 10, 10, 10, 200 }, 12)] // over the turn of the year
    [InlineData(new[] { 10, 10, 200, 150, 10, 10, 10, 10, 10, 300, 200, 10 }, 10)] // two rains: the larger one
    [InlineData(new[] { 10, 200, 10, 10, 10, 10, 10, 200, 10, 10, 10, 10 }, 2)] // two alike: the first
    [InlineData(new[] { 80, 80, 80, 80, 80, 80, 80, 80, 80, 80, 80, 80 }, 3)] // none: as elsewhere
    public void TheRainsStartWithTheFirstWetMonth(int[] rain, int springMonth)
    {
        var climate = new Climate([.. rain.Select(amount => new ClimateMonth(30, 24, amount, 10))]);
        var spring = SeedCalendar.For(Places.Singapore.Place, climate).On(new DateOnly(2027, springMonth, 20));
        Assert.Equal((Season.Spring, new DateOnly(2027, springMonth, 1)), (spring.Season, spring.Start));
    }

    // D8: every season comes back a year later, and one is always on.
    [Fact]
    public void EverySeasonComesBackAYearLater()
    {
        foreach (var calendar in new[] { North, South, Tropics })
        {
            var season = calendar.On(new DateOnly(2027, 1, 1));
            for (var i = 0; i < 12; i++)
            {
                var next = calendar.On(season.End);
                Assert.Equal(((int)season.Season + 1) % 4, (int)next.Season);
                Assert.Equal(season.End, next.Start);
                Assert.InRange(next.End.DayNumber - next.Start.DayNumber, 89, 92);
                Assert.Equal((next.Season, next.Start.AddYears(1)), (calendar.On(next.Start.AddYears(1)).Season, calendar.On(next.Start.AddYears(1)).Start));
                season = next;
            }
        }
    }
}
