using System.Collections.Concurrent;
using VirtualArboretum.Plant.Core;

namespace VirtualArboretum.Environment.World;

/// <summary>
/// Weather worked out from what is usual in a hexagon, for hours without real weather (R18). It has warm and cold spells
/// and wet and dry ones. The same hour always gives the same weather, whatever was asked before.
/// </summary>
/// <remarks>
/// Each day is drawn from the noise of that day and the days before it, so no chain of days needs to be walked from a
/// beginning. Hours that have passed are kept in the database, so a change here changes no plant's past.
/// </remarks>
public sealed class MadeUpWeather
{
    // From trying five cities (ADR 0029): how long a warm spell lasts, and how far from the usual it goes.
    private const double WarmthCarriesOver = 0.75;
    private const double WarmthSpread = 3; // °C, as a standard deviation
    private const double WetCarriesOver = 0.5;
    private const int DaysOfMemory = 16;

    private const int ColdestHour = 5;
    private const int WarmestHour = 15;

    private readonly Climate _climate;
    private readonly Hexagon _place;
    private readonly RandomSource _random;
    private readonly ConcurrentDictionary<DateOnly, Day> _days = [];

    /// <param name="place">The hexagon.</param>
    /// <param name="climate">What is usual there.</param>
    public MadeUpWeather(Hexagon place, Climate climate)
    {
        ArgumentNullException.ThrowIfNull(place);
        ArgumentNullException.ThrowIfNull(climate);
        (_place, _climate, _random) = (place, climate, new RandomSource(place.Seed));
    }

    /// <summary>The weather in the hour that starts then.</summary>
    /// <param name="hour">A step boundary.</param>
    public WeatherHour At(DateTimeOffset hour)
    {
        var local = LocalTime(_place, hour);
        var today = GetDay(DateOnly.FromDateTime(local));
        var time = local.TimeOfDay.TotalHours;
        var slot = local.Hour;

        var isRaining = slot >= today.RainFrom && slot < today.RainFrom + today.RainHours;
        return new WeatherHour(
            Math.Round((decimal)Temperature(today, time), 1),
            isRaining ? Math.Round((decimal)(today.Rain / today.RainHours), 2) : 0,
            Math.Round((decimal)Drying(today, hour), 2));
    }

    /// <summary>The time by the sun at the middle of a hexagon. Clocks there may differ, but the days are the same length.</summary>
    internal static DateTime LocalTime(Hexagon place, DateTimeOffset time) => time.UtcDateTime.AddHours(place.Longitude / 15);

    // From one night's lowest up to the day's highest and down to the next night's, without a jump at midnight.
    private double Temperature(Day today, double time)
    {
        if (time < ColdestHour)
        {
            return Ease(GetDay(today.Date.AddDays(-1)).High, today.Low, (time + 24 - WarmestHour) / (24 + ColdestHour - WarmestHour));
        }

        return time < WarmestHour
            ? Ease(today.Low, today.High, (time - ColdestHour) / (WarmestHour - ColdestHour))
            : Ease(today.High, GetDay(today.Date.AddDays(1)).Low, (time - WarmestHour) / (24 + ColdestHour - WarmestHour));

        static double Ease(double from, double to, double share) => from + ((to - from) * (1 - Math.Cos(Math.PI * share)) / 2);
    }

    // The day's drying, shared out by how high the sun stands in the middle of the hour.
    private double Drying(Day today, DateTimeOffset hour) =>
        today.Drying > 0 && today.SunHeights > 0 ? today.Drying * SunShare(hour.AddMinutes(30)) / today.SunHeights : 0;

    private double SunShare(DateTimeOffset time) => Math.Max(0, Math.Sin(Sun.At(time, _place.Latitude, _place.Longitude).Height * Math.PI / 180));

    private Day GetDay(DateOnly date) => _days.GetOrAdd(date, MakeDay);

    private Day MakeDay(DateOnly date)
    {
        var number = date.DayNumber;
        var usual = _climate.On(date);
        var isWet = usual.ChanceOfRain > 0 && ShareBelow(Spell(number, "wet", WetCarriesOver)) < usual.ChanceOfRain;
        var warmth = Spell(number, "warmth", WarmthCarriesOver) * WarmthSpread;

        // Clouds keep a day cooler and a night warmer; the dry days make up for it.
        var narrowing = isWet ? 1 - usual.ChanceOfRain : -usual.ChanceOfRain;
        var high = usual.High + warmth - (1.5 * narrowing);
        var low = Math.Min(high - 1, usual.Low + warmth + (1.5 * narrowing));

        var rainHours = 2 + _random.NextIndex(number, "rain.hours", 7);
        var rain = isWet
            ? Climate.WetDayMillimetres + (Math.Max(0, usual.RainPerWetDay - Climate.WetDayMillimetres) * -Math.Log(1 - _random.NextUnit(number, "rain.amount")))
            : 0;

        // Hargreaves: how much evaporates, from temperatures and the sun alone (FAO 56).
        var drying = Math.Max(0, 0.0023 * (((high + low) / 2) + 17.8) * Math.Sqrt(high - low) * Sun.DailyEnergy(date, _place.Latitude)) * (isWet ? 0.6 : 1);

        var midnight = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).AddHours(-_place.Longitude / 15);
        var sunHeights = Enumerable.Range(0, 24).Sum(hour => SunShare(midnight.AddHours(hour + 0.5)));
        return new Day(date, high, low, rain, _random.NextIndex(number, "rain.from", 25 - rainHours), rainHours, drying, sunHeights);
    }

    // A number spread like a bell curve around 0, much like that of the day before.
    private double Spell(int day, string purpose, double carriesOver)
    {
        var (sum, weights, weight) = (0.0, 0.0, 1.0);
        for (var ago = 0; ago < DaysOfMemory; ago++)
        {
            sum += weight * Bell(day - ago, purpose);
            weights += weight * weight;
            weight *= carriesOver;
        }

        return sum / Math.Sqrt(weights);
    }

    // Box and Muller's way from two even draws to one on the bell curve.
    private double Bell(int day, string purpose) =>
        Math.Sqrt(-2 * Math.Log(1 - _random.NextUnit(day, purpose + ".1"))) * Math.Cos(2 * Math.PI * _random.NextUnit(day, purpose + ".2"));

    // The share of a bell curve below a value, to about 0.00001 (Abramowitz and Stegun 26.2.16).
    private static double ShareBelow(double value)
    {
        var t = 1 / (1 + (0.33267 * Math.Abs(value)));
        var above = Math.Exp(-value * value / 2) / Math.Sqrt(2 * Math.PI) * t * (0.4361836 + (t * (-0.1201676 + (t * 0.9372980))));
        return value >= 0 ? 1 - above : above;
    }

    private sealed record Day(
        DateOnly Date, double High, double Low, double Rain, int RainFrom, int RainHours, double Drying, double SunHeights);
}
