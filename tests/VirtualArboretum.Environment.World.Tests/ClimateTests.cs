namespace VirtualArboretum.Environment.World.Tests;

public class ClimateTests
{
    private const int Years = 40;

    [Fact]
    public void AveragesTenYearsOfDays()
    {
        var climate = Climate.FromDays(Days(2015, 10).Select(date =>
            new MeasuredDay(date, date.Month + 10, date.Month, date.Day <= 4 ? 5 : date.Day == 5 ? 0.9 : 0)));

        Assert.Equal(new ClimateMonth(11, 1, 20.9m, 4), climate.Months[0]);
        Assert.Equal(new ClimateMonth(12, 2, 20.9m, 4), climate.Months[1]);
        Assert.Throws<FormatException>(() => Climate.FromDays(Days(2015, 1).Select(date => new MeasuredDay(date, 1, 0, 0))));
    }

    // R18: made-up weather is as warm and as wet as is usual there, but never steady.
    [Theory]
    [InlineData("Seattle")]
    [InlineData("Oslo")]
    [InlineData("Phoenix")]
    [InlineData("Singapore")]
    public void MadeUpWeatherAveragesToTheClimate(string name)
    {
        var (place, climate) = name switch { "Seattle" => Places.Seattle, "Oslo" => Places.Oslo, "Phoenix" => Places.Phoenix, _ => Places.Singapore };
        var weather = new MadeUpWeather(place, climate);
        var days = Days(2027, Years).Select(date => Measure(weather, place, date)).ToList();
        var made = Climate.FromDays(days);

        for (var month = 0; month < 12; month++)
        {
            var (usual, got) = (climate.Months[month], made.Months[month]);
            Assert.InRange(got.DayTemperature - usual.DayTemperature, -1.6m, 1.6m);
            Assert.InRange(got.NightTemperature - usual.NightTemperature, -1.6m, 1.6m);
            Assert.InRange(got.WetDays - usual.WetDays, -2.2m, 2.2m);
            Assert.InRange(got.RainMillimetres - usual.RainMillimetres, -15 - (usual.RainMillimetres * 0.25m), 15 + (usual.RainMillimetres * 0.25m));
        }

        var warmth = days.Select(day => (day.Highest + day.Lowest) / 2 - Usual(climate, day.Date)).ToList();
        Assert.InRange(Math.Sqrt(warmth.Average(value => value * value)), 2, 4);
        Assert.InRange(Likeness(warmth), 0.6, 0.9);
        Assert.InRange(Likeness([.. days.Select(day => day.RainMillimetres >= 1 ? 1.0 : 0)]), 0.15, 0.6);
    }

    [Fact]
    public void ADayDriesAsMuchAsItsSunAndWarmthAllow()
    {
        Assert.InRange(PerDay(Places.Phoenix, 7), 6, 9.5);
        Assert.InRange(PerDay(Places.Singapore, 7), 3, 5);
        Assert.InRange(PerDay(Places.Seattle, 12), 0.2, 1);

        static double PerDay((Hexagon Place, Climate Climate) where, int month)
        {
            var weather = new MadeUpWeather(where.Place, where.Climate);
            var start = new DateTimeOffset(2027, month, 1, 0, 0, 0, TimeSpan.Zero);
            return Enumerable.Range(0, 24 * 28).Sum(hour => (double)weather.At(start.AddHours(hour)).DryingMillimetres) / 28;
        }
    }

    [Theory]
    [InlineData("8428d55ffffffff", true)]
    [InlineData("8428D55FFFFFFFF", false)] // one way of writing it only
    [InlineData("8528d55bfffffff", false)] // size 5
    [InlineData("8428d55fffffffe", false)]
    [InlineData("ffffffffffffffff", false)]
    [InlineData("47.65,-122.2525", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void OnlyTheNumberOfAHexagonOfTheRightSizeIsAPlace(string? code, bool isPlace) =>
        Assert.Equal(isPlace, Hexagon.TryParse(code, out _));

    // The page finds hexagons with h3-js; both must mean the same place.
    [Theory]
    [InlineData("8428d55ffffffff", 47.651740, -122.252501)]
    [InlineData("84be0e3ffffffff", -33.741069, 151.285767)]
    [InlineData("846520dffffffff", 1.235159, 103.654350)]
    public void TheMiddleIsWhereThePageFindsIt(string code, double latitude, double longitude)
    {
        var place = Hexagon.Parse(code);
        Assert.Equal(latitude, place.Latitude, tolerance: 0.00001);
        Assert.Equal(longitude, place.Longitude, tolerance: 0.00001);
        Assert.Equal(code, $"{place}"); // nothing prints the middle
    }

    // ADR 0037, Decision 3: the usual days, which the page shows. Within nine days, because the climates here are rough.
    [Theory]
    [InlineData("Seattle", "2027-11-14", "2028-04-19")]
    [InlineData("Oslo", "2027-10-11", "2028-05-21")]
    public void ItIsUsuallyColdFromAutumnToSpring(string name, string sleeps, string wakes)
    {
        var climate = (name == "Oslo" ? Places.Oslo : Places.Seattle).Climate;
        var usual = climate.UsualRest(new DateOnly(2027, 7, 1), 7, 10)!.Value;
        Assert.InRange(usual.Sleeps.DayNumber - DateOnly.Parse(sleeps, System.Globalization.CultureInfo.InvariantCulture).DayNumber, -9, 9);
        Assert.InRange(usual.Wakes!.Value.DayNumber - DateOnly.Parse(wakes, System.Globalization.CultureInfo.InvariantCulture).DayNumber, -9, 9);

        // Always the next of each.
        Assert.Equal((usual.Sleeps.AddYears(1), usual.Wakes), climate.UsualRest(new DateOnly(2027, 12, 24), 7, 10));
        Assert.Null(climate.UsualRest(new DateOnly(2027, 7, 1), 7, 40)!.Value.Wakes);
        Assert.Null(Places.Singapore.Climate.UsualRest(new DateOnly(2027, 7, 1), 7, 10));
    }

    private static IEnumerable<DateOnly> Days(int year, int years) =>
        Enumerable.Range(0, new DateOnly(year + years, 1, 1).DayNumber - new DateOnly(year, 1, 1).DayNumber).Select(new DateOnly(year, 1, 1).AddDays);

    private static MeasuredDay Measure(MadeUpWeather weather, Hexagon place, DateOnly date)
    {
        var midnight = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).AddHours(-Math.Round(place.Longitude / 15));
        var hours = Enumerable.Range(0, 24).Select(hour => weather.At(midnight.AddHours(hour))).ToList();
        return new MeasuredDay(date, (double)hours.Max(hour => hour.Temperature), (double)hours.Min(hour => hour.Temperature), (double)hours.Sum(hour => hour.RainMillimetres));
    }

    private static double Usual(Climate climate, DateOnly date)
    {
        var usual = climate.On(date);
        return (usual.High + usual.Low) / 2;
    }

    // How much each day is like the one before: 0 for not at all, 1 for the same.
    private static double Likeness(List<double> values)
    {
        var mean = values.Average();
        return values.Zip(values.Skip(1), (a, b) => (a - mean) * (b - mean)).Sum() / values.Sum(value => (value - mean) * (value - mean));
    }
}
