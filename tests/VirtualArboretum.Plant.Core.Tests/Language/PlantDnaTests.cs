using VirtualArboretum.Environment.Fixed;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.State;
using VirtualArboretum.Plant.Core.Tests.Genetics;
using VirtualArboretum.Plant.Core.Tests.Life;

namespace VirtualArboretum.Plant.Core.Tests.Language;

/// <summary>What a plant's DNA says of it (contract/plant-language.md, sections 1 to 5).</summary>
public class PlantDnaTests
{
    private static readonly string[] Hidden =
    [
        "CARN", "FRM", "FRS", "FRSD", "IRI", "IRII", "LUM", "LUMH", "LUMI", "LUMP", "MIM", "MIMF", "MNB", "MOOD", "MOODH", "NFR", "NFRI", "POD", "SUN",
        "TCH", "TCHS", "THN", "THNL", "XSP", "XSPH",
    ];

    [Fact]
    public void AnOldGenomeIsReadAsTheCatalogueReadsIt()
    {
        var (old, written) = (Dna(new TestLife().Live(1)), Dna(new TestLife(TestShrub.AnnualWith()).Live(1)));
        Assert.Equal(old.Genes, written.Genes);
        Assert.Equal((40.0, 0.6, "opposite", 1.0, "red", 99.0), (old.Genes["BRA"], old.Genes["BRP"], old.Genes["PHY"], old.Genes["LFN"], old.Genes["FLC"], old.Genes["LCH"]));
    }

    // Only what shows: no gene for its future, none that nobody has found, and no piece of one.
    [Fact]
    public void WhatIsHiddenStaysHidden()
    {
        var genes = Dna(new TestLife(TestGenetics.FounderWith("MNB=M", "SUN1=s")).Live(1)).Genes;
        Assert.DoesNotContain(genes.Keys, code => code is "HGT" or "MAT" or "LONG" or "PACE" or "CYC" or "KIN" or "SLF" or "SUN1" or "PODA" or "STF" or "RBL1");
        Assert.Equal(Hidden, genes.Where(gene => gene.Value is null).Select(gene => gene.Key));
    }

    [Fact]
    public void AFoundTraitComesWithItsStrength()
    {
        var life = new TestLife(TestGenetics.FounderWith("LUM=L", "LUMH=0.40", "LUMP=p", "PODA=r", "PODD=d")).Live(1)
            .With(state => state with { DiscoveredTraits = ["LUM", "PODR"] });
        var genes = Dna(life).Genes;
        Assert.Equal((true, 0.4, "pulsing", "rattling"), (genes["LUM"], genes["LUMH"], genes["LUMP"], genes["POD"]));
        Assert.Null(genes["MIM"]);
    }

    [Fact]
    public void FlowersCanBeHeldBack()
    {
        var dna = Dna(new TestLife().Live(1));
        var held = dna.WithoutFlowers().Genes;
        Assert.False(dna.HasBudded);
        Assert.Equal(dna.Genes.Keys, held.Keys);
        Assert.Equal(["FLC", "FLD", "FLN", "FLZ", "PTN"], held.Where(gene => gene.Value is null).Select(gene => gene.Key).Except(Hidden));
    }

    [Fact]
    public void ItGrowsNodeByNodeAndNeverBack()
    {
        var life = new TestLife();
        var before = Dna(life);
        Assert.Equal(new DnaState(0, 0, 1, null, null, 1, 0, 0), before.State);
        for (var day = 1; life.Now.IsAlive; day++)
        {
            life.Live(day); // and nobody cares for it
            var now = Dna(life);
            Assert.InRange(now.State.Nodes, before.State.Nodes, 6.5);
            Assert.Equal(now.State.Nodes > 2 ? 2 : null, now.State.BranchesFrom);
            before = now;
        }

        var grown = Dna(new TestLife().Live(22, TestLife.WhenNeeded));
        Assert.Equal((6.5, 1, 1), (grown.State.Nodes, grown.State.FloweringStems, grown.State.Stems)); // 65 cm
        Assert.True(grown.HasBudded);
    }

    // The tips stay the same for a whole flowering, so the heads stay where they are.
    [Fact]
    public void AStemThatGrowsInFlowerWaitsForTheNextOne()
    {
        var life = new TestLife(TestShrub.With("RST=0.0"));
        var flowerings = new Dictionary<int, HashSet<int>>();
        for (var day = 1; day < 500; day++)
        {
            var (dna, looks) = (Dna(life.Live(day, TestLife.WhenNeeded)), life.Look());
            Assert.Equal(looks.Flowers.Buds > 0, dna.State.FloweringStems is not null);
            Assert.True(dna.State.FloweringStems is null || (dna.State.FloweringStems <= dna.State.Stems && dna.State.Nodes == 13));
            if (dna.State.FloweringStems is { } stems)
            {
                flowerings.TryAdd(life.Now.State.Development.Cycle, []);
                flowerings[life.Now.State.Development.Cycle].Add(stems);
            }
        }

        Assert.True(flowerings.Count > 5);
        Assert.All(flowerings.Values, stems => Assert.Single(stems));
        Assert.True(flowerings.Values.Last().Single() > flowerings.Values.First().Single());
    }

    [Theory]
    [InlineData("EVG=0.00", 0, 1)]
    [InlineData("EVG=0.75", 1, 0.25)]
    public void AsleepItKeepsAsManyLeavesAsItsGeneSays(string gene, double leafSize, double fallen)
    {
        var life = new TestLife(TestShrub.With(gene)).Live(40, TestLife.WhenNeeded)
            .With(state => state with { Dormancy = new PlantDormancy(DormancyReason.Winter, default) });
        var state = Dna(life).State;
        Assert.Equal((leafSize, fallen, null), (state.LeafSize, state.LeavesFallen, state.FloweringStems));
    }

    [Fact]
    public void AMutatedBranchHasItsOwnGenesUntilItIsCut()
    {
        var seed = TestLife.SeedWithSport(TestGenetics.Founder, sport => sport.LocusCode == "FLC");
        var life = new TestLife(seed: seed).Live(24, TestLife.WhenNeeded);
        var dna = Dna(life);
        Assert.Matches(@"^1/[123]\.0$", dna.Branch!.Path);
        Assert.NotEqual(dna.Genes["FLC"], dna.Branch.Genes!["FLC"]);
        Assert.Equal(dna.Genes.Keys, dna.Branch.Genes.Keys);

        life.With(state => state with { Pruning = state.Pruning with { RemovedBranches = [SportBranch.OnlyKey] } });
        Assert.Equal(dna.Branch with { Genes = null }, Dna(life).Branch);
    }

    private static PlantDna Dna(TestLife life) => life.ReadDna();
}
