using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>Tells each gardener when a new season's seed is on the shelf (docs/spec/phase-2.md, R29).</summary>
internal sealed partial class ShelfWatch(SeedStore seeds, AccountStore accounts, TimeProvider clock, ILogger<ShelfWatch> log) : BackgroundService
{
    private static readonly TimeSpan Pause = TimeSpan.FromHours(1);

    /// <summary>Looks at the shelf and tells. What goes wrong is logged and tried again the next time.</summary>
    public async Task CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            foreach (var gardener in await accounts.ListGardenersAsync(cancellationToken))
            {
                try
                {
                    await seeds.TellNewSeedAsync(gardener, cancellationToken);
                }
                catch (Exception problem) when (!cancellationToken.IsCancellationRequested)
                {
                    LogGardenerProblem(problem, gardener); // the others still hear of it
                }
            }
        }
        catch (Exception problem) when (!cancellationToken.IsCancellationRequested)
        {
            LogProblem(problem);
        }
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

    [LoggerMessage(LogLevel.Error, "Could not look at the seed shelf for gardener {Gardener}.")]
    private partial void LogGardenerProblem(Exception problem, long gardener);

    [LoggerMessage(LogLevel.Error, "Could not look at the seed shelf.")]
    private partial void LogProblem(Exception problem);
}
