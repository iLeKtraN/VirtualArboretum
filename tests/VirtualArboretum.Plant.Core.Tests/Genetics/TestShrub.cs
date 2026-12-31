using VirtualArboretum.Plant.Core.Genetics;

namespace VirtualArboretum.Plant.Core.Tests.Genetics;

/// <summary>The first shrub, and the catalogue it is written under, which is also the one that seeds are bred under now (ADR 0037).</summary>
internal static class TestShrub
{
    public static GeneCatalogue Catalogue { get; } = GeneCatalogue.Parse(TestGenetics.Read("gene-catalogue.v0003.json"));

    public static Genome Founder { get; } =
        Genome.FromStrands(TestGenetics.ReadFounderStrands("shrub-01")[0], TestGenetics.ReadFounderStrands("shrub-01")[1], Catalogue);
}
