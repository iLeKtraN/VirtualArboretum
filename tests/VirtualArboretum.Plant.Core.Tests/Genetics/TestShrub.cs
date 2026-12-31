using VirtualArboretum.Plant.Core.Genetics;

namespace VirtualArboretum.Plant.Core.Tests.Genetics;

/// <summary>The first shrub, and the catalogue it is written under, which is also the one that seeds are bred under now (ADR 0037).</summary>
internal static class TestShrub
{
    public static GeneCatalogue Catalogue { get; } = GeneCatalogue.Parse(TestGenetics.Read("gene-catalogue.v0003.json"));

    public static Genome Founder { get; } =
        Genome.FromStrands(TestGenetics.ReadFounderStrands("shrub-01")[0], TestGenetics.ReadFounderStrands("shrub-01")[1], Catalogue);

    /// <summary>The shrub with other values on both strands.</summary>
    public static Genome With(params string[] genes) => Change(TestGenetics.ReadFounderStrands("shrub-01"), genes);

    /// <summary>The first annual, written with every gene of the plant language, and with other values on both strands.</summary>
    public static Genome AnnualWith(params string[] genes) => Change(
        [.. TestGenetics.ReadFounderStrands("annual-01").Select(strand => string.Join(' ',
            [.. strand.Split(' ').Where(gene => gene != "GF=a"), .. Catalogue.Loci.Where(locus => !strand.Contains(locus.Code + "=")).Select(locus => $"{locus.Code}={locus.FromOlderParents}")]))],
        genes);

    private static Genome Change(string[] strands, string[] genes)
    {
        var changed = Array.ConvertAll(strands, strand => string.Join(' ', strand.Split(' ')
            .Select(gene => genes.FirstOrDefault(other => other.StartsWith(gene[..(gene.IndexOf('=') + 1)], StringComparison.Ordinal)) ?? gene)));
        return Genome.FromStrands(changed[0], changed[1], Catalogue);
    }
}
