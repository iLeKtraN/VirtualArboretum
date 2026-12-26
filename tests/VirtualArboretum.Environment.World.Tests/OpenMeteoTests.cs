using System.Net;
using System.Web;
using VirtualArboretum.Tests.Shared;

namespace VirtualArboretum.Environment.World.Tests;

public class OpenMeteoTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 26, 9, 30, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Midnight = new(2026, 12, 26, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task AsksForEveryPlaceAtOnce()
    {
        using var service = new StandInWeather(() => Now);
        using var weather = new OpenMeteo(service);
        var places = await weather.AskAsync([Places.Seattle.Place, Places.Oslo.Place], pastDays: 2, TestContext.Current.CancellationToken);

        Assert.Equal(2, places.Count);
        Assert.All(places, hours =>
        {
            Assert.Equal((18 * 24) - 1, hours.Count); // the last one's rain isn't known
            Assert.Equal((Midnight.AddDays(-2), Midnight.AddDays(16).AddHours(-2)), (hours.Keys.Min(), hours.Keys.Max()));
            Assert.Equal(new WeatherHour(8.4m, 0, 0.1m), hours[Midnight]);
        });

        var address = Assert.Single(service.Asked);
        var query = HttpUtility.ParseQueryString(address.Query);
        Assert.Equal("https://api.open-meteo.com/v1/forecast", address.GetLeftPart(UriPartial.Path));
        Assert.Equal(("47.65,60.04", "2", "16"), (query["latitude"], query["past_days"], query["forecast_days"]));
        Assert.Matches(@"^-?\d+\.\d\d,-?\d+\.\d\d$", query["longitude"]);
    }

    [Fact]
    public void RainAndDryingAreThoseOfTheHourThatFollows()
    {
        var hours = Assert.Single(OpenMeteo.Read(Answer(temperatures: "[1.04, 2, null, 4, 5]", rain: "[9, 0.12, 0.3, 0.4, 0]", drying: "[9, -0.02, 0.05, null, 0.1]")));
        Assert.Equal(new WeatherHour(1.0m, 0.12m, 0), hours[Midnight]);
        Assert.Equal(new WeatherHour(2, 0.3m, 0.05m), hours[Midnight.AddHours(1)]);
        Assert.Equal(new WeatherHour(4, 0, 0.1m), hours[Midnight.AddHours(3)]);
        Assert.Equal(3, hours.Count); // no temperature at 2 o'clock, and nothing after the last hour
    }

    [Theory]
    [InlineData("<html>Busy</html>")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("null")]
    public async Task AnythingElseIsNoWeatherAndNeverNamesThePlace(string body)
    {
        foreach (var status in new HttpStatusCode?[] { HttpStatusCode.OK, HttpStatusCode.TooManyRequests, HttpStatusCode.Redirect, null })
        {
            using var service = new Fixed(status, body);
            using var weather = new OpenMeteo(service);
            var problem = await Assert.ThrowsAsync<WeatherUnavailableException>(
                () => weather.AskAsync([Places.Seattle.Place], 1, TestContext.Current.CancellationToken));
            Assert.DoesNotContain("47.65", problem.ToString(), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void ImpossibleWeatherIsRefused()
    {
        Assert.All(
            [Answer(temperatures: "[99, 1]"), Answer(rain: "[0, -1]"), Answer(rain: "[0, 700]"), Answer(rain: "[0]"), Answer(unit: "°F"), Answer(step: 1800)],
            answer => Assert.Throws<FormatException>(() => OpenMeteo.Read(answer)));
        Assert.Single(Assert.Single(OpenMeteo.Read(Answer())));
    }

    // Two hours unless it says otherwise.
    private static string Answer(string temperatures = "[8, 9]", string rain = "[0, 0]", string? drying = null, string unit = "°C", int step = 3600)
    {
        var count = temperatures.Count(letter => letter == ',') + 1;
        var times = string.Join(',', Enumerable.Range(0, count).Select(hour => Midnight.ToUnixTimeSeconds() + (hour * step)));
        return $$$"""
            {"hourly_units":{"temperature_2m":"{{{unit}}}","precipitation":"mm","et0_fao_evapotranspiration":"mm"},
             "hourly":{"time":[{{{times}}}],"temperature_2m":{{{temperatures}}},"precipitation":{{{rain}}},"et0_fao_evapotranspiration":{{{drying ?? "[0, 0]"}}} }}
            """;
    }

    private sealed class Fixed(HttpStatusCode? status, string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status ?? throw new HttpRequestException("latitude=47.65")) { Content = new StringContent(body) });
    }
}
