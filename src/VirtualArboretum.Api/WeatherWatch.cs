using VirtualArboretum.Environment.World;
using VirtualArboretum.Persistence.SqlServer;
using VirtualArboretum.Plant.Core;

namespace VirtualArboretum.Api;

/// <summary>
/// Keeps real weather at hand for every hexagon with a plant outdoors or that is a gardener's place (docs/spec/phase-2.md, R17 to R21). Plants don't
/// depend on it: an hour without real weather is made up.
/// </summary>
internal sealed partial class WeatherWatch(
    PlaceStore places, PlantWorld world, OpenMeteo service, TimeProvider clock, ILogger<WeatherWatch> log) : IHostedService, IDisposable
{
    private static readonly TimeSpan FreshFor = TimeSpan.FromHours(6);
    private static readonly TimeSpan TryAgainAfter = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan AskTimeZonesAgainAfter = TimeSpan.FromHours(1);

    // A computer that has just started may not be online yet, and hours it was off for would be made up at the first look.
    private static readonly TimeSpan PauseAtStart = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan PatienceAtStart = TimeSpan.FromSeconds(40);

    private readonly SemaphoreSlim _oneAtATime = new(1);
    private DateTimeOffset _failedAt = DateTimeOffset.MinValue;
    private DateTimeOffset _timeZonesFailedAt = DateTimeOffset.MinValue;

    /// <summary>Gets the weather before anything looks at a plant, and gives up after less than a minute.</summary>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var start = clock.GetTimestamp();
        while (!await RefreshAsync(cancellationToken, isPatient: false) && clock.GetElapsedTime(start) + PauseAtStart < PatienceAtStart)
        {
            await Task.Delay(PauseAtStart, clock, cancellationToken);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public void Dispose() => _oneAtATime.Dispose();

    /// <summary>Gets the weather of a gardener's place if there is none yet, for a plant that is about to go outdoors there.</summary>
    public async Task PrepareAsync(long gardenerId, CancellationToken cancellationToken)
    {
        if (await places.FindAsync(gardenerId, cancellationToken) is { } place)
        {
            await PrepareAsync(place.Hexagon, cancellationToken);
        }
    }

    /// <summary>Gets the weather of a hexagon if there is none yet.</summary>
    public Task PrepareAsync(Hexagon hexagon, CancellationToken cancellationToken) => RefreshAsync(cancellationToken, hexagon);

    /// <summary>Asks for new weather where it is missing or old. What goes wrong is logged.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <param name="newcomer">A hexagon that is about to be used, or null.</param>
    /// <param name="isPatient">Whether to leave the service alone for a while after a failure.</param>
    /// <returns>False if there is still weather to be asked for.</returns>
    public async Task<bool> RefreshAsync(CancellationToken cancellationToken, Hexagon? newcomer = null, bool isPatient = true)
    {
        await _oneAtATime.WaitAsync(cancellationToken);
        try
        {
            var now = clock.GetUtcNow();
            var needed = await places.ListPlacesInUseAsync(now, cancellationToken);
            if (newcomer is not null)
            {
                needed.TryAdd(newcomer, StepGrid.AtOrBefore(now));
            }

            // What a shrub does goes by the days before too (ADR 0037), and one may be moved there at any time.
            needed = needed.ToDictionary(place => place.Key, place => place.Value - OutdoorEnvironment.ColdBehind);
            if (!needed.Any(place => IsMissing(place.Key, place.Value, now)))
            {
                await LearnTimeZonesAsync(now, cancellationToken);
                return true;
            }

            if (isPatient && now - _failedAt < TryAgainAfter)
            {
                return false;
            }

            await AskAsync(needed, now, cancellationToken);
            await LearnTimeZonesAsync(now, cancellationToken);
            return true;
        }
        catch (WeatherUnavailableException problem)
        {
            _failedAt = clock.GetUtcNow();
            LogNoWeather(problem.Message); // never the place
            return false;
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    private bool IsMissing(Hexagon hexagon, DateTimeOffset from, DateTimeOffset now) =>
        world.Forecasts.Find(hexagon) is not { } forecast || now - forecast.AskedAt >= FreshFor || forecast.From > Reachable(from, now);

    private async Task AskAsync(Dictionary<Hexagon, DateTimeOffset> needed, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var from = Reachable(needed.Values.Min(), now);
        var pastDays = (now.UtcDateTime.Date - from.UtcDateTime.Date).Days;
        Hexagon[] hexagons = [.. needed.Keys];
        var weather = await service.AskAsync(hexagons, pastDays, cancellationToken);
        foreach (var (hexagon, hours) in hexagons.Zip(weather))
        {
            world.Forecasts.Put(hexagon, new Forecast(now, from, hours));
        }
    }

    // Once for each hexagon, for the clock on the page (ADR 0042). Nothing waits for it.
    private async Task LearnTimeZonesAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (now - _timeZonesFailedAt < AskTimeZonesAgainAfter || await places.ListWithoutTimeZoneAsync(cancellationToken) is not { Count: > 0 } hexagons)
        {
            return;
        }

        try
        {
            foreach (var (hexagon, timeZone) in hexagons.Zip(await service.AskTimeZonesAsync(hexagons, cancellationToken)))
            {
                await places.SetTimeZoneAsync(hexagon, timeZone, cancellationToken);
            }
        }
        catch (WeatherUnavailableException problem)
        {
            _timeZonesFailedAt = now;
            LogNoTimeZones(problem.Message); // never the place
        }
    }

    private static DateTimeOffset Reachable(DateTimeOffset from, DateTimeOffset now)
    {
        var furthest = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero).AddDays(-OpenMeteo.MostPastDays);
        return from > furthest ? from : furthest;
    }

    [LoggerMessage(LogLevel.Warning, "No new weather: {Problem} What is missing is made up.")]
    private partial void LogNoWeather(string problem);

    [LoggerMessage(LogLevel.Warning, "No time zone for a new place yet: {Problem}")]
    private partial void LogNoTimeZones(string problem);
}
