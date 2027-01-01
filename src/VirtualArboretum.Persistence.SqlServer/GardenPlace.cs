namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>One of the twelve places in a garden (docs/spec/phase-3.md, F1), or of the 32 in a living park (ADR 0050).</summary>
/// <param name="Spot">In the greenhouse or outdoors.</param>
/// <param name="Number">Which one there, or in the bed of a park, from 1.</param>
/// <param name="Bed">Which bed of a park, from 1, or 0 in a garden.</param>
public readonly record struct GardenPlace(Spot Spot, int Number, int Bed = 0)
{
    /// <summary>How many beds a park has.</summary>
    public const int ParkBeds = 4;

    /// <summary>All of a garden's, the greenhouse first.</summary>
    public static IReadOnlyList<GardenPlace> All { get; } = [.. In(Spot.Greenhouse, 4), .. In(Spot.Outdoors, SoilDays.Places)];

    /// <summary>All of a park's, bed by bed.</summary>
    public static IReadOnlyList<GardenPlace> InPark { get; } = [.. Enumerable.Range(1, ParkBeds).SelectMany(bed => In(Spot.Outdoors, SoilDays.Places, bed))];

    /// <summary>The code in <c>dbo.garden_place</c>.</summary>
    internal string Code => Bed > 0 ? $"park_{Bed}_{Number}" : $"{SpotCodes.ToCode(Spot)}_{Number}";

    internal static GardenPlace FromCode(string code) => All.Concat(InPark).First(place => place.Code == code);

    private static IEnumerable<GardenPlace> In(Spot spot, int count, int bed = 0) => Enumerable.Range(1, count).Select(number => new GardenPlace(spot, number, bed));
}
