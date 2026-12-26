namespace VirtualArboretum.Environment.World;

/// <summary>Where the sun stands, by the equations of NOAA's solar calculator, good to about a minute of time.</summary>
internal static class Sun
{
    /// <summary>The height of the sun's middle at sunrise and sunset: its own radius and the bend of the light in the air.</summary>
    public const double HeightAtRise = -0.833;

    private static readonly DateTimeOffset Year2000 = new(2000, 1, 1, 12, 0, 0, TimeSpan.Zero);

    /// <summary>The sun's height above the horizon and compass direction, 0 up to 360, both in degrees.</summary>
    public static (double Height, double Azimuth) At(DateTimeOffset time, double latitude, double longitude)
    {
        var days = (time - Year2000).TotalDays;
        var century = days / 36525;

        var meanLongitude = 280.46646 + (century * (36000.76983 + (century * 0.0003032)));
        var anomaly = Radians(357.52911 + (century * (35999.05029 - (0.0001537 * century))));
        var centre = (Math.Sin(anomaly) * (1.914602 - (century * 0.004817))) + (Math.Sin(2 * anomaly) * 0.019993) + (Math.Sin(3 * anomaly) * 0.000289);
        var node = Radians(125.04 - (1934.136 * century));
        var sunLongitude = Radians(meanLongitude + centre - 0.00569 - (0.00478 * Math.Sin(node)));
        var tilt = Radians(23.439291 - (0.0130042 * century) + (0.00256 * Math.Cos(node)));

        var declination = Math.Asin(Math.Sin(tilt) * Math.Sin(sunLongitude));
        var rightAscension = Math.Atan2(Math.Cos(tilt) * Math.Sin(sunLongitude), Math.Cos(sunLongitude));

        // Sidereal time turns with the stars, so the hour angle needs no equation of time.
        var hourAngle = Radians(280.46061837 + (360.98564736629 * days) + longitude) - rightAscension;
        var north = Radians(latitude);

        var height = Math.Asin(Math.Clamp(
            (Math.Sin(north) * Math.Sin(declination)) + (Math.Cos(north) * Math.Cos(declination) * Math.Cos(hourAngle)), -1, 1));
        var azimuth = Math.Atan2(
            -Math.Cos(declination) * Math.Sin(hourAngle),
            (Math.Sin(declination) * Math.Cos(north)) - (Math.Cos(declination) * Math.Cos(hourAngle) * Math.Sin(north)));
        return (Degrees(height), (Degrees(azimuth) + 360) % 360);
    }

    /// <summary>The sunlight that reaches the top of the air on a day, as the millimetres of water it could evaporate (FAO 56).</summary>
    public static double DailyEnergy(DateOnly date, double latitude)
    {
        var angle = 2 * Math.PI * date.DayOfYear / 365;
        var distance = 1 + (0.033 * Math.Cos(angle));
        var declination = 0.409 * Math.Sin(angle - 1.39);
        var north = Radians(latitude);
        var halfDay = Math.Acos(Math.Clamp(-Math.Tan(north) * Math.Tan(declination), -1, 1));
        var megajoules = 24 * 60 / Math.PI * 0.0820 * distance
            * ((halfDay * Math.Sin(north) * Math.Sin(declination)) + (Math.Cos(north) * Math.Cos(declination) * Math.Sin(halfDay)));
        return Math.Max(0, 0.408 * megajoules);
    }

    private static double Radians(double degrees) => degrees * Math.PI / 180;

    private static double Degrees(double radians) => radians * 180 / Math.PI;
}
