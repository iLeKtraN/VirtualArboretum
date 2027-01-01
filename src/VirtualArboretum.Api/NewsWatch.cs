using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>Tells each gardener what is new in the gardens that they follow (docs/spec/phase-4.md, M28).</summary>
internal sealed partial class NewsWatch(FollowStore follows, AccountStore accounts, TimeProvider clock, ILogger<NewsWatch> log) : BackgroundService
{
    private static readonly TimeSpan Pause = TimeSpan.FromHours(1);

    /// <summary>Looks around and tells. What goes wrong is logged and tried again the next time.</summary>
    public async Task CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            foreach (var gardener in await accounts.ListGardenersAsync(cancellationToken))
            {
                try
                {
                    await follows.TellAsync(gardener, cancellationToken);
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

    [LoggerMessage(LogLevel.Error, "Could not look for news for gardener {Gardener}.")]
    private partial void LogGardenerProblem(Exception problem, long gardener);

    [LoggerMessage(LogLevel.Error, "Could not look for news.")]
    private partial void LogProblem(Exception problem);
}
