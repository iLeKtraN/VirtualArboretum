namespace VirtualArboretum.Environment.World;

/// <summary>A quarter of the gardener's year.</summary>
public enum Season
{
    /// <summary>The first, which in the tropics comes with the rains.</summary>
    Spring,

    /// <summary>The second.</summary>
    Summer,

    /// <summary>The third.</summary>
    Autumn,

    /// <summary>The last.</summary>
    Winter,
}

/// <summary>A season that is on or to come.</summary>
/// <param name="Season">Which one.</param>
/// <param name="Start">Its first day.</param>
/// <param name="End">The first day of the next.</param>
public sealed record SeasonDates(Season Season, DateOnly Start, DateOnly End);

/// <summary>
/// When the seasons of the seed shelf begin at a place (docs/spec/phase-2.md, R27). Each lasts three whole months, so that one
/// of them is always on and each comes back on the same day every year.
/// </summary>
public sealed class SeedCalendar
{
    private const int SeasonMonths = 3;

    // With less between the warmest and the coldest month, rain tells the seasons apart and warmth doesn't.
    private const decimal TropicalRange = 5;

    private readonly int _springMonth;

    private SeedCalendar(int springMonth) => _springMonth = springMonth;

    /// <summary>For a place whose first month of spring is known, from 1 to 12.</summary>
    public static SeedCalendar WithSpringIn(int month)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(month, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(month, 12);
        return new SeedCalendar(month);
    }

    /// <summary>The first month of spring, from 1 to 12.</summary>
    public int SpringMonth => _springMonth;

    /// <summary>For a gardener without a place: the seasons north of the equator.</summary>
    public static SeedCalendar Usual { get; } = new(3);

    /// <summary>The seasons at a place.</summary>
    public static SeedCalendar For(Hexagon hexagon, Climate climate)
    {
        ArgumentNullException.ThrowIfNull(hexagon);
        ArgumentNullException.ThrowIfNull(climate);

        var warmth = climate.Months.Select(month => (month.DayTemperature + month.NightTemperature) / 2).ToList();
        if (warmth.Max() - warmth.Min() < TropicalRange && FirstWetMonth(climate) is { } month)
        {
            return new SeedCalendar(month);
        }

        return hexagon.Latitude < 0 ? new SeedCalendar(9) : Usual;
    }

    /// <summary>The season on a date at the place.</summary>
    public SeasonDates On(DateOnly date)
    {
        var monthsIntoYear = (date.Month - _springMonth + 12) % 12;
        var start = new DateOnly(date.Year, date.Month, 1).AddMonths(-(monthsIntoYear % SeasonMonths));
        return new SeasonDates((Season)(monthsIntoYear / SeasonMonths), start, start.AddMonths(SeasonMonths));
    }

    // A wet month has more rain than the average month. Where wet months come in more than one stretch, the one with the most rain counts.
    private static int? FirstWetMonth(Climate climate)
    {
        var rain = climate.Months.Select(month => month.RainMillimetres).ToList();
        var average = rain.Average();
        var starts = Enumerable.Range(0, 12).Where(month => rain[month] > average && rain[(month + 11) % 12] <= average).ToList();
        return starts.Count == 0 ? null : 1 + starts.MaxBy(start => // the first of equals
            Enumerable.Range(0, 12).Select(ahead => rain[(start + ahead) % 12]).TakeWhile(amount => amount > average).Sum());
    }
}
