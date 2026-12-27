using System.Text.Json;
using VirtualArboretum.Plant.Core.Genetics;

namespace VirtualArboretum.Plant.Core.Tests.Genetics;

/// <summary>The real catalogue and founder, copied beside the tests from the repository's reviewed files.</summary>
internal static class TestGenetics
{
    public static string CatalogueJson { get; } = Read("gene-catalogue.v0001.json");

    public static GeneCatalogue Catalogue { get; } = GeneCatalogue.Parse(CatalogueJson);

    /// <summary>The version that seeds are bred under.</summary>
    public static GeneCatalogue BreedingCatalogue { get; } = GeneCatalogue.Parse(Read("gene-catalogue.v0002.json"));

    public static string[] FounderStrands { get; } = ReadFounderStrands("annual-01");

    public static Genome Founder { get; } = Genome.FromStrands(FounderStrands[0], FounderStrands[1], Catalogue);

    /// <summary>Any of the seven kinds, by the code of its founder.</summary>
    public static Genome Kind(string code)
    {
        var strands = ReadFounderStrands(code);
        return Genome.FromStrands(strands[0], strands[1], Catalogue);
    }

    /// <summary>The founder with some values replaced, each given as <c>LOCUS=value</c>, on both strands.</summary>
    public static Genome FounderWith(params string[] changes) =>
        Genome.FromStrands(Change(FounderStrands[0], changes), Change(FounderStrands[1], changes), Catalogue);

    /// <summary>A strand with some values replaced, each given as <c>LOCUS=value</c>.</summary>
    public static string Change(string strand, params string[] changes)
    {
        var pairs = strand.Split(' ');
        foreach (var change in changes)
        {
            var prefix = change[..(change.IndexOf('=') + 1)];
            pairs[Array.FindIndex(pairs, pair => pair.StartsWith(prefix, StringComparison.Ordinal))] = change;
        }

        return string.Join(' ', pairs);
    }

    internal static string[] ReadFounderStrands(string code)
    {
        using var json = JsonDocument.Parse(Read($"{code}.json"));
        return [.. json.RootElement.GetProperty("strands").EnumerateArray().Select(strand => strand.GetString()!)];
    }

    internal static string Read(string file) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", file));
}
