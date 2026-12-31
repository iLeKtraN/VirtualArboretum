using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Rules;
using VirtualArboretum.Plant.Core.State;
using VirtualArboretum.Plant.Core.Tests.Genetics;

namespace VirtualArboretum.Plant.Core.Tests.Life;

/// <summary>The genes of the plant language that shape a life (ADR 0039; contract/plant-language.md, sections 3 and 4).</summary>
public class LanguageTests
{
    private static readonly int[] Ages = [2, 6, 12, 17, 22, 30];

    [Fact]
    public void AnAnnualLivesTheSameWithTheNewGenesWrittenOut()
    {
        var (old, written) = (new TestLife(), new TestLife(TestShrub.AnnualWith()));
        foreach (var days in Ages)
        {
            old.Live(days, TestLife.WhenNeeded);
            written.Live(days, TestLife.WhenNeeded);
            Assert.Equal(old.Now.State.Write(), written.Now.State.Write());
        }

        Assert.Equal(old.Events, written.Events);
    }

    // The numbers of rules version 3, which had them for a growth form each (contract/plant-language.md, "How far it is").
    [Fact]
    public void WoodGivesTheShrubWhatItsGrowthFormGaveIt()
    {
        var (annual, shrub) = (Pattern(TestGenetics.Founder), Pattern(TestShrub.Founder));
        var before = CoreRules.Parse(TestLife.ReadRules(3)).GetGrowthForm("s").Perennial!;

        Assert.Equal((1, 1, null, null, null), (annual.DryingFactor, annual.StressRiseFactor, annual.LeavesBetween, annual.FrostStressLimit, annual.Rest));
        Assert.Equal(before.DryingFactor, shrub.DryingFactor, 10);
        Assert.Equal(before.StressRiseFactor, shrub.StressRiseFactor, 10);
        Assert.Equal(before.FrostStressLimit, shrub.FrostStressLimit);
        Assert.Equal(before.Rest, shrub.Rest);
        Assert.Equal(before.SpentFlowersPerBiologicalDay, shrub.SpentFlowersPerBiologicalDay, 0.0001);
        Assert.Equal(0.04, annual.SpentFlowersPerBiologicalDay);
        Assert.Equal(0.06, shrub.StageShares.Senescent.Share, 10);
        Assert.Equal(0.0021 * 0.95, shrub.NutrientsPerBiologicalDay, 0.0001);
    }

    [Fact]
    public void AFastPaceNeedsNoMoreFoodInADay()
    {
        var (slow, fast) = (Pattern(TestShrub.AnnualWith()), Pattern(TestShrub.AnnualWith("PACE=8.00")));
        Assert.Equal(slow.NutrientsPerBiologicalDay, fast.NutrientsPerBiologicalDay * 8, 10);
    }

    // Each gene by itself, so that any mix is a plant: no longer one switch for all.
    [Theory]
    [InlineData("CYC=3", 3)] // soft, and flowers three times
    [InlineData("WOD=1.00", 1)] // woody, and flowers once
    [InlineData("CYC=2 WOD=0.50 LFY=0.30", 2)]
    [InlineData("LFY=0.50", 1)]
    public void ALifeHoldsAsManyFloweringsAsItsGeneSays(string genes, int flowerings)
    {
        var plant = new TestLife(TestShrub.AnnualWith(genes.Split(' '))).Live(120, TestLife.WhenNeeded);

        Assert.False(plant.Now.IsAlive);
        Assert.Contains("old_age", plant.Events[^1].Detail);
        Assert.Equal(flowerings, plant.Events.Count(item => item.Detail?.Contains("\"to\":\"flowering\"") == true));
    }

    [Fact]
    public void ACrossOfFewAndManyFloweringsHasAWholeNumber()
    {
        var pattern = Pattern(Genome.FromStrands(Strand("CYC=1"), Strand("CYC=2"), TestShrub.Catalogue)); // 1.5 goes up
        Assert.Equal(0.85 / 2 * 12 / 17, pattern.StageShares.Flowering.Share, 10);
        Assert.NotNull(pattern.LeavesBetween);

        static string Strand(string gene) => TestShrub.AnnualWith(gene).CanonicalText.Split('\n')[1];
    }

    [Theory]
    [InlineData("HRD=0.00", null)]
    [InlineData("HRD=0.50", null)]
    [InlineData("HRD=0.60", 0.95)]
    [InlineData("HRD=1.00", 0.75)]
    public void HardinessSaysWhetherFrostCanKill(string gene, double? limit)
    {
        var found = Pattern(TestShrub.With(gene)).FrostStressLimit;
        Assert.Equal(limit is null, found is null);
        Assert.Equal(limit ?? 0, found ?? 0, 10);
    }

    // Colin, 2026-12-31: how fast flowers fade and what wakes a plant are genes.
    [Fact]
    public void FlowersLastAsLongAsTheGeneSays()
    {
        Assert.Equal(Spent("FDE=25") / 2, Spent("FDE=50"), 0.01);

        static double Spent(string gene) => new TestLife(TestShrub.AnnualWith(gene, "LONG=70"))
            .Live(19, TestLife.WhenNeeded).Now.State.Pruning.SpentFlowers;
    }

    [Fact]
    public void WarmthWakesAPlantByItsOwnGene()
    {
        Assert.Equal(new RestRules(SleepsBelow: 7, WakesAbove: 12.5, DryingFactor: 0.5), Pattern(TestShrub.With("WKE=5.5")).Rest);
        Assert.Null(Pattern(TestShrub.With("RST=0.0", "WKE=5.5")).Rest);
    }

    [Fact]
    public void NewBudsFollowAsFarAsTheGeneSays()
    {
        Assert.Equal(0, NewHeads("NBD=0.00"));
        Assert.InRange(NewHeads("NBD=0.50"), 0.1, NewHeads("NBD=1.00") - 0.1);

        static double NewHeads(string gene) => new TestLife(TestShrub.AnnualWith(gene, "LONG=70"))
            .Live(24, TestLife.Every(waterDays: 1, feedDays: 6, deadheadDays: 1)).Now.NewHeads;
    }

    [Fact]
    public void ABodyHasTheStemsAndNodesOfItsGenes()
    {
        var plain = Packet("WOD=0.00");
        Assert.Null(plain.Bush);
        Assert.Equal(plain.LeafPairs / 2, Packet("INT=2.00").LeafPairs, 0.6);
        Assert.InRange(Packet("BAS=5").Bush!.Stems, 3, 5);
        Assert.Equal(1, Packet("WOD=1.00").Bush!.Stems);

        static PlantLooks Packet(string gene) =>
            new PlantLife(TestShrub.AnnualWith(gene), 0, default, TestLife.Rules, TestLife.Rules, 9).DescribeSeed(new Environment.Fixed.FixedEnvironment()).Looks;
    }

    [Fact]
    public void AValueBelowZeroIsWrittenWithItsSign()
    {
        Assert.Equal(-1.25m, Phenotype.Express(TestShrub.With("GRV=-1.25")).GetValue("GRV"));
        Assert.Throws<FormatException>(() => TestShrub.With("GRV=-0.00"));
        Assert.Throws<FormatException>(() => TestShrub.With("GRV=+0.25"));
        Assert.Throws<FormatException>(() => TestShrub.With("GRV=-2.01"));
    }

    [Fact]
    public void ANameForAKindOfPlantIsNowhere()
    {
        Assert.DoesNotContain(TestShrub.Catalogue.Loci, locus => locus.Code == "GF");
        foreach (var text in new[] { TestLife.RulesJson, TestGenetics.Read("gene-catalogue.v0003.json") })
        {
            Assert.DoesNotContain("annual", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("shrub", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("tree", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    // It never had one planted by rules that know no growth forms.
    [Fact]
    public void AnOldShrubsGrowthFormIsRefused() =>
        Assert.Throws<NotSupportedException>(() => new TestLife(TestGenetics.FounderWith("GF=s")));

    private static LifePattern Pattern(Genome genome) => LifePattern.Of(TestLife.Rules, Phenotype.Express(genome));
}
