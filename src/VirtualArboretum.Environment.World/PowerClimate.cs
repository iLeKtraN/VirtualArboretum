using System.Globalization;
using System.Text.Json;

namespace VirtualArboretum.Environment.World;

/// <summary>
/// Asks NASA's POWER service for ten years of daily weather at the middle of a hexagon (ADR 0029, 2D). It is asked once
/// for each hexagon, because the answer is kept. The only thing it learns is that middle.
/// </summary>
/// <remarks>The data may be used by anyone who names the source: NASA POWER, power.larc.nasa.gov, CC BY 4.0.</remarks>
public sealed class PowerClimate : IDisposable
{
    private const int Years = 10;

    private readonly HttpClient _service;

    /// <param name="handler">How to reach the service. The default follows no redirect, since none is expected.</param>
    /// <param name="timeout">How long to wait. The service takes some seconds for ten years.</param>
    public PowerClimate(HttpMessageHandler? handler = null, TimeSpan? timeout = null) => _service = new HttpClient(handler ?? new SocketsHttpHandler { AllowAutoRedirect = false })
    {
        BaseAddress = new Uri("https://power.larc.nasa.gov/"),
        Timeout = timeout ?? TimeSpan.FromSeconds(45),
        MaxResponseContentBufferSize = 4 * 1024 * 1024, // ten years are about 0.25 MB
    };

    /// <summary>Works out what is usual in a hexagon.</summary>
    /// <param name="hexagon">Where.</param>
    /// <param name="today">The ten years are the last whole ones before this.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ClimateUnavailableException">No usable answer came.</exception>
    public async Task<Climate> AskAsync(Hexagon hexagon, DateOnly today, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(hexagon);

        // The exceptions below don't carry the address, so the middle of the hexagon can't end up in a log.
        var address = string.Create(CultureInfo.InvariantCulture, $"""
            api/temporal/daily/point?parameters=T2M_MAX,T2M_MIN,PRECTOTCORR&community=AG&format=JSON&time-standard=LST&latitude={hexagon.Latitude:0.00}&longitude={hexagon.Longitude:0.00}&start={today.Year - Years}0101&end={today.Year - 1}1231
            """);
        try
        {
            using var answer = await _service.GetAsync(new Uri(address, UriKind.Relative), cancellationToken);
            return answer.IsSuccessStatusCode
                ? Read(await answer.Content.ReadAsStringAsync(cancellationToken))
                : throw new ClimateUnavailableException($"The climate service answered {(int)answer.StatusCode}.");
        }
        catch (Exception problem) when (problem is HttpRequestException or FormatException || (problem is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new ClimateUnavailableException($"The climate service gave no usable answer ({problem.GetType().Name}).");
        }
    }

    /// <summary>Reads the service's answer. Days with a value missing are left out.</summary>
    /// <exception cref="FormatException">It isn't what was asked for.</exception>
    public static Climate Read(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var missing = document.RootElement.GetProperty("header").GetProperty("fill_value").GetDouble();
            var values = document.RootElement.GetProperty("properties").GetProperty("parameter");
            var (lowest, rain) = (values.GetProperty("T2M_MIN"), values.GetProperty("PRECTOTCORR"));

            var days = new List<MeasuredDay>();
            foreach (var highest in values.GetProperty("T2M_MAX").EnumerateObject())
            {
                var day = new MeasuredDay(
                    DateOnly.ParseExact(highest.Name, "yyyyMMdd", CultureInfo.InvariantCulture),
                    highest.Value.GetDouble(),
                    lowest.GetProperty(highest.Name).GetDouble(),
                    rain.GetProperty(highest.Name).GetDouble());
                if (day.Highest != missing && day.Lowest != missing && day.RainMillimetres != missing)
                {
                    days.Add(day);
                }
            }

            // Nothing on earth is outside these, so another unit would show.
            return days.All(day => day is { Highest: > -90 and < 60, Lowest: > -100 and < 50, RainMillimetres: >= 0 and < 2000 } && day.Highest >= day.Lowest)
                ? Climate.FromDays(days)
                : throw new FormatException("The climate service sent impossible weather.");
        }
        catch (Exception problem) when (problem is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new FormatException("The climate service's answer has another form than expected.", problem);
        }
    }

    /// <inheritdoc />
    public void Dispose() => _service.Dispose();
}

/// <summary>The climate service can't be used just now.</summary>
public sealed class ClimateUnavailableException(string message) : Exception(message);
