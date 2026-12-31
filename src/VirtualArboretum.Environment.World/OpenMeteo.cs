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

    // The first three are what plants live by, the others only for the eye (ADR 0042).
    private const string Values =
        "temperature_2m,precipitation,et0_fao_evapotranspiration,"
        + "cloud_cover,cloud_cover_low,cloud_cover_mid,cloud_cover_high,wind_speed_10m,wind_direction_10m,wind_gusts_10m,relative_humidity_2m,visibility";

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
    public async Task<IReadOnlyList<PlaceWeather>> AskAsync(
        IReadOnlyList<Hexagon> hexagons, int pastDays, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(hexagons);

        return await AskAsync(
            hexagons,
            string.Create(CultureInfo.InvariantCulture, $"hourly={Values}&wind_speed_unit=ms&past_days={pastDays}&forecast_days={ComingDays}&timeformat=unixtime&timezone=GMT"),
            Read, cancellationToken);
    }

    /// <summary>
    /// The time zones at the middle of hexagons. That is a request of its own: with a place's time zone the weather would
    /// come by its hours, which start at half past in some.
    /// </summary>
    /// <param name="hexagons">Where. At least one.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Names such as America/Los_Angeles, in the order given.</returns>
    /// <exception cref="WeatherUnavailableException">There was no usable answer. It never says where.</exception>
    public Task<IReadOnlyList<string>> AskTimeZonesAsync(IReadOnlyList<Hexagon> hexagons, CancellationToken cancellationToken = default) =>
        AskAsync(hexagons, "forecast_days=1&timezone=auto", ReadTimeZones, cancellationToken);

    private async Task<IReadOnlyList<T>> AskAsync<T>(
        IReadOnlyList<Hexagon> hexagons, string what, Func<string, IReadOnlyList<T>> read, CancellationToken cancellationToken)
    {
        // The exceptions below don't carry the address, so the middle of a hexagon can't end up in a log.
        var address = $"v1/forecast?latitude={List(hexagon => hexagon.Latitude)}&longitude={List(hexagon => hexagon.Longitude)}&{what}";
        try
        {
            using var answer = await _service.GetAsync(new Uri(address, UriKind.Relative), cancellationToken);
            if (!answer.IsSuccessStatusCode)
            {
                throw new WeatherUnavailableException($"The weather service answered {(int)answer.StatusCode}.");
            }

            var places = read(await answer.Content.ReadAsStringAsync(cancellationToken));
            return places.Count == hexagons.Count ? places : throw new FormatException("The answer is for another number of places.");
        }
        catch (Exception problem) when (problem is HttpRequestException or FormatException || (problem is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new WeatherUnavailableException($"The weather service gave no usable answer ({problem.GetType().Name}).");
        }

        string List(Func<Hexagon, double> part) =>
            string.Join(',', hexagons.Select(hexagon => part(hexagon).ToString("0.00", CultureInfo.InvariantCulture)));
    }

    /// <summary>
    /// Reads the service's answer: one place, or a list of them. An hour that misses a value plants live by is left out. What
    /// is only for the eye never spoils the rest: a value that is missing or odd is null.
    /// </summary>
    /// <exception cref="FormatException">The answer isn't as expected.</exception>
    public static IReadOnlyList<PlaceWeather> Read(string json) => Read(json, ReadPlace);

    /// <summary>Reads the time zones in the service's answer.</summary>
    /// <exception cref="FormatException">The answer isn't as expected.</exception>
    public static IReadOnlyList<string> ReadTimeZones(string json) => Read(json, place =>
        place.GetProperty("timezone").GetString() is { Length: > 0 and <= 64 } name && name.All(letter => char.IsAsciiLetterOrDigit(letter) || "_+-/".Contains(letter, StringComparison.Ordinal))
            ? name
            : throw new FormatException("That is no time zone."));

    private static IReadOnlyList<T> Read<T>(string json, Func<JsonElement, T> readPlace)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.ValueKind == JsonValueKind.Array
                ? [.. document.RootElement.EnumerateArray().Select(readPlace)]
                : [readPlace(document.RootElement)];
        }
        catch (Exception problem) when (problem is JsonException or KeyNotFoundException or InvalidOperationException or ArgumentOutOfRangeException or OverflowException)
        {
            throw new FormatException("This is not weather as expected.", problem);
        }
    }

    /// <inheritdoc />
    public void Dispose() => _service.Dispose();

    // Most values are for the instant given, but rain and drying are the sums of the hour before it, and gusts its strongest.
    private static PlaceWeather ReadPlace(JsonElement place)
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

        var (cover, low, middle, high) = (Share("cloud_cover"), Share("cloud_cover_low"), Share("cloud_cover_mid"), Share("cloud_cover_high"));
        var (wind, gusts) = (Seen("wind_speed_10m", "m/s", 150, 1), Seen("wind_gusts_10m", "m/s", 150, 1));
        var (from, humidity, visibility) = (Seen("wind_direction_10m", "°", 360, 0), Share("relative_humidity_2m"), Seen("visibility", "m", 1_000_000, 0));

        var hours = new Dictionary<DateTimeOffset, WeatherHour>();
        var sky = new Dictionary<DateTimeOffset, SkyHour>();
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

            var seen = new SkyHour(
                cover[index], low[index], middle[index], high[index], wind[index], from[index] % 360, gusts[index + 1], humidity[index], visibility[index]);
            if (seen != SkyHour.Unknown)
            {
                sky.Add(times[index], seen);
            }
        }

        return new PlaceWeather(hours, sky);

        List<decimal?> Values(string name)
        {
            List<decimal?> values = [.. hourly.GetProperty(name).EnumerateArray().Select(value => value.ValueKind == JsonValueKind.Null ? (decimal?)null : value.GetDecimal())];
            return values.Count == times.Count ? values : throw new FormatException("Some hours are missing.");
        }

        double?[] Share(string name) => [.. Seen(name, "%", 100, 0).Select(value => value / 100)];

        double?[] Seen(string name, string unit, double most, int decimals)
        {
            var isUsable = units.TryGetProperty(name, out var given) && given.ValueKind == JsonValueKind.String && given.GetString() == unit
                && hourly.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array && list.GetArrayLength() == times.Count;
            return isUsable
                ? [.. hourly.GetProperty(name).EnumerateArray().Select(value =>
                    value.ValueKind == JsonValueKind.Number && value.GetDouble() is var number && number >= 0 && number <= most ? Math.Round(number, decimals) : (double?)null)]
                : new double?[times.Count];
        }
    }
}

/// <summary>The weather service gave no answer that can be used.</summary>
public sealed class WeatherUnavailableException(string message) : Exception(message);
