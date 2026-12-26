using System.Globalization;

namespace VirtualArboretum.Environment.World.Tests;

public class SunTests
{
    // D5. From the libastro library (PyEphem 4), which works them out independently, for the hexagons' middles from the
    // equator to 65 degrees north.
    [Theory]
    [InlineData("846520dffffffff", "2027-01-15T23:13:11Z", "2027-01-15T11:16:22Z")]
    [InlineData("846520dffffffff", "2027-04-10T23:02:34Z", "2027-04-10T11:10:48Z")]
    [InlineData("846520dffffffff", "2027-06-21T23:01:30Z", "2027-06-21T11:12:53Z")]
    [InlineData("846520dffffffff", "2027-11-05T22:46:54Z", "2027-11-05T10:51:02Z")]
    [InlineData("847a6e5ffffffff", "2027-01-15T03:36:15Z", "2027-01-15T15:47:23Z")]
    [InlineData("847a6e5ffffffff", "2027-04-10T03:31:19Z", "2027-04-10T15:36:32Z")]
    [InlineData("847a6e5ffffffff", "2027-06-21T03:32:45Z", "2027-06-21T15:35:48Z")]
    [InlineData("847a6e5ffffffff", "2027-11-05T03:11:17Z", "2027-11-05T15:20:58Z")]
    [InlineData("8429a1dffffffff", "2027-01-15T14:58:02Z", "2027-01-15T01:04:57Z")]
    [InlineData("8429a1dffffffff", "2027-04-10T13:27:47Z", "2027-04-10T02:19:22Z")]
    [InlineData("8429a1dffffffff", "2027-06-21T12:41:05Z", "2027-06-21T03:07:10Z")]
    [InlineData("8429a1dffffffff", "2027-11-05T14:15:49Z", "2027-11-05T00:56:38Z")]
    [InlineData("84be0e3ffffffff", "2027-01-15T19:00:12Z", "2027-01-15T09:08:27Z")]
    [InlineData("84be0e3ffffffff", "2027-04-10T20:13:53Z", "2027-04-10T07:39:02Z")]
    [InlineData("84be0e3ffffffff", "2027-06-21T20:59:31Z", "2027-06-21T06:53:45Z")]
    [InlineData("84be0e3ffffffff", "2027-11-05T18:50:41Z", "2027-11-05T08:25:48Z")]
    [InlineData("8428d55ffffffff", "2027-01-15T15:52:38Z", "2027-01-15T00:43:16Z")]
    [InlineData("8428d55ffffffff", "2027-04-10T13:29:52Z", "2027-04-10T02:50:13Z")]
    [InlineData("8428d55ffffffff", "2027-06-21T12:11:03Z", "2027-06-21T04:10:25Z")]
    [InlineData("8428d55ffffffff", "2027-11-05T14:59:12Z", "2027-11-05T00:46:51Z")]
    [InlineData("8408d19ffffffff", "2027-01-15T07:57:06Z", "2027-01-15T12:58:45Z")]
    [InlineData("8408d19ffffffff", "2027-04-10T03:02:51Z", "2027-04-10T17:38:40Z")]
    [InlineData("8408d19ffffffff", "2027-06-21T23:19:40Z", "2027-06-21T21:20:42Z")]
    [InlineData("8408d19ffffffff", "2027-11-05T06:19:07Z", "2027-11-05T13:43:37Z")]
    public void SunriseAndSunsetAreWithinAMinute(string hexagon, string rise, string set)
    {
        var place = Hexagon.Parse(hexagon);
        var minute = TimeSpan.FromMinutes(1);
        var (up, down) = (Read(rise), Read(set));

        Assert.True(Height(up - minute) < Sun.HeightAtRise && Height(up + minute) > Sun.HeightAtRise);
        Assert.True(Height(down - minute) > Sun.HeightAtRise && Height(down + minute) < Sun.HeightAtRise);

        double Height(DateTimeOffset time) => Sun.At(time, place.Latitude, place.Longitude).Height;
        static DateTimeOffset Read(string time) => DateTimeOffset.Parse(time, CultureInfo.InvariantCulture);
    }

    [Theory]
    [InlineData("8428d55ffffffff", 13, 95, 125)] // Seattle in spring: 6 in the morning by the clock
    [InlineData("8428d55ffffffff", 20, 170, 200)] // about noon: in the south
    [InlineData("84be0e3ffffffff", 2, 350, 370)] // Sydney at noon: in the north
    public void TheSunStandsInTheRightDirection(string hexagon, int hour, double from, double to)
    {
        var place = Hexagon.Parse(hexagon);
        var azimuth = Sun.At(new DateTimeOffset(2027, 3, 21, hour, 0, 0, TimeSpan.Zero).AddHours(hour == 13 ? 2 : 0), place.Latitude, place.Longitude).Azimuth;
        Assert.InRange(azimuth < 100 && from > 300 ? azimuth + 360 : azimuth, from, to);
    }

    // Example 8 in FAO 56: 20 degrees south on 3 September, 32.2 MJ per square metre a day, or 13.1 mm.
    [Fact]
    public void TheSunsDailyEnergyFollowsThePublishedExample() =>
        Assert.Equal(13.1, Sun.DailyEnergy(new DateOnly(2027, 9, 3), -20), 1);
}
