using System.Runtime.CompilerServices;

namespace VirtualArboretum.Plant.Core;

/// <summary>
/// What the environment port reports for one instant (SPEC §5). An out-of-range value throws, so a bad
/// answer stops the catch-up instead of becoming part of the plant's life (ADR 0019, P5).
/// </summary>
public sealed record EnvironmentSnapshot
{
    /// <summary>The world clock's gate on the biological clock.</summary>
    public required bool GrowthPermitted { get; init; }

    /// <summary>Compass direction of the sun, 0 up to 360 (90 east, 180 south). Null at night.</summary>
    public required double? SunAzimuthDegrees
    {
        get;
        init => field = value is { } degrees ? RequireBelow(degrees, 360) : null;
    }

    /// <summary>Moon phase, 0 up to 1: 0 is new, 0.5 is full.</summary>
    public required double MoonPhase { get; init => field = RequireBelow(value, 1); }

    /// <summary>Multiplier on the drying rate, 0 to 5. 1.0 is normal.</summary>
    public required double Evaporation { get; init => field = RequireUpTo(value, 5); }

    /// <summary>Richness of the ground, 0 (barren) to 1 (rich).</summary>
    public required double SoilNutrients { get; init => field = RequireUpTo(value, 1); }

    /// <summary>Whether a mature perennial may start a flowering cycle.</summary>
    public required bool InFloweringSeason { get; init; }

    /// <summary>Millimetres of rain that fall in the hour that starts now, 0 to 500. None indoors.</summary>
    public double RainMillimetres { get; init => field = RequireUpTo(value, 500); }

    /// <summary>Whether it is cold enough to harm a plant.</summary>
    public bool IsFreezing { get; init; }

    /// <summary>
    /// The mean temperature in °C of the ten whole days before this one, -100 to 100, by which plants of several years
    /// rest and wake. Null where there is no weather.
    /// </summary>
    public double? TenDayTemperature
    {
        get;
        init => field = value is null or (>= -100 and <= 100)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(TenDayTemperature), value, "Must be from -100 to 100.");
    }

    /// <summary>The height in cm to which a plant can grow here, more than 0, or null where nothing is above it (ADR 0043).</summary>
    public double? HeadroomCentimetres
    {
        get;
        init => field = value is null or > 0
            ? value
            : throw new ArgumentOutOfRangeException(nameof(HeadroomCentimetres), value, "Must be more than 0.");
    }

    /// <summary>
    /// Food that the soil gives in the hour that starts now, 0 to 1 of a full meter. It never fills the meter above full (ADR 0044).
    /// </summary>
    public double FoodFromSoil { get; init => field = RequireUpTo(value, 1); }

    /// <summary>
    /// Water that comes from the soil around in the hour that starts now, or below 0 goes there, -1 to 1 of a full meter (ADR 0044).
    /// </summary>
    public double WaterFromNeighbours
    {
        get;
        init => field = value is >= -1 and <= 1
            ? value
            : throw new ArgumentOutOfRangeException(nameof(WaterFromNeighbours), value, "Must be from -1 to 1.");
    }

    /// <summary>Whether a plant right beside this one is stressed or worse in the hour that starts now (ADR 0044, E13).</summary>
    public bool IsNeighbourStressed { get; init; }

    /// <summary>Whether a planted seed may start its life, or rests until its season comes.</summary>
    public bool SeedsMaySprout { get; init; } = true;

    /// <summary>Day or night, worked out from the sun so the two can't disagree.</summary>
    public bool IsDaylight => SunAzimuthDegrees is not null;

    // Written as "not in range" so that NaN fails too.
    private static double RequireUpTo(double value, double maximum, [CallerMemberName] string name = "") =>
        value >= 0 && value <= maximum
            ? value
            : throw new ArgumentOutOfRangeException(name, value, $"Must be from 0 to {maximum}.");

    private static double RequireBelow(double value, double limit, [CallerMemberName] string name = "") =>
        value >= 0 && value < limit
            ? value
            : throw new ArgumentOutOfRangeException(name, value, $"Must be from 0 up to, but not including, {limit}.");
}
