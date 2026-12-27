namespace VirtualArboretum.Plant.Core.Life;

/// <summary>
/// Looks ahead for the cold that sends a plant to sleep, because its leaves turn before that (ADR 0037, Decision 7). It
/// goes by the forecast, so leaves that began to turn can be green again if the cold doesn't come. Ask in order of time.
/// </summary>
internal sealed class ColdAhead(PlantLife life, IEnvironment environment)
{
    private DateTimeOffset _searchedTo = DateTimeOffset.MinValue;
    private DateTimeOffset? _coldAt;

    /// <summary>How far its leaves have turned: 0 until two weeks before its rest, and 1 when it begins.</summary>
    public double AutumnOf(PlantCheckpoint plant)
    {
        if (life.Form.Perennial?.Rest is not { } rest || !plant.IsAlive || plant.State.Dormancy is not null)
        {
            return 0;
        }

        var now = StepGrid.AtOrBefore(plant.AsOf);
        if (_coldAt is null || _coldAt < now)
        {
            _coldAt = null;
            for (var hour = _searchedTo > now ? _searchedTo : now; hour <= now + EnvironmentPort.Horizon; hour += StepGrid.Step)
            {
                _searchedTo = hour + StepGrid.Step;
                if (environment.Sample(hour).TenDayTemperature < rest.SleepsBelow)
                {
                    _coldAt = hour;
                    break;
                }
            }
        }

        return _coldAt is { } cold ? Math.Clamp(1 - ((cold - plant.AsOf) / EnvironmentPort.Horizon), 0, 1) : 0;
    }
}
