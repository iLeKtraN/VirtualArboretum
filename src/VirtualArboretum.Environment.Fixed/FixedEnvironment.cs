using VirtualArboretum.Plant.Core;

namespace VirtualArboretum.Environment.Fixed;

/// <summary>
/// The Phase 1 environment (SPEC §5): the same day every day, constant conditions, and a moon phase worked out
/// from the date. Growth is permitted in daylight.
/// </summary>
public sealed class FixedEnvironment : IEnvironment
{
    private const double AverageLunarCycleDays = 29.530588853;
    private static readonly DateTimeOffset ReferenceNewMoon = new(2000, 1, 6, 18, 14, 0, TimeSpan.Zero);

    private readonly FixedEnvironmentSettings _settings;

    /// <summary>Creates the standard environment, or one with other settings for tests and the simulator.</summary>
    public FixedEnvironment(FixedEnvironmentSettings? settings = null)
    {
        _settings = settings ?? new FixedEnvironmentSettings();

        if (_settings.DaylightStart < TimeSpan.Zero
            || _settings.DaylightEnd < _settings.DaylightStart
            || _settings.DaylightEnd > TimeSpan.FromDays(1))
        {
            throw new ArgumentException("Daylight must start and end, in that order, within one day.", nameof(settings));
        }
    }

    /// <inheritdoc />
    public EnvironmentSnapshot Sample(DateTimeOffset worldTime)
    {
        EnvironmentPort.RequireUtc(worldTime);

        var timeOfDay = TimeZoneInfo.ConvertTime(worldTime, _settings.TimeZone).TimeOfDay;
        var isDaylight = timeOfDay >= _settings.DaylightStart && timeOfDay < _settings.DaylightEnd;

        return new EnvironmentSnapshot
        {
            GrowthPermitted = isDaylight,
            SunAzimuthDegrees = isDaylight ? SunAzimuth(timeOfDay) : null,
            MoonPhase = MoonPhase(worldTime),
            Evaporation = Round(_settings.Evaporation),
            SoilNutrients = Round(_settings.SoilNutrients),
            InFloweringSeason = _settings.InFloweringSeason,
            HeadroomCentimetres = _settings.HeadroomCentimetres,
        };
    }

    // From east (90) at the start of daylight to west (270) at its end: 15 degrees an hour over 12 hours.
    private double SunAzimuth(TimeSpan timeOfDay)
    {
        var shareOfDay = (timeOfDay - _settings.DaylightStart) / (_settings.DaylightEnd - _settings.DaylightStart);
        return Round(90 + (180 * shareOfDay));
    }

    /// <summary>The moon's phase, 0 up to 1. It follows the average cycle, so it can be some hours off the moon in the sky (ADR 0019).</summary>
    public static double MoonPhase(DateTimeOffset worldTime)
    {
        var cycles = (worldTime - ReferenceNewMoon).TotalDays / AverageLunarCycleDays;
        var phase = Round(cycles - Math.Floor(cycles));
        return phase < 1 ? phase : 0; // rounding can reach 1, which is the next new moon
    }

    private static double Round(double value) => Math.Round(value, EnvironmentPort.Decimals);
}
