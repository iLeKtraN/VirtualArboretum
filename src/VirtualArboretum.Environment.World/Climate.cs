namespace VirtualArboretum.Environment.World;

/// <summary>What is usual in one month.</summary>
/// <param name="DayTemperature">The average of each day's highest temperature, in °C.</param>
/// <param name="NightTemperature">The average of each day's lowest, in °C.</param>
/// <param name="RainMillimetres">The rain in the whole month.</param>
/// <param name="WetDays">The days with at least <see cref="Climate.WetDayMillimetres"/> of rain.</param>
public sealed record ClimateMonth(decimal DayTemperature, decimal NightTemperature, decimal RainMillimetres, decimal WetDays);

/// <summary>One day of measured weather, from which a climate is worked out.</summary>
/// <param name="Date">The day.</param>
/// <param name="Highest">Its highest temperature, in °C.</param>
/// <param name="Lowest">Its lowest, in °C.</param>
/// <param name="RainMillimetres">Its rain.</param>
public sealed record MeasuredDay(DateOnly Date, double Highest, double Lowest, double RainMillimetres);

/// <summary>What is usual in a hexagon, month by month (docs/spec/phase-2.md, Weather).</summary>
public sealed class Climate
{
    /// <summary>A day with less rain counts as dry, as weather services count it.</summary>
    public const double WetDayMillimetres = 1;

    private const double DaysInYear = 365.2425;

    // Fewer would be a wrong answer rather than a short one.
    private const int FewestDaysInMonth = 100;

    /// <param name="months">January to December.</param>
    public Climate(IReadOnlyList<ClimateMonth> months)
    {
        ArgumentNullException.ThrowIfNull(months);
        if (months.Count != 12)
        {
            throw new ArgumentException("A climate has 12 months.", nameof(months));
        }

        Months = months;
    }

    /// <summary>January to December.</summary>
    public IReadOnlyList<ClimateMonth> Months { get; }

    /// <summary>Averages some years of daily values, best ten.</summary>
    /// <exception cref="FormatException">There are too few days for a fair average.</exception>
    public static Climate FromDays(IEnumerable<MeasuredDay> days)
    {
        var byMonth = days.ToLookup(day => day.Date.Month);
        return new Climate([.. Enumerable.Range(1, 12).Select(month =>
        {
            var all = byMonth[month].ToList();
            if (all.Count < FewestDaysInMonth)
            {
                throw new FormatException($"There are only {all.Count} days of weather for month {month}.");
            }

            var monthLength = all.Count / (double)all.Select(day => day.Date.Year).Distinct().Count();
            return new ClimateMonth(
                Round(all.Average(day => day.Highest)),
                Round(all.Average(day => day.Lowest)),
                Round(all.Average(day => day.RainMillimetres) * monthLength),
                Round(all.Count(day => day.RainMillimetres >= WetDayMillimetres) / (double)all.Count * monthLength));
        })]);

        static decimal Round(double value) => Math.Round((decimal)value, 1);
    }

    /// <summary>Whether seeds sprout outdoors on a date: the growing season (R9).</summary>
    /// <param name="date">The date at the hexagon.</param>
    /// <param name="seasonFrom">The usual daily mean from which it is the season.</param>
    public bool IsGrowingSeason(DateOnly date, double seasonFrom) => On(date) is var usual && (usual.High + usual.Low) / 2 >= seasonFrom;

    /// <summary>The first day of the growing season at or after a date, or null if seeds never sprout here.</summary>
    public DateOnly? NextGrowingSeason(DateOnly from, double seasonFrom)
    {
        for (var ahead = 0; ahead <= 366; ahead++)
        {
            if (IsGrowingSeason(from.AddDays(ahead), seasonFrom))
            {
                return from.AddDays(ahead);
            }
        }

        return null;
    }

    /// <summary>What is usual on a date. Between the middles of two months it changes evenly.</summary>
    internal (double High, double Low, double RainPerWetDay, double ChanceOfRain) On(DateOnly date)
    {
        var position = (((date.DayOfYear - 0.5) / DaysInYear * 12) - 0.5 + 12) % 12;
        var first = Math.Min((int)position, 11);
        var share = position - first;
        var (now, next) = (Months[first], Months[(first + 1) % 12]);

        var wetDays = Between(now.WetDays, next.WetDays);
        return (
            Between(now.DayTemperature, next.DayTemperature),
            Between(now.NightTemperature, next.NightTemperature),
            wetDays > 0 ? Between(now.RainMillimetres, next.RainMillimetres) / wetDays : 0,
            Math.Clamp(wetDays / (DaysInYear / 12), 0, 1));

        double Between(decimal a, decimal b) => ((double)a * (1 - share)) + ((double)b * share);
    }
}
