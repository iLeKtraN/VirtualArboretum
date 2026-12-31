namespace VirtualArboretum.Environment.World;

/// <summary>
/// What the sky and air in a hexagon are like in one hour, only for the eye (ADR 0042). No plant lives by it, so it isn't
/// stored and never made up. A value the service doesn't know is null.
/// </summary>
/// <param name="CloudCover">The share of the sky that clouds cover, 0 to 1.</param>
/// <param name="CloudCoverLow">The share covered up to 3 km, by fog too.</param>
/// <param name="CloudCoverMiddle">The share covered from 3 to 8 km.</param>
/// <param name="CloudCoverHigh">The share covered above 8 km.</param>
/// <param name="WindMetresPerSecond">The wind at 10 m above the ground.</param>
/// <param name="WindFromDegrees">Where it blows from: 0 is north and 90 east. Below 360.</param>
/// <param name="GustMetresPerSecond">The strongest gust within the hour.</param>
/// <param name="Humidity">Relative humidity, 0 to 1.</param>
/// <param name="VisibilityMetres">How far one can see.</param>
public sealed record SkyHour(
    double? CloudCover, double? CloudCoverLow, double? CloudCoverMiddle, double? CloudCoverHigh,
    double? WindMetresPerSecond, double? WindFromDegrees, double? GustMetresPerSecond, double? Humidity, double? VisibilityMetres)
{
    /// <summary>An hour of which nothing is known.</summary>
    public static SkyHour Unknown { get; } = new(null, null, null, null, null, null, null, null, null);
}
