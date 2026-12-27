using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>The codes in <c>dbo.plant_start</c>.</summary>
internal static class StartCodes
{
    public static IEnumerable<string> All => Enum.GetValues<PlantStart>().Select(ToCode);

    public static string ToCode(PlantStart start) => start == PlantStart.Sapling ? "sapling" : "seed";

    public static PlantStart FromCode(string code) => Enum.GetValues<PlantStart>().First(start => ToCode(start) == code);
}
