using VirtualArboretum.Plant.Core;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>A plant's world with what its garden gives it each day (ADR 0044). A day that has no row is as if it stood alone.</summary>
/// <param name="world">Where it was, and the weather there.</param>
/// <param name="isOutdoors">Whether it was outdoors at a time.</param>
/// <param name="days">What is kept of it so far, oldest first.</param>
/// <param name="nextDayAt">When the garden is next settled. Until then nothing beyond is lived, only foreseen.</param>
internal sealed class SoilEnvironment(IEnvironment world, Func<DateTimeOffset, bool> isOutdoors, IEnumerable<PlantDay> days, DateTimeOffset? nextDayAt) : IEnvironment
{
    private static readonly TimeSpan Day = TimeSpan.FromDays(1);

    private readonly List<PlantDay> _days = [.. days];

    /// <summary>The last of them.</summary>
    public PlantDay? LastDay => _days.Count > 0 ? _days[^1] : null;

    /// <summary>Adds a day that begins.</summary>
    /// <param name="day">What the plant gets.</param>
    /// <param name="next">When the one after it starts.</param>
    public void Add(PlantDay day, DateTimeOffset next)
    {
        _days.Add(day);
        nextDayAt = next;
    }

    /// <inheritdoc />
    public EnvironmentSnapshot Sample(DateTimeOffset worldTime)
    {
        var conditions = world.Sample(worldTime);
        if (Find(worldTime) is not { } day)
        {
            return conditions;
        }

        var isFirstHour = worldTime < day.Since + StepGrid.Step;
        return conditions with
        {
            Evaporation = isOutdoors(worldTime) ? Math.Round(conditions.Evaporation * day.DryingShare, EnvironmentPort.Decimals) : conditions.Evaporation,

            // Even if it was moved under glass within that hour: the soil has already given it.
            FoodFromSoil = isFirstHour ? day.Food : 0,
            WaterFromNeighbours = isFirstHour ? day.Water : 0,
            IsNeighbourStressed = isFirstHour && day.StressedNeighbour is not null,
        };
    }

    private PlantDay? Find(DateTimeOffset time)
    {
        var (low, high) = (0, _days.Count);
        while (low < high)
        {
            var middle = (low + high) / 2;
            (low, high) = _days[middle].Since <= time ? (middle + 1, high) : (low, middle);
        }

        if (low == 0)
        {
            return null;
        }

        // What is to come looks like today, as far as anyone can tell.
        var day = _days[low - 1];
        return time < day.Since + Day || (low == _days.Count && time >= nextDayAt && day.Since + Day >= nextDayAt) ? day : null;
    }
}
