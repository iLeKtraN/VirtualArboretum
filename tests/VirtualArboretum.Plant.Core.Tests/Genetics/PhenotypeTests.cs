using VirtualArboretum.Plant.Core.Genetics;

namespace VirtualArboretum.Plant.Core.Tests.Genetics;

public class PhenotypeTests
{
    private static readonly Phenotype Founder = Phenotype.Express(TestGenetics.Founder);

    [Theory]
    [InlineData("GF", "Annual")]
    [InlineData("FLC", "Red")]
    [InlineData("FLD", "Single")]
    [InlineData("LFC", "Cupped")]
    [InlineData("GLD", "Plain")]
    [InlineData("LUM", "Silent")]
    [InlineData("FRM", "Upright")]
    public void FounderShowsItsDominantAlleles(string locus, string name) =>
        Assert.Equal(name, Founder.GetAllele(locus).Name);

    // ADR 0014's table, and the values ADR 0020's care rates were checked with.
    [Theory]
    [InlineData("PACE", "1.00")]
    [InlineData("MAT", "77.5")]
    [InlineData("LONG", "42.5")]
    [InlineData("HGT", "65")]
    [InlineData("VIG", "0.525")]
    [InlineData("DRT", "0.45")]
    [InlineData("NUT", "0.475")]
    [InlineData("TRI", "0.76")]
    public void FounderBlendsItsContinuousValues(string locus, string value) =>
        Assert.Equal(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture), Founder.GetValue(locus));

    [Fact]
    public void OnlyPlantsOfOneGenusCross()
    {
        var (shrub, annual, other) = (Phenotype.Express(TestShrub.Founder), Phenotype.Express(TestGenetics.Founder), Phenotype.Express(TestGenetics.Kind("annual-02")));
        Assert.True(annual.CanCrossWith(other));
        Assert.True(shrub.CanCrossWith(shrub));
        Assert.False(shrub.CanCrossWith(annual));
        Assert.False(annual.CanCrossWith(shrub));
    }

    [Fact]
    public void FounderCarriesNoTraitInFull() => Assert.Empty(Founder.Traits);

    [Fact]
    public void StrandOrderDoesNotChangeWhatShows()
    {
        var swapped = Phenotype.Express(
            Genome.FromStrands(TestGenetics.FounderStrands[1], TestGenetics.FounderStrands[0], TestGenetics.Catalogue));

        Assert.Equal("Red", swapped.GetAllele("FLC").Name);
        Assert.Equal(0.525m, swapped.GetValue("VIG"));
    }

    [Fact]
    public void FounderIsOneSportFromStickyTraps()
    {
        var sport = Phenotype.Express(Genome.FromStrands(
            TestGenetics.Change(TestGenetics.FounderStrands[0], "GLD=g"), TestGenetics.FounderStrands[1], TestGenetics.Catalogue));

        Assert.Equal(["CARN"], sport.Traits.Select(trait => trait.Code));
    }

    [Theory]
    [InlineData("TRI=0.70", true)] // the limit is included
    [InlineData("TRI=0.69", false)]
    public void StickyTrapsNeedHairyLeaves(string hairs, bool expected) =>
        Assert.Equal(expected, Phenotype.Express(TestGenetics.FounderWith("GLD=g", hairs)).HasTrait("CARN"));

    [Fact]
    public void OneActiveAlleleIsEnoughForALatentTrait()
    {
        var glowing = Phenotype.Express(Genome.FromStrands(
            TestGenetics.FounderStrands[0], TestGenetics.Change(TestGenetics.FounderStrands[1], "LUM=L"), TestGenetics.Catalogue));

        Assert.True(glowing.HasTrait("LUM"));
        Assert.Equal(0.45m, glowing.GetValue("LUMI"));
    }

    [Fact]
    public void PrimedAlleleStaysHidden() =>
        Assert.False(Phenotype.Express(TestGenetics.FounderWith("RES=p")).HasTrait("RES"));

    [Fact]
    public void RecessivePiecesNeedBothLoci()
    {
        Assert.False(Phenotype.Express(TestGenetics.FounderWith("SUN1=s")).HasTrait("SUN"));
        Assert.True(Phenotype.Express(TestGenetics.FounderWith("SUN1=s", "SUN2=s")).HasTrait("SUN"));
    }

    [Theory]
    [InlineData("LUM=L", "LUM")]
    [InlineData("MIM=B", "MIMB")]
    [InlineData("PODA=r PODD=d", "PODR")]
    [InlineData("PODA=x PODD=d", "PODX")]
    [InlineData("FRM=k STF=f", "FRMK")]
    [InlineData("RBL1=b RBL2=b", "RBL")]
    public void EachVariantIsItsOwnTrait(string changes, string trait) =>
        Assert.Equal([trait], Phenotype.Express(TestGenetics.FounderWith(changes.Split(' '))).Traits.Select(found => found.Code));

    [Fact]
    public void AskingForTheWrongKindOfLocusIsRefused()
    {
        Assert.Throws<KeyNotFoundException>(() => Founder.GetAllele("VIG"));
        Assert.Throws<KeyNotFoundException>(() => Founder.GetValue("FLC"));
    }
}
