using System.Globalization;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// When dead plants outdoors have rotted away, and where seeds on the ground come up (ADR 0044, Decisions 7 to 9). Looked at once a day, at its
/// start. The garden's fixed seed and the day decide it, so it comes out the same whenever anyone looks.
/// </summary>
/// <param name="gardenSeed">The garden's hidden number.</param>
/// <param name="rules">Their numbers.</param>
internal sealed class Seedlings(long gardenSeed, SeedlingRules rules)
{
    private readonly RandomSource _random = new(gardenSeed);

    /// <summary>Whether a plant has been dead for long enough to be gone.</summary>
    public bool HasRotted(PlantCheckpoint plant, DateTimeOffset day) => !plant.IsAlive && day - plant.AsOf >= TimeSpan.FromDays(rules.DeadPlantStaysDays);

    /// <summary>Whether a seed that fell at some time has rotted.</summary>
    public bool HasSeedRotted(DateTimeOffset fellAt, DateTimeOffset day) => day - fellAt >= TimeSpan.FromDays(rules.SeedLastsDays);

    /// <summary>Which seed comes up in a free place on a day in the growing season, counted from the newest. Null for none.</summary>
    /// <param name="index">Which place outdoors, from 0.</param>
    /// <param name="day">When the day starts.</param>
    /// <param name="seeds">How many lie on the ground.</param>
    /// <param name="moisture">How moist the place is. Only asked for if it matters.</param>
    public int? ComesUp(int index, DateTimeOffset day, int seeds, Func<double> moisture) =>
        seeds > 0 && _random.NextUnit(StepOf(day), PurposeOf("comes_up", index)) < rules.ChancePerDay && moisture() >= rules.MoistFrom
            ? _random.NextIndex(StepOf(day), PurposeOf("which", index), Math.Min(seeds, rules.NewestThatComeUp))
            : null;

    /// <summary>The hidden number of a plant that came up by itself.</summary>
    public long PlantSeed(int index, DateTimeOffset day) =>
        ((long)_random.NextIndex(StepOf(day), PurposeOf("plant.high", index), int.MaxValue) << 32)
        | (uint)_random.NextIndex(StepOf(day), PurposeOf("plant.low", index), int.MaxValue);

    /// <summary>By which the seeds that blow into a park on a day are chosen from the region's wild plants.</summary>
    public double OrderOf(DateTimeOffset day, int plant) => _random.NextUnit(StepOf(day), PurposeOf("blows_in", plant));

    private static long StepOf(DateTimeOffset day) => (day - DateTimeOffset.UnixEpoch).Ticks / StepGrid.Step.Ticks;

    private static string PurposeOf(string what, int index) => string.Create(CultureInfo.InvariantCulture, $"seedlings.{what}.{index}");
}
