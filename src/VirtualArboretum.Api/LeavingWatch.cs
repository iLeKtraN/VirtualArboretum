using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>Removes whoever left seven days ago (docs/spec/phase-4.md, M20; ADR 0047, Y13 and Y14).</summary>
internal sealed partial class LeavingWatch(RemovedGardens removed, AccountStore accounts, TimeProvider clock, ILogger<LeavingWatch> log) : BackgroundService
{
    private static readonly TimeSpan Pause = TimeSpan.FromMinutes(10);

    /// <summary>Removes whose time has come. What goes wrong is logged and tried again the next time.</summary>
    public async Task CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            foreach (var guest in await accounts.ListDueAsync(cancellationToken))
            {
                try
                {
                    await removed.RemoveAsync(guest, cancellationToken);
                }
                catch (Exception problem) when (!cancellationToken.IsCancellationRequested)
                {
                    LogGuestProblem(problem); // the others still go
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

    [LoggerMessage(LogLevel.Error, "Could not remove somebody who left. It is tried again.")]
    private partial void LogGuestProblem(Exception problem);

    [LoggerMessage(LogLevel.Error, "Could not look for who left.")]
    private partial void LogProblem(Exception problem);
}
