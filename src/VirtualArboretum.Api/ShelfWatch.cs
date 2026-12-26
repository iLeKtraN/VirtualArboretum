using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>Tells the gardener when a new season's seed is on the shelf (docs/spec/phase-2.md, R29).</summary>
internal sealed partial class ShelfWatch(SeedStore seeds, Gardener gardener, TimeProvider clock, ILogger<ShelfWatch> log) : BackgroundService
{
    private static readonly TimeSpan Pause = TimeSpan.FromHours(1);

    /// <summary>Looks at the shelf and tells. What goes wrong is logged and tried again the next time.</summary>
    public async Task CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            await seeds.TellNewSeedAsync(gardener.Id, cancellationToken);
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

    [LoggerMessage(LogLevel.Error, "Could not look at the seed shelf.")]
    private partial void LogProblem(Exception problem);
}
