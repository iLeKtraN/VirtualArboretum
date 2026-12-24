using VirtualArboretum.Plant.Core.Genetics;

namespace VirtualArboretum.Plant.Core.Tests.Genetics;

public class GeneCatalogueTests
{
    [Fact]
    public void VersionOneIsRead()
    {
        var catalogue = TestGenetics.Catalogue;

        Assert.Equal(1, catalogue.Version);
        Assert.Equal(45, catalogue.Loci.Count);
        Assert.Equal(22, catalogue.Traits.Count);
        Assert.Equal("PACE", catalogue.Loci[0].Code);
        Assert.Equal("RBL2", catalogue.Loci[^1].Code);
    }

    [Fact]
    public void LociKeepTheirMeaning()
    {
        var pace = Assert.IsType<ContinuousLocus>(TestGenetics.Catalogue.GetLocus("PACE"));
        Assert.Equal((0.25m, 32m, 2), (pace.Minimum, pace.Maximum, pace.Decimals));

        var iridescence = Assert.IsType<DiscreteLocus>(TestGenetics.Catalogue.GetLocus("IRI"));
        Assert.Equal(["I", "p", "0"], iridescence.Alleles.OrderBy(allele => allele.DominanceRank).Select(allele => allele.Symbol));
        Assert.Equal((LocusRole.Latent, true), (iridescence.Role, iridescence.IsSomatic));
        Assert.False(pace.IsSomatic);
        Assert.Equal([false, true, true], iridescence.Alleles.OrderBy(allele => allele.DominanceRank).Select(allele => allele.IsSilent));
    }

    [Fact]
    public void LociAreInSortOrderWhateverTheFileOrder()
    {
        var catalogue = GeneCatalogue.Parse(Json(Discrete("B", 20) + "," + Discrete("A", 10)));

        Assert.Equal(["A", "B"], catalogue.Loci.Select(locus => locus.Code));
    }

    [Fact]
    public void UnknownLocusIsRefused() =>
        Assert.Throws<KeyNotFoundException>(() => TestGenetics.Catalogue.GetLocus("NOPE"));

    public static TheoryData<string, string> BadCatalogues => new()
    {
        { "{", "Gene catalogue" },
        { "{}", "Gene catalogue" },
        { """{ "format_version": 2, "version": 1, "loci": [], "traits": [] }""", "format version 2" },
        { """{ "format_version": 1, "version": 1, "loci": 5, "traits": [] }""", "Gene catalogue" },
        { Json(Discrete("A", 10) + "," + Discrete("A", 20)), "locus A appears more than once" },
        { Json(Discrete("A", 10) + "," + Discrete("B", 10)), "sort order 10 appears more than once" },
        { Json("""{ "code": "A", "name": "A", "kind": "odd", "role": "ordinary", "somatic": true, "sort_order": 10 }"""), "unknown kind" },
        { Json(Discrete("A", 10).Replace("ordinary", "odd")), "unknown role" },
        { Json(Discrete("A", 10)).Replace("0.05", "1.5"), "somatic_sport_per_plant_life must be from 0 to 1" },
        { Json("""{ "code": "A", "name": "A", "kind": "discrete", "role": "ordinary", "somatic": true, "sort_order": 10, "alleles": [] }"""), "no alleles" },
        { Json("""{ "code": "A", "name": "A", "kind": "continuous", "role": "ordinary", "somatic": true, "sort_order": 10, "range": { "min": 1, "max": 1, "decimals": 0 } }"""), "empty range" },
        { Json(Discrete("A", 10), """{ "locus": "B", "allele": "x" }"""), "unknown locus B" },
        { Json(Discrete("A", 10), """{ "locus": "A", "allele": "z" }"""), "unknown allele A=z" },
        { Json(Discrete("A", 10), """{ "locus": "A", "min": 0.5 }"""), "needs an allele" },
    };

    [Theory]
    [MemberData(nameof(BadCatalogues))]
    public void BadCatalogueIsRefusedWithTheReason(string json, string reason) =>
        Assert.Contains(reason, Assert.Throws<FormatException>(() => GeneCatalogue.Parse(json)).Message);

    private static string Discrete(string code, int sortOrder) =>
        $$"""{ "code": "{{code}}", "name": "{{code}}", "kind": "discrete", "role": "ordinary", "somatic": true, "sort_order": {{sortOrder}}, "alleles": [{ "symbol": "x", "name": "X", "rank": 10 }] }""";

    private static string Json(string loci, string? requirement = null)
    {
        var traits = requirement is null ? "" : $$"""{ "code": "T", "name": "T", "mechanism": "compound", "effect_phase": 1, "requires": [{{requirement}}] }""";
        return $$"""{ "format_version": 1, "version": 1, "loci": [{{loci}}], "traits": [{{traits}}], "tuning": { "somatic_sport_per_plant_life": 0.05, "latent_activation_share_of_sports": 0.02 } }""";
    }
}
