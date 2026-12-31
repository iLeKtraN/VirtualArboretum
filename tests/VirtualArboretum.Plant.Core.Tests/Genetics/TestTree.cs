using VirtualArboretum.Plant.Core.Genetics;

namespace VirtualArboretum.Plant.Core.Tests.Genetics;

/// <summary>The first tree (ADR 0043), which waits in <c>founders/next/</c>, and the catalogue it is written under, which is also the one that seeds are bred under now.</summary>
internal static class TestTree
{
    public static GeneCatalogue Catalogue { get; } = GeneCatalogue.Parse(TestGenetics.Read("gene-catalogue.v0004.json"));

    public static Genome Genome { get; } = FromFile();

    /// <summary>The tree with other values, on both strands or as <c>first/second</c>.</summary>
    public static Genome With(params string[] genes) => Write("goldenbough-01", genes);

    /// <summary>The first shrub written under this catalogue, with other values.</summary>
    public static Genome ShrubWith(params string[] genes) => Write("shrub-01", genes);

    private static Genome FromFile()
    {
        var strands = TestGenetics.ReadFounderStrands("goldenbough-01");
        return Genome.FromStrands(strands[0], strands[1], Catalogue);
    }

    private static Genome Write(string founder, string[] genes)
    {
        var strands = TestGenetics.ReadFounderStrands(founder).Select((strand, index) =>
        {
            var values = strand.Split(' ').Select(gene => gene.Split('=')).ToDictionary(gene => gene[0], gene => gene[1]);
            foreach (var gene in genes.Select(gene => gene.Split('=')))
            {
                values[gene[0]] = gene[1].Split('/') is [_, var second] ? (index == 0 ? gene[1].Split('/')[0] : second) : gene[1];
            }

            return string.Join(' ', Catalogue.Loci.Select(locus => $"{locus.Code}={values.GetValueOrDefault(locus.Code) ?? locus.FromOlderParents}"));
        }).ToArray();
        return Genome.FromStrands(strands[0], strands[1], Catalogue);
    }
}
