using VirtualArboretum.Plant.Core;
using VirtualArboretum.Tests.Shared;

namespace VirtualArboretum.Environment.Fixed.Tests;

public class FixedEnvironmentTests : EnvironmentContractTests
{
    private static readonly DateTimeOffset Midnight = new(2027, 3, 14, 0, 0, 0, TimeSpan.Zero);

    protected override IEnvironment CreateEnvironment() => new FixedEnvironment();

    [Theory]
    [InlineData(5, false)]
    [InlineData(6, true)]
    [InlineData(17, true)]
    [InlineData(18, false)]
    public void DaylightRunsFromSixUpToEighteen(int hour, bool isDaylight)
    {
        var snapshot = new FixedEnvironment().Sample(Midnight.AddHours(hour));

        Assert.Equal(isDaylight, snapshot.IsDaylight);
        Assert.Equal(isDaylight, snapshot.GrowthPermitted);
    }

    [Fact]
    public void ADayHasTwelveGrowthSteps()
    {
        var environment = new FixedEnvironment();

        Assert.Equal(12, Enumerable.Range(0, 24).Count(hour => environment.Sample(Midnight.AddHours(hour)).GrowthPermitted));
    }

    [Theory]
    [InlineData(6, 90)]
    [InlineData(7, 105)]
    [InlineData(12, 180)]
    [InlineData(17, 255)]
    public void SunMovesFifteenDegreesAnHourFromTheEast(int hour, double azimuth) =>
        Assert.Equal(azimuth, new FixedEnvironment().Sample(Midnight.AddHours(hour)).SunAzimuthDegrees);

    [Fact]
    public void StandardConditionsMatchTheSpec()
    {
        var snapshot = new FixedEnvironment().Sample(Midnight);

        Assert.Equal(1.0, snapshot.Evaporation);
        Assert.Equal(0.3, snapshot.SoilNutrients);
        Assert.True(snapshot.InFloweringSeason);
    }

    [Fact]
    public void ReferenceNewMoonIsPhaseZero() =>
        Assert.Equal(0, new FixedEnvironment().Sample(new DateTimeOffset(2000, 1, 6, 18, 14, 0, TimeSpan.Zero)).MoonPhase);

    // Real full moons. The average cycle may drift, but must stay well inside the full-moon window (0.10, ADR 0020).
    [Theory]
    [InlineData("2024-01-25T17:54:00Z")]
    [InlineData("2024-10-17T11:26:00Z")]
    [InlineData("2025-03-14T06:55:00Z")]
    [InlineData("2025-11-05T13:19:00Z")]
    public void RealFullMoonsAreNearlyFull(string fullMoon)
    {
        var time = DateTimeOffset.Parse(fullMoon, System.Globalization.CultureInfo.InvariantCulture);

        Assert.InRange(new FixedEnvironment().Sample(time).MoonPhase, 0.48, 0.52);
    }

    [Fact]
    public void TimesBeforeTheReferenceMoonAreAnswered() =>
        Assert.InRange(new FixedEnvironment().Sample(new DateTimeOffset(1999, 12, 22, 17, 31, 0, TimeSpan.Zero)).MoonPhase, 0.45, 0.55);

    // Standard time, summer time, and the days the clocks change.
    [Theory]
    [InlineData("2027-01-10", -8)]
    [InlineData("2027-07-10", -7)]
    [InlineData("2027-03-14", -7)]
    [InlineData("2027-11-07", -8)]
    public void TheDayFollowsTheTimeZone(string date, int offsetHours)
    {
        var environment = new FixedEnvironment(new FixedEnvironmentSettings { TimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Los_Angeles") });
        var six = new DateTimeOffset(DateTime.Parse($"{date}T06:00", System.Globalization.CultureInfo.InvariantCulture), TimeSpan.FromHours(offsetHours)).ToUniversalTime();

        Assert.False(environment.Sample(six.AddHours(-1)).IsDaylight);
        Assert.Equal(12, Enumerable.Range(0, 18).TakeWhile(hour => environment.Sample(six.AddHours(hour)).GrowthPermitted).Count());
        Assert.Equal(90, environment.Sample(six).SunAzimuthDegrees);
    }

    [Fact]
    public void TestsCanChangeTheConditions()
    {
        var drought = new FixedEnvironment(new FixedEnvironmentSettings { Evaporation = 2 });
        var night = new FixedEnvironment(new FixedEnvironmentSettings { DaylightStart = TimeSpan.Zero, DaylightEnd = TimeSpan.Zero });

        Assert.Equal(2, drought.Sample(Midnight).Evaporation);
        Assert.All(Enumerable.Range(0, 24), hour => Assert.False(night.Sample(Midnight.AddHours(hour)).GrowthPermitted));
    }

    [Theory]
    [InlineData(18, 6)]
    [InlineData(-1, 6)]
    [InlineData(6, 25)]
    public void ImpossibleDaylightIsRefused(int start, int end)
    {
        var settings = new FixedEnvironmentSettings { DaylightStart = TimeSpan.FromHours(start), DaylightEnd = TimeSpan.FromHours(end) };

        Assert.Throws<ArgumentException>("settings", () => new FixedEnvironment(settings));
    }
}
