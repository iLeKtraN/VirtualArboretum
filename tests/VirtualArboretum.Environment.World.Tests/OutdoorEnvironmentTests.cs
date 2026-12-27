using VirtualArboretum.Plant.Core;
using VirtualArboretum.Tests.Shared;

namespace VirtualArboretum.Environment.World.Tests;

/// <summary>Outdoors keeps the port's promises where it is cold, and where the sun hardly sets or rises.</summary>
public class OutdoorEnvironmentTests : EnvironmentContractTests
{
    private static readonly DateTimeOffset Noon = new(2027, 7, 1, 11, 0, 0, TimeSpan.Zero);

    protected override IEnvironment CreateEnvironment() => Places.Oslo.Outdoors();

    [Theory]
    [InlineData(20, true, false)]
    [InlineData(5, true, false)]
    [InlineData(4.9, false, false)]
    [InlineData(0, false, false)]
    [InlineData(-0.1, false, true)]
    public void PlantsGrowFromFiveDegreesAndFreezeBelowZero(double temperature, bool grows, bool freezes)
    {
        var snapshot = Outdoors(Noon, new WeatherHour((decimal)temperature, 1.5m, 0)).Sample(Noon.AddMinutes(20));

        Assert.True(snapshot.IsDaylight);
        Assert.Equal(grows, snapshot.GrowthPermitted);
        Assert.Equal(freezes, snapshot.IsFreezing);
        Assert.Equal(freezes ? 0 : 1.5, snapshot.RainMillimetres);
    }

    [Fact]
    public void NothingGrowsAtNight()
    {
        var snapshot = Outdoors(Noon.AddHours(12), new WeatherHour(20, 0, 0)).Sample(Noon.AddHours(12));
        Assert.False(snapshot.IsDaylight);
        Assert.False(snapshot.GrowthPermitted);
    }

    // R11: half is fixed, and a day that evaporates 4 mm dries as the greenhouse does.
    [Theory]
    [InlineData(0, 0.5)]
    [InlineData(4, 1)]
    [InlineData(12, 2)]
    [InlineData(100, 5)]
    public void HalfOfDryingFollowsTheWeather(int millimetresInADay, double evaporation) =>
        Assert.Equal(evaporation, Outdoors(Noon, new WeatherHour(20, 0, millimetresInADay / 24m)).Sample(Noon).Evaporation, 4);

    [Fact]
    public void SeedsSproutInTheGrowingSeason()
    {
        var oslo = Places.Oslo.Outdoors();
        Assert.False(oslo.Sample(Noon.AddMonths(-3)).SeedsMaySprout);
        Assert.True(oslo.Sample(Noon).SeedsMaySprout);

        var start = Places.Oslo.Climate.NextGrowingSeason(new DateOnly(2027, 1, 10), 10);
        Assert.InRange(start!.Value, new DateOnly(2027, 5, 1), new DateOnly(2027, 5, 20));
        Assert.Equal(new DateOnly(2027, 1, 10), Places.Singapore.Climate.NextGrowingSeason(new DateOnly(2027, 1, 10), 10));
        Assert.Null(new Climate([.. Enumerable.Repeat(new ClimateMonth(5, 0, 10, 3), 12)]).NextGrowingSeason(new DateOnly(2027, 1, 10), 10));
    }

    // ADR 0037: the ten whole days before this one, by the sun there. Oslo's days start less than an hour before UTC's.
    [Fact]
    public void TheTemperatureOfTheLastTenDaysIsTheirMean()
    {
        var known = Enumerable.Range(-12 * 24, 13 * 24).Select(hour => Noon.AddHours(hour))
            .ToDictionary(hour => hour, hour => new WeatherHour(hour.Hour < 12 ? 4 : 10, 0, 0));
        Assert.Equal(7, Places.Oslo.Outdoors(known).Sample(Noon).TenDayTemperature);

        known[Noon.AddHours(-2)] = new WeatherHour(40, 0, 0); // today doesn't count yet
        known[Noon.AddDays(-11)] = new WeatherHour(40, 0, 0); // and that is too long ago
        Assert.Equal(7, Places.Oslo.Outdoors(known).Sample(Noon).TenDayTemperature);

        known[Noon.AddDays(-10)] = new WeatherHour(28, 0, 0); // 24 more in one of 240 hours
        Assert.Equal(7.1, Places.Oslo.Outdoors(known).Sample(Noon).TenDayTemperature);
    }

    [Fact]
    public void AMovedPlantHasTheWorldOfItsSpotThen()
    {
        var (first, second) = (Outdoors(Noon, new WeatherHour(20, 0, 0)), Places.Singapore.Outdoors());
        var moving = new MovingEnvironment([(Noon.AddDays(-5), first), (Noon.AddHours(1), second)]);

        Assert.Equal(first.Sample(Noon.AddDays(-9)), moving.Sample(Noon.AddDays(-9)));
        Assert.Equal(first.Sample(Noon.AddMinutes(59)), moving.Sample(Noon.AddMinutes(59)));
        Assert.Equal(second.Sample(Noon.AddHours(1)), moving.Sample(Noon.AddHours(1)));
        Assert.Throws<ArgumentException>(() => new MovingEnvironment([]));
        Assert.Throws<ArgumentException>(() => new MovingEnvironment([(Noon, first), (Noon, second)]));
    }

    private static OutdoorEnvironment Outdoors(DateTimeOffset hour, WeatherHour weather) => Places.Oslo.Outdoors(new() { [hour] = weather });
}
