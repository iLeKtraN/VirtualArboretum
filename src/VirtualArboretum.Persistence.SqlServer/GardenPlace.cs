namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>One of the twelve places in a garden (docs/spec/phase-3.md, F1).</summary>
/// <param name="Spot">In the greenhouse or outdoors.</param>
/// <param name="Number">Which one there, from 1.</param>
public readonly record struct GardenPlace(Spot Spot, int Number)
{
    /// <summary>All of them, the greenhouse first.</summary>
    public static IReadOnlyList<GardenPlace> All { get; } = [.. In(Spot.Greenhouse, 4), .. In(Spot.Outdoors, 8)];

    /// <summary>The code in <c>dbo.garden_place</c>.</summary>
    internal string Code => $"{SpotCodes.ToCode(Spot)}_{Number}";

    internal static GardenPlace FromCode(string code) => All.First(place => place.Code == code);

    private static IEnumerable<GardenPlace> In(Spot spot, int count) => Enumerable.Range(1, count).Select(number => new GardenPlace(spot, number));
}
