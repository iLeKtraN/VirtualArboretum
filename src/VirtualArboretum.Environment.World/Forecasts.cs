using System.Collections.Concurrent;

namespace VirtualArboretum.Environment.World;

/// <summary>
/// The newest real weather of each hexagon, past days and coming ones, kept in memory (R19, R20). It is only a proposal:
/// what an hour was is settled when it has passed and the host stores it.
/// </summary>
public sealed class Forecasts
{
    private readonly ConcurrentDictionary<Hexagon, Forecast> _newest = [];

    /// <summary>The newest forecast for a hexagon, or null if there is none.</summary>
    public Forecast? Find(Hexagon hexagon) => _newest.GetValueOrDefault(hexagon);

    /// <summary>Puts a new forecast in the place of the one before.</summary>
    public void Put(Hexagon hexagon, Forecast forecast) => _newest[hexagon] = forecast;
}

/// <summary>What a weather service said about one hexagon.</summary>
/// <param name="AskedAt">When it was asked.</param>
/// <param name="From">From when on it was asked for, whether or not it knew every hour.</param>
/// <param name="Weather">What it knew.</param>
public sealed record Forecast(DateTimeOffset AskedAt, DateTimeOffset From, PlaceWeather Weather);

/// <summary>The weather of one hexagon, by when each hour starts.</summary>
/// <param name="Hours">What plants live by. An hour that isn't wholly known is left out.</param>
/// <param name="Sky">What is only for the eye. An hour of which nothing is known is left out.</param>
public sealed record PlaceWeather(IReadOnlyDictionary<DateTimeOffset, WeatherHour> Hours, IReadOnlyDictionary<DateTimeOffset, SkyHour> Sky);
