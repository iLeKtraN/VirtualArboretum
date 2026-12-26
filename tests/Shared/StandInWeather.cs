using System.Net;
using System.Text.Json;
using System.Web;

namespace VirtualArboretum.Tests.Shared;

/// <summary>Answers in the form of Open-Meteo: the same weather in every hour of the days asked for.</summary>
internal sealed class StandInWeather(Func<DateTimeOffset> now) : HttpMessageHandler
{
    public List<Uri> Asked { get; } = [];

    public bool IsDown { get; set; }

    public double Temperature { get; set; } = 8.4;

    public double Rain { get; set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Asked.Add(request.RequestUri!);
        if (IsDown)
        {
            throw new HttpRequestException(request.RequestUri!.ToString());
        }

        var query = HttpUtility.ParseQueryString(request.RequestUri!.Query);
        var past = int.Parse(query["past_days"]!, System.Globalization.CultureInfo.InvariantCulture);
        var first = new DateTimeOffset(now().UtcDateTime.Date, TimeSpan.Zero).AddDays(-past);
        var hours = (past + 16) * 24;
        var place = new
        {
            hourly_units = new { time = "unixtime", temperature_2m = "°C", precipitation = "mm", et0_fao_evapotranspiration = "mm" },
            hourly = new
            {
                time = Enumerable.Range(0, hours).Select(hour => first.AddHours(hour).ToUnixTimeSeconds()),
                temperature_2m = Enumerable.Repeat(Temperature, hours),
                precipitation = Enumerable.Repeat(Rain, hours),
                et0_fao_evapotranspiration = Enumerable.Repeat(0.1, hours),
            },
        };
        var places = query["latitude"]!.Split(',').Length;
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(places == 1 ? JsonSerializer.Serialize(place) : JsonSerializer.Serialize(Enumerable.Repeat(place, places))),
        });
    }
}
