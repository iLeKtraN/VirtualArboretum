using System.Text.Json;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Rules;

namespace VirtualArboretum.Environment.World.Tests;

/// <summary>The founders and the rules they live by, from the repository's reviewed files.</summary>
internal static class ReviewedFiles
{
    public static CoreRules ReadRules(int version) => CoreRules.Parse(Read($"core-rules.v{version:0000}.json"));

    public static Genome Founder(string code)
    {
        using var json = JsonDocument.Parse(Read($"{code}.json"));
        var catalogue = GeneCatalogue.Parse(Read($"gene-catalogue.v{json.RootElement.GetProperty("catalogue_version").GetInt32():0000}.json"));
        var strands = json.RootElement.GetProperty("strands");
        return Genome.FromStrands(strands[0].GetString()!, strands[1].GetString()!, catalogue);
    }

    private static string Read(string file) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", file));
}
