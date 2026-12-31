using VirtualArboretum.Plant.Core.Genetics;

namespace VirtualArboretum.Plant.Core.Tests.Genetics;

/// <summary>The first tree as ADR 0043 describes it, and the catalogue it is written under, which is also the one that seeds are bred under now.</summary>
internal static class TestTree
{
    private static readonly string[] Genes =
    [
        "PACE=4.00", "MAT=3500/3700", "LONG=58500/61500", "HGT=780/820", "VIG=0.85", "DRT=0.90", "NUT=0.20", "FLC=Y/W",
        "FLD=S", "LFC=F", "TRI=0.10", "FRM=N/w", "STF=S/f", "SLF=A", "PHY=A", "BRP=0.85",
        "BRA=52", "BLR=0.62", "API=0.35", "GRV=0.45", "THK=0.040", "LFL=55.0", "LFW=0.50", "LFN=9",
        "LFP=55", "LVS=1.00", "FLN=0.70", "FLZ=14.0", "INT=4.00", "BAS=1", "CLR=0.30", "CYC=16",
        "LFY=0.75", "FDE=550", "HFF=0.40", "NFF=0.60",
    ];

    public static GeneCatalogue Catalogue { get; } = GeneCatalogue.Parse(TestGenetics.Read("gene-catalogue.v0004.json"));

    public static Genome Genome { get; } = With();

    /// <summary>The tree with other values, on both strands or as <c>first/second</c>.</summary>
    public static Genome With(params string[] genes) => Write([.. Genes, .. genes]);

    /// <summary>The first shrub written under this catalogue, with other values.</summary>
    public static Genome ShrubWith(params string[] genes) => Write(genes);

    private static Genome Write(string[] genes)
    {
        var strands = TestGenetics.ReadFounderStrands("shrub-01").Select((strand, index) =>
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
