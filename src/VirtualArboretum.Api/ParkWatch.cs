using VirtualArboretum.Environment.World;
using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>
/// Begins the living parks of a zone once a gardener lives there (ADR 0051, 4B), keeps every park up to date, and tells a region's gardeners when theirs is dry
/// (docs/spec/phase-4.md, M37 to M39; ADR 0050, 3B and R9).
/// </summary>
internal sealed partial class ParkWatch(
    PlantStore plants, ParkLife life, PlaceStore places, AccountStore accounts, OpenRegions regions, PowerClimate climates, WeatherWatch weather, TimeProvider clock,
    ILogger<ParkWatch> log) : BackgroundService
{
    private static readonly TimeSpan Pause = TimeSpan.FromHours(1);

    private readonly SemaphoreSlim _oneAtATime = new(1);

    /// <summary>The park of an open region. It begins now if there is none yet.</summary>
    /// <returns>Null while the climate there can't be looked up.</returns>
    public async Task<LivingPark?> FindOrBeginAsync(RegionParks region, CancellationToken cancellationToken)
    {
        if (await FindAsync(region.Region, cancellationToken) is { } there)
        {
            return there;
        }

        await _oneAtATime.WaitAsync(cancellationToken);
        try
        {
            // The middle of the region is nobody's place, so asking for its climate and weather tells nothing about anybody.
            var middle = PlantStore.MiddleOf(region.Region);
            if (!await places.HasClimateAsync(middle, cancellationToken))
            {
                await places.AddClimateAsync(middle, await climates.AskAsync(middle, DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime), cancellationToken), cancellationToken);
            }

            await weather.PrepareAsync(middle, cancellationToken);
            await plants.BeginParkAsync(region, cancellationToken);
        }
        catch (ClimateUnavailableException problem)
        {
            LogNoClimate(problem.Message);
            return null;
        }
        finally
        {
            _oneAtATime.Release();
        }

        return await FindAsync(region.Region, cancellationToken);
    }

    /// <summary>Looks after every park. What goes wrong is logged and tried again the next time.</summary>
    public async Task CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            var neighbours = new Dictionary<Region, List<long>>();
            foreach (var gardener in await accounts.ListGardenersAsync(cancellationToken))
            {
                if (await places.FindAsync(gardener, cancellationToken) is { } place && regions.Find(Region.Of(place.Hexagon)) is { } region)
                {
                    neighbours.TryAdd(region.Region, []);
                    neighbours[region.Region].Add(gardener);
                }
            }

            foreach (var region in neighbours.Keys.SelectMany(regions.InZoneOf).DistinctBy(region => region.Region))
            {
                await DoAsync(region.Region.Code, () => FindOrBeginAsync(region, cancellationToken));
            }

            await DoAsync("any", () => life.ForgetAsync(cancellationToken));

            foreach (var park in await plants.ListParksAsync(cancellationToken))
            {
                await DoAsync(park.Region.Code, async () =>
                {
                    await plants.TendParkAsync(park, cancellationToken);
                    await plants.TellDryParkAsync(park, neighbours.GetValueOrDefault(park.Region) ?? [], cancellationToken);
                });
            }
        }
        catch (Exception problem) when (!cancellationToken.IsCancellationRequested)
        {
            LogProblem(problem);
        }

        // The others go on.
        async Task DoAsync(string region, Func<Task> work)
        {
            try
            {
                await work();
            }
            catch (Exception problem) when (!cancellationToken.IsCancellationRequested)
            {
                LogParkProblem(problem, region);
            }
        }
    }

    public override void Dispose()
    {
        _oneAtATime.Dispose();
        base.Dispose();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Pause, clock);
        do
        {
            await CheckAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task<LivingPark?> FindAsync(Region region, CancellationToken cancellationToken) =>
        (await plants.ListParksAsync(cancellationToken)).FirstOrDefault(park => park.Region == region);

    [LoggerMessage(LogLevel.Warning, "No climate for a new living park: {Problem}")]
    private partial void LogNoClimate(string problem);

    [LoggerMessage(LogLevel.Error, "Could not look after the living park of region {Region}.")]
    private partial void LogParkProblem(Exception problem, string region);

    [LoggerMessage(LogLevel.Error, "Could not look after the living parks.")]
    private partial void LogProblem(Exception problem);
}
