using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>
/// Tells the gardener when backups have stopped (ADR 0027). The backup container touches a file after each good backup, so an
/// old file means that something is wrong, whatever it is.
/// </summary>
/// <param name="folder">The backups folder, from <c>Host:BackupsFolder</c>.</param>
/// <param name="notices">Where the notice goes.</param>
/// <param name="gardener">Whom to tell.</param>
/// <param name="clock">World time.</param>
/// <param name="log">For what goes wrong here.</param>
internal sealed partial class BackupWatch(string folder, NoticeStore notices, Gardener gardener, TimeProvider clock, ILogger<BackupWatch> log) : BackgroundService
{
    private static readonly TimeSpan Pause = TimeSpan.FromHours(1);
    private static readonly TimeSpan Oldest = TimeSpan.FromHours(26); // as in deploy/backup.sh, is-recent

    /// <summary>Looks at the last good backup and tells or calls off. What goes wrong is logged and tried again the next time.</summary>
    public async Task CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            var file = new FileInfo(Path.Combine(folder, "last-good"));
            DateTimeOffset? lastGood = file.Exists ? file.LastWriteTimeUtc : null;
            var now = clock.GetUtcNow();
            if (now - lastGood <= Oldest)
            {
                await notices.CallOffBackupNoticeAsync(gardener.Id, cancellationToken);
            }
            else
            {
                LogStopped(lastGood);
                await notices.TellBackupsStoppedAsync(gardener.Id, lastGood, now, cancellationToken);
            }
        }
        catch (Exception problem) when (!cancellationToken.IsCancellationRequested)
        {
            LogProblem(problem);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // The first look comes after a pause, because a night the computer was off is made up for at the start.
        using var timer = new PeriodicTimer(Pause, clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await CheckAsync(stoppingToken);
        }
    }

    [LoggerMessage(LogLevel.Warning, "Backups have stopped. The last good one: {LastGood}.")]
    private partial void LogStopped(DateTimeOffset? lastGood);

    [LoggerMessage(LogLevel.Error, "Could not look at the backups.")]
    private partial void LogProblem(Exception problem);
}
