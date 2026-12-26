using VirtualArboretum.Environment.Fixed;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Rules;

namespace VirtualArboretum.Environment.World;

/// <summary>
/// Outdoors in one hexagon: the real sun, and the weather hour by hour (docs/spec/phase-2.md). Known hours come from the
/// host; any other is made up, so that every hour has an answer.
/// </summary>
public sealed class OutdoorEnvironment : IEnvironment
{
    private const double MostEvaporation = 5; // the port's own limit

    private readonly Hexagon _place;
    private readonly Climate _climate;
    private readonly OutdoorRules _rules;
    private readonly IReadOnlyDictionary<DateTimeOffset, WeatherHour> _known;
    private readonly MadeUpWeather _madeUp;

    /// <param name="place">The hexagon.</param>
    /// <param name="climate">What is usual there.</param>
    /// <param name="rules">How weather becomes what a plant feels.</param>
    /// <param name="known">The hours whose weather is known, by when they start.</param>
    public OutdoorEnvironment(Hexagon place, Climate climate, OutdoorRules rules, IReadOnlyDictionary<DateTimeOffset, WeatherHour> known)
    {
        ArgumentNullException.ThrowIfNull(place);
        ArgumentNullException.ThrowIfNull(climate);
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(known);
        (_place, _climate, _rules, _known) = (place, climate, rules, known);
        _madeUp = new MadeUpWeather(place, climate);
    }

    /// <summary>Whether an hour's weather came from the host.</summary>
    public bool IsKnown(DateTimeOffset hour) => _known.ContainsKey(hour);

    /// <summary>The date by the sun there, by which the season goes.</summary>
    public DateOnly LocalDate(DateTimeOffset worldTime) => DateOnly.FromDateTime(MadeUpWeather.LocalTime(_place, worldTime));

    /// <summary>The weather in the hour an instant falls in.</summary>
    public WeatherHour WeatherAt(DateTimeOffset worldTime)
    {
        var hour = StepGrid.AtOrBefore(worldTime);
        return _known.TryGetValue(hour, out var known) ? known : _madeUp.At(hour);
    }

    /// <inheritdoc />
    public EnvironmentSnapshot Sample(DateTimeOffset worldTime)
    {
        var weather = WeatherAt(worldTime);
        var temperature = (double)weather.Temperature;
        var isFreezing = temperature < _rules.FrostBelow;

        var (height, azimuth) = Sun.At(worldTime, _place.Latitude, _place.Longitude);
        var isDaylight = height > Sun.HeightAtRise;
        var direction = Round(azimuth);

        // Its share by the hour, as if the whole day went on like this.
        var weatherShare = (double)weather.DryingMillimetres * 24 / _rules.UsualDryingMillimetres;
        return new EnvironmentSnapshot
        {
            GrowthPermitted = isDaylight && temperature >= _rules.GrowthFrom,
            SunAzimuthDegrees = !isDaylight ? null : direction < 360 ? direction : 0,
            MoonPhase = FixedEnvironment.MoonPhase(worldTime),
            Evaporation = Round(Math.Min(MostEvaporation, _rules.FixedDryingShare + ((1 - _rules.FixedDryingShare) * weatherShare))),
            SoilNutrients = Round(new FixedEnvironmentSettings().SoilNutrients), // the same earth in both spots
            InFloweringSeason = true, // only perennials ask, which come in Phase 3
            RainMillimetres = isFreezing ? 0 : (double)weather.RainMillimetres, // snow waters nothing
            IsFreezing = isFreezing,
            SeedsMaySprout = _climate.IsGrowingSeason(LocalDate(worldTime), _rules.SeasonFrom),
        };
    }

    private static double Round(double value) => Math.Round(value, EnvironmentPort.Decimals);
}
