namespace VirtualArboretum.Plant.Core.Tests;

public class EnvironmentSnapshotTests
{
    private static readonly EnvironmentSnapshot Valid = new()
    {
        GrowthPermitted = true,
        SunAzimuthDegrees = 180,
        MoonPhase = 0.5,
        Evaporation = 1,
        SoilNutrients = 0.3,
        InFloweringSeason = true,
    };

    [Fact]
    public void DaylightFollowsTheSun()
    {
        Assert.True(Valid.IsDaylight);
        Assert.False((Valid with { SunAzimuthDegrees = null }).IsDaylight);
    }

    [Fact]
    public void LimitsAreAccepted()
    {
        _ = Valid with { SunAzimuthDegrees = 0, MoonPhase = 0, Evaporation = 0, SoilNutrients = 0 };
        _ = Valid with { SunAzimuthDegrees = 359.999999, MoonPhase = 0.999999, Evaporation = 5, SoilNutrients = 1 };
    }

    [Theory]
    [InlineData(-0.000001)]
    [InlineData(360)]
    [InlineData(double.NaN)]
    public void SunAzimuthOutOfRangeIsRefused(double value) =>
        AssertRefused(nameof(EnvironmentSnapshot.SunAzimuthDegrees), () => Valid with { SunAzimuthDegrees = value });

    [Theory]
    [InlineData(-0.000001)]
    [InlineData(1)]
    [InlineData(double.NaN)]
    public void MoonPhaseOutOfRangeIsRefused(double value) =>
        AssertRefused(nameof(EnvironmentSnapshot.MoonPhase), () => Valid with { MoonPhase = value });

    [Theory]
    [InlineData(-0.000001)]
    [InlineData(5.000001)]
    [InlineData(double.NaN)]
    public void EvaporationOutOfRangeIsRefused(double value) =>
        AssertRefused(nameof(EnvironmentSnapshot.Evaporation), () => Valid with { Evaporation = value });

    [Theory]
    [InlineData(-0.000001)]
    [InlineData(1.000001)]
    [InlineData(double.NaN)]
    public void SoilNutrientsOutOfRangeAreRefused(double value) =>
        AssertRefused(nameof(EnvironmentSnapshot.SoilNutrients), () => Valid with { SoilNutrients = value });

    [Theory]
    [InlineData(-100.1)]
    [InlineData(100.1)]
    [InlineData(double.NaN)]
    public void TenDayTemperatureOutOfRangeIsRefused(double value) =>
        AssertRefused(nameof(EnvironmentSnapshot.TenDayTemperature), () => Valid with { TenDayTemperature = value });

    private static void AssertRefused(string property, Func<EnvironmentSnapshot> create) =>
        Assert.Throws<ArgumentOutOfRangeException>(property, () => { _ = create(); });
}
