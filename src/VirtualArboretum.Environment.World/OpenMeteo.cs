using System.Globalization;
using System.Text.Json;

namespace VirtualArboretum.Environment.World;

/// <summary>
/// Asks Open-Meteo for the weather in the middle of hexagons, all in one request (R19). It needs no key, and is free for
/// use that isn't commercial. Its data are licensed CC BY 4.0, so the page names it.
/// </summary>
public sealed class OpenMeteo : IDisposable
{
    /// <summary>The furthest it looks back.</summary>
    public const int MostPastDays = 92;

    private const int ComingDays = 16; // the furthest it looks ahead

    private readonly HttpClient _service;

    /// <param name="handler">How to reach the service. The default follows no redirect, since none is expected.</param>
    public OpenMeteo(HttpMessageHandler? handler = null) => _service = new HttpClient(handler ?? new SocketsHttpHandler { AllowAutoRedirect = false })
    {
        BaseAddress = new Uri("https://api.open-meteo.com/"),
        Timeout = TimeSpan.FromSeconds(15),
        MaxResponseContentBufferSize = 16 * 1024 * 1024,
    };

    /// <summary>The weather from some days ago to 16 days ahead.</summary>
    /// <param name="hexagons">Where. At least one.</param>
    /// <param name="pastDays">How many whole days back, by the calendar in UTC, up to <see cref="MostPastDays"/>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The hours known in each hexagon, in the order given.</returns>
    /// <exception cref="WeatherUnavailableException">There was no usable answer. It never says where.</exception>
    public async Task<IReadOnlyList<IReadOnlyDictionary<DateTimeOffset, WeatherHour>>> AskAsync(
        IReadOnlyList<Hexagon> hexagons, int pastDays, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(hexagons);

        // The exceptions below don't carry the address, so the middle of a hexagon can't end up in a log.
        var address = string.Create(CultureInfo.InvariantCulture, $"""
            v1/forecast?latitude={List(hexagon => hexagon.Latitude)}&longitude={List(hexagon => hexagon.Longitude)}&hourly=temperature_2m,precipitation,et0_fao_evapotranspiration&past_days={pastDays}&forecast_days={ComingDays}&timeformat=unixtime&timezone=GMT
            """);
        try
        {
            using var answer = await _service.GetAsync(new Uri(address, UriKind.Relative), cancellationToken);
            if (!answer.IsSuccessStatusCode)
            {
                throw new WeatherUnavailableException($"The weather service answered {(int)answer.StatusCode}.");
            }

            var places = Read(await answer.Content.ReadAsStringAsync(cancellationToken));
            return places.Count == hexagons.Count ? places : throw new FormatException("The answer is for another number of places.");
        }
        catch (Exception problem) when (problem is HttpRequestException or FormatException || (problem is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new WeatherUnavailableException($"The weather service gave no usable answer ({problem.GetType().Name}).");
        }

        string List(Func<Hexagon, double> part) =>
            string.Join(',', hexagons.Select(hexagon => part(hexagon).ToString("0.00", CultureInfo.InvariantCulture)));
    }

    /// <summary>Reads the service's answer: one place, or a list of them. An hour with a value missing is left out.</summary>
    /// <exception cref="FormatException">The answer isn't as expected.</exception>
    public static IReadOnlyList<IReadOnlyDictionary<DateTimeOffset, WeatherHour>> Read(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.ValueKind == JsonValueKind.Array
                ? [.. document.RootElement.EnumerateArray().Select(ReadPlace)]
                : [ReadPlace(document.RootElement)];
        }
        catch (Exception problem) when (problem is JsonException or KeyNotFoundException or InvalidOperationException or ArgumentOutOfRangeException or OverflowException)
        {
            throw new FormatException("This is not weather as expected.", problem);
        }
    }

    /// <inheritdoc />
    public void Dispose() => _service.Dispose();

    // A temperature is for the instant given, but rain and drying are the sums of the hour before it.
    private static Dictionary<DateTimeOffset, WeatherHour> ReadPlace(JsonElement place)
    {
        var units = place.GetProperty("hourly_units");
        if (units.GetProperty("temperature_2m").GetString() != "°C"
            || units.GetProperty("precipitation").GetString() != "mm"
            || units.GetProperty("et0_fao_evapotranspiration").GetString() != "mm")
        {
            throw new FormatException("The weather is in other units.");
        }

        var hourly = place.GetProperty("hourly");
        var times = hourly.GetProperty("time").EnumerateArray().Select(time => DateTimeOffset.FromUnixTimeSeconds(time.GetInt64())).ToList();
        var (temperatures, rain, drying) = (Values("temperature_2m"), Values("precipitation"), Values("et0_fao_evapotranspiration"));

        var hours = new Dictionary<DateTimeOffset, WeatherHour>();
        for (var index = 0; index + 1 < times.Count; index++)
        {
            if (times[index + 1] - times[index] != TimeSpan.FromHours(1) || times[index].Minute != 0)
            {
                throw new FormatException("The weather is not by the hour.");
            }

            if (temperatures[index] is { } warmth && rain[index + 1] is { } fell && drying[index + 1] is { } dried)
            {
                hours.Add(times[index], warmth is > -100 and < 60 && fell is >= 0 and < 500 && dried is > -5 and < 5
                    ? new WeatherHour(Math.Round(warmth, 1), Math.Round(fell, 2), Math.Round(Math.Max(0, dried), 2)) // dew counts as no drying
                    : throw new FormatException("Nothing on earth is outside these."));
            }
        }

        return hours;

        List<decimal?> Values(string name)
        {
            List<decimal?> values = [.. hourly.GetProperty(name).EnumerateArray().Select(value => value.ValueKind == JsonValueKind.Null ? (decimal?)null : value.GetDecimal())];
            return values.Count == times.Count ? values : throw new FormatException("Some hours are missing.");
        }
    }
}

/// <summary>The weather service gave no answer that can be used.</summary>
public sealed class WeatherUnavailableException(string message) : Exception(message);
