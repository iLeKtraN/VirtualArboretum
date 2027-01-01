using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>
/// Catches up plants whose next event has come, so that the gardener hears about it without looking (ADR 0001, 0016).
/// Plants don't depend on it: if it stops, notices are only late.
/// </summary>
internal sealed partial class PlantWatch(PlantStore plants, WeatherWatch weather, TimeProvider clock, ILogger<PlantWatch> log) : BackgroundService
{
    private static readonly TimeSpan Pause = TimeSpan.FromMinutes(1);

    /// <summary>Catches up every plant that is due. What goes wrong is logged and tried again the next time.</summary>
    public async Task CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            await weather.RefreshAsync(cancellationToken);
            foreach (var gardener in await plants.FindGardensToTurnAsync(cancellationToken))
            {
                try
                {
                    await plants.TurnDaysAsync(gardener, cancellationToken);
                }
                catch (Exception problem) when (!cancellationToken.IsCancellationRequested)
                {
                    LogGardenProblem(problem, gardener);
                }
            }

            foreach (var plant in await plants.FindDuePlantsAsync(cancellationToken))
            {
                try
                {
                    await plants.CatchUpAsync(plant, cancellationToken);
                }
                catch (Exception problem) when (!cancellationToken.IsCancellationRequested)
                {
                    LogPlantProblem(problem, plant); // the others still get their turn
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

    [LoggerMessage(LogLevel.Error, "Plant {Plant} is due but could not be caught up.")]
    private partial void LogPlantProblem(Exception problem, Guid plant);

    [LoggerMessage(LogLevel.Error, "A day begins in the garden of gardener {Gardener} but could not be worked out.")]
    private partial void LogGardenProblem(Exception problem, long gardener);

    [LoggerMessage(LogLevel.Error, "Could not look for plants that are due.")]
    private partial void LogProblem(Exception problem);
}
