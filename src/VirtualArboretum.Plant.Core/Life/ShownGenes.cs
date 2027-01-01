using System.Collections.Immutable;
using VirtualArboretum.Plant.Core.Genetics;

namespace VirtualArboretum.Plant.Core.Life;

/// <summary>Reads the genes that show off a phenotype (contract/plant-language.md, sections 2 and 5).</summary>
internal static class ShownGenes
{
    // A genome from before the language lacks these and is read with the value beside them, which describes the plants there were then.
    private static readonly (string Code, double Usual)[] Numbers =
    [
        ("THK", 0.02), ("WOD", 0), ("BRP", 0.6), ("BRA", 40), ("BLR", 0.4), ("API", 0.5), ("GRV", 0.25), ("LEN", 20),
        ("LFL", 6), ("LFW", 0.45), ("LFN", 1), ("LOB", 0), ("LFT", 0), ("LFP", 60), ("LVS", 1),
        ("FLN", 0.7), ("FLZ", 5), ("PTN", 5),
        ("LCH", 99), ("LCT", 99), ("BKC", 27), ("SWL", 0), ("SWP", 0),
    ];

    private static readonly (string Code, string Usual)[] Words = [("PHY", "opposite"), ("ORT", "flower"), ("ORN", "none"), ("ORB", "none"), ("ORU", "none"), ("ORF", "none")];

    private static readonly string[] Whole = ["LFN", "PTN"];

    private static readonly string[] OldWords = ["FLC", "FLD", "LFC", "GLD"];

    // What a found trait shows, and the genes for how strong it is.
    private static readonly (string Trait, string Key, object Shows, string[] Strengths)[] Hidden =
    [
        ("CARN", "CARN", true, []),
        ("LUM", "LUM", true, ["LUMH", "LUMI", "LUMP"]),
        ("MIME", "MIM", "eye_spots", ["MIMF"]),
        ("MIMB", "MIM", "bee", ["MIMF"]),
        ("MIMM", "MIM", "moth_wing", ["MIMF"]),
        ("TCH", "TCH", true, ["TCHS"]),
        ("NFR", "NFR", true, ["NFRI"]),
        ("MOOD", "MOOD", true, ["MOODH"]),
        ("THN", "THN", true, ["THNL"]),
        ("IRI", "IRI", true, ["IRII"]),
        ("XSP", "XSP", true, ["XSPH"]),
        ("MNB", "MNB", true, []),
        ("FRS", "FRS", true, ["FRSD"]),
        ("SUN", "SUN", true, []),
        ("PODR", "POD", "rattling", []),
        ("PODX", "POD", "popping", []),
        ("FRMW", "FRM", "weeping", []),
        ("FRMK", "FRM", "corkscrew", []),
    ];

    private static readonly string[] OfFlowers = ["FLN", "FLZ", "PTN", "FLC", "FLD", "IRI", "IRII", "MNB"];

    public static ImmutableSortedDictionary<string, object?> Of(Phenotype phenotype, ImmutableArray<string> discoveredTraits)
    {
        var genes = ImmutableSortedDictionary.CreateBuilder<string, object?>(StringComparer.Ordinal);
        foreach (var (code, usual) in Numbers)
        {
            var value = phenotype.FindValue(code) is { } found ? (double)found : usual;
            genes[code] = Whole.Contains(code) ? Math.Round(value, MidpointRounding.AwayFromZero) : value;
        }

        foreach (var (code, usual) in Words)
        {
            genes[code] = phenotype.FindAllele(code) is { } allele ? WordOf(allele) : usual;
        }

        foreach (var code in OldWords)
        {
            genes[code] = WordOf(phenotype.GetAllele(code));
        }

        genes["TRI"] = (double)phenotype.GetValue("TRI");
        foreach (var (trait, key, shows, strengths) in Hidden)
        {
            var isFound = phenotype.HasTrait(trait) && discoveredTraits.Contains(trait);
            foreach (var code in strengths.Prepend(key))
            {
                genes.TryAdd(code, null);
                if (isFound)
                {
                    genes[code] = code == key ? shows : code == "LUMP" ? WordOf(phenotype.GetAllele(code)) : (double)phenotype.GetValue(code);
                }
            }
        }

        return genes.ToImmutable();
    }

    public static ImmutableSortedDictionary<string, object?> WithoutFlowers(IReadOnlyDictionary<string, object?> genes) =>
        genes.ToImmutableSortedDictionary(gene => gene.Key, gene => OfFlowers.Contains(gene.Key) ? null : gene.Value, StringComparer.Ordinal);

    /// <summary>What a plant with ripe pods, or with buds, tells of its flowers: where they are, and how large.</summary>
    public static ImmutableSortedDictionary<string, object?> WithPodsOnly(IReadOnlyDictionary<string, object?> genes) =>
        WithoutFlowers(genes).SetItem("FLN", genes["FLN"]).SetItem("FLZ", genes["FLZ"]);

    private static string WordOf(Allele allele) => allele.Name.ToLowerInvariant();
}
