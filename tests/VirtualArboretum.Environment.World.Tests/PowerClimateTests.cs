using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Web;

namespace VirtualArboretum.Environment.World.Tests;

public class PowerClimateTests
{
    private static readonly Hexagon Seattle = Places.Seattle.Place;

    [Fact]
    public async Task AsksOnceForTenWholeYearsAtTheMiddle()
    {
        using var service = new StandIn(_ => (HttpStatusCode.OK, Answer(2016, 10)));
        using var power = new PowerClimate(service);
        var climate = await power.AskAsync(Seattle, new DateOnly(2026, 12, 26), TestContext.Current.CancellationToken);

        Assert.Equal(new ClimateMonth(20, 10, 62, 31), climate.Months[0]); // 2 mm a day, but for the days left out
        var address = Assert.Single(service.Asked);
        var query = HttpUtility.ParseQueryString(address.Query);
        Assert.Equal("https://power.larc.nasa.gov/api/temporal/daily/point", address.GetLeftPart(UriPartial.Path));
        Assert.Equal(("47.65", "-122.25", "20160101", "20251231", "JSON"), (query["latitude"], query["longitude"], query["start"], query["end"], query["format"]));
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "<html>Busy</html>")]
    [InlineData(HttpStatusCode.OK, "{}")]
    [InlineData(HttpStatusCode.OK, "[]")]
    [InlineData(HttpStatusCode.Redirect, "")]
    [InlineData(HttpStatusCode.TooManyRequests, "")]
    [InlineData(HttpStatusCode.InternalServerError, "")]
    [InlineData(null, "")]
    public async Task AnythingElseIsNoClimateAndNeverNamesThePlace(HttpStatusCode? status, string body)
    {
        using var service = new StandIn(_ => (status ?? throw new HttpRequestException("latitude=47.65"), body));
        using var power = new PowerClimate(service);
        var problem = await Assert.ThrowsAsync<ClimateUnavailableException>(() => power.AskAsync(Seattle, new DateOnly(2026, 12, 26), TestContext.Current.CancellationToken));
        Assert.DoesNotContain("47", problem.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(20, 10, 2, 1)] // too few years
    [InlineData(68, 50, 2, 10)] // Fahrenheit
    [InlineData(10, 20, 2, 10)]
    [InlineData(20, 10, -5, 10)]
    public void ImpossibleWeatherIsRefused(double highest, double lowest, double rain, int years) =>
        Assert.Throws<FormatException>(() => PowerClimate.Read(Answer(2016, years, highest, lowest, rain)));

    // The form of the service's own answers, with -999 for a missing value.
    private static string Answer(int year, int years, double highest = 20, double lowest = 10, double rain = 2)
    {
        var start = new DateOnly(year, 1, 1);
        var days = Enumerable.Range(0, start.AddYears(years).DayNumber - start.DayNumber)
            .Select(day => start.AddDays(day).ToString("yyyyMMdd", CultureInfo.InvariantCulture)).ToList();
        return JsonSerializer.Serialize(new
        {
            type = "Feature",
            geometry = new { type = "Point", coordinates = new[] { 0, 0, 0 } },
            properties = new { parameter = new { T2M_MAX = Values(highest, -1), T2M_MIN = Values(lowest, -1), PRECTOTCORR = Values(rain, 45) } },
            header = new { title = "NASA/POWER", fill_value = -999.0 },
        });

        Dictionary<string, double> Values(double value, int missing) => days.Select((day, index) => (day, index)).ToDictionary(item => item.day, item => item.index == missing ? -999 : value);
    }

    private sealed class StandIn(Func<HttpRequestMessage, (HttpStatusCode Status, string Body)> answer) : HttpMessageHandler
    {
        public List<Uri> Asked { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Asked.Add(request.RequestUri!);
            var (status, body) = answer(request);
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }
}
