using System.Net;
using System.Text.Json;
using System.Web;

namespace VirtualArboretum.Tests.Shared;

/// <summary>Answers in the form of Open-Meteo: the same weather in every hour of the days asked for.</summary>
internal sealed class StandInWeather(Func<DateTimeOffset> now) : HttpMessageHandler
{
    public List<Uri> Asked { get; } = [];

    /// <summary>How often it was asked for time zones, which isn't in <see cref="Asked"/>.</summary>
    public int AskedForTimeZones { get; private set; }

    public string TimeZone { get; set; } = "America/Phoenix";

    public bool IsDown { get; set; }

    public double Temperature { get; set; } = 8.4;

    public double Rain { get; set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var query = HttpUtility.ParseQueryString(request.RequestUri!.Query);
        var isForTimeZones = query["timezone"] == "auto";
        if (isForTimeZones)
        {
            AskedForTimeZones++;
        }
        else
        {
            Asked.Add(request.RequestUri!);
        }

        if (IsDown)
        {
            throw new HttpRequestException(request.RequestUri!.ToString());
        }

        if (isForTimeZones)
        {
            return Answer(new { timezone = TimeZone });
        }

        var past = int.Parse(query["past_days"]!, System.Globalization.CultureInfo.InvariantCulture);
        var first = new DateTimeOffset(now().UtcDateTime.Date, TimeSpan.Zero).AddDays(-past);
        var hours = (past + 16) * 24;
        var place = new
        {
            hourly_units = new { time = "unixtime", temperature_2m = "°C", precipitation = "mm", et0_fao_evapotranspiration = "mm",
                cloud_cover = "%", cloud_cover_low = "%", cloud_cover_mid = "%", cloud_cover_high = "%",
                wind_speed_10m = "m/s", wind_direction_10m = "°", wind_gusts_10m = "m/s", relative_humidity_2m = "%", visibility = "m" },
            hourly = new
            {
                time = Enumerable.Range(0, hours).Select(hour => first.AddHours(hour).ToUnixTimeSeconds()),
                temperature_2m = Enumerable.Repeat(Temperature, hours),
                precipitation = Enumerable.Repeat(Rain, hours),
                et0_fao_evapotranspiration = Enumerable.Repeat(0.1, hours),
                cloud_cover = Enumerable.Repeat(70, hours),
                cloud_cover_low = Enumerable.Repeat(10, hours),
                cloud_cover_mid = Enumerable.Repeat(0, hours),
                cloud_cover_high = Enumerable.Repeat(65, hours),
                wind_speed_10m = Enumerable.Repeat(3.24, hours),
                wind_direction_10m = Enumerable.Repeat(225, hours),
                wind_gusts_10m = Enumerable.Repeat(7.5, hours),
                relative_humidity_2m = Enumerable.Repeat(58, hours),
                visibility = Enumerable.Repeat(24140, hours),
            },
        };
        return Answer(place);

        Task<HttpResponseMessage> Answer(object one)
        {
            var places = query["latitude"]!.Split(',').Length;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(places == 1 ? JsonSerializer.Serialize(one) : JsonSerializer.Serialize(Enumerable.Repeat(one, places))),
            });
        }
    }
}
