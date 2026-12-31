namespace VirtualArboretum.Environment.Fixed;

/// <summary>
/// Settings of the fixed environment. The defaults are the standard environment (SPEC §5). Changing a default
/// changes how plants live, so treat it as a rules change (ADR 0019, Decision 4).
/// </summary>
public sealed record FixedEnvironmentSettings
{
    /// <summary>Where the times of day below are read (ADR 0024, Decision 7). UTC unless the host sets it.</summary>
    public TimeZoneInfo TimeZone { get; init; } = TimeZoneInfo.Utc;

    /// <summary>Time of day at which daylight starts. Equal to <see cref="DaylightEnd"/> for permanent night.</summary>
    public TimeSpan DaylightStart { get; init; } = TimeSpan.FromHours(6);

    /// <summary>Time of day at which night starts, up to 24 hours.</summary>
    public TimeSpan DaylightEnd { get; init; } = TimeSpan.FromHours(18);

    /// <summary>Multiplier on the drying rate; 1.0 is normal.</summary>
    public double Evaporation { get; init; } = 1.0;

    /// <summary>Richness of the ground. The standard 0.3 is poor soil, so sticky-trap leaves have a purpose.</summary>
    public double SoilNutrients { get; init; } = 0.3;

    /// <summary>The height in cm to which a plant can grow, or null for no ceiling.</summary>
    public double? HeadroomCentimetres { get; init; }

    /// <summary>Whether a mature perennial may start a flowering cycle.</summary>
    public bool InFloweringSeason { get; init; } = true;
}
