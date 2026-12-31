using System.Globalization;
using VirtualArboretum.Plant.Core.Genetics;

namespace VirtualArboretum.Plant.Core.Tests.Genetics;

/// <summary>Phase 3, criterion C6: seeds follow the rules of inheritance, and hidden traits stay as rare as Q1 and Q2 say.</summary>
public sealed class InheritanceTests
{
    private const int Many = 20_000;

    private static readonly GeneCatalogue Catalogue = TestGenetics.BreedingCatalogue;
    private static readonly string[] Kinds = ["annual-01", "annual-02", "annual-03", "annual-04", "annual-05", "annual-06", "annual-07"];

    [Fact]
    public void TheSameParentsAndSeedAlwaysGiveTheSameGenes()
    {
        var (white, amber) = (TestGenetics.Kind("annual-02"), TestGenetics.Kind("annual-03"));

        var child = Inheritance.Cross(white, amber, Catalogue, 42);

        Assert.Equal(child, Inheritance.Cross(white, amber, Catalogue, 42));
        Assert.NotEqual(child, Inheritance.Cross(white, amber, Catalogue, 43));
        Assert.StartsWith("VA1 C2\n", child.CanonicalText, StringComparison.Ordinal);
        Assert.Equal(child, Genome.Parse(child.CanonicalText, Catalogue));

        // Changing how a seed's genes are drawn would change every seed that isn't saved yet.
        Assert.Equal("E6EC3E73489C1C17", Convert.ToHexString(child.Hash.AsSpan())[..16]);
    }

    [Fact]
    public void EachParentGivesOneOfItsTwoAlleles()
    {
        // Red over yellow on both sides, and nothing else in play at this gene.
        var parent = Hybrid("FLC=R", "FLC=Y");

        var colours = Seeds(parent, parent).CountBy(seed => Phenotype.Express(seed).GetAllele("FLC").Symbol).ToDictionary();

        AssertShare(0.75, colours["R"]);
        AssertShare(0.25, colours["Y"]);
        Assert.InRange(colours.GetValueOrDefault("W"), 0, 5); // two rare changes at once
    }

    [Fact]
    public void GenesArePassedOnApartFromEachOther()
    {
        var parent = Hybrid("FLC=R FLD=S", "FLC=Y FLD=d");

        var yellowAndDouble = Seeds(parent, parent).Select(Phenotype.Express)
            .Count(plant => plant.GetAllele("FLC").Symbol == "Y" && plant.GetAllele("FLD").Symbol == "d");

        AssertShare(1 / 16.0, yellowAndDouble);
    }

    [Fact]
    public void GenesChangeAsOftenAsTheSizeOfTheChangeAllows()
    {
        var pure = Pure(TestGenetics.Kind("annual-02"));
        var loci = Catalogue.Loci;
        var changed = new int[loci.Count];
        var anyForm = 0;
        foreach (var seed in Seeds(pure, pure, 100_000))
        {
            var isForm = false;
            for (var i = 0; i < loci.Count; i++)
            {
                var (first, second) = seed.ValuesAt(i);
                var before = i < pure.Catalogue.Loci.Count ? pure.ValuesAt(i).Seed : loci[i].FromOlderParents;
                if (first != before || second != before)
                {
                    changed[i]++;
                    isForm |= loci[i] is DiscreteLocus;
                }
            }

            anyForm += isForm ? 1 : 0;
        }

        Assert.Equal(0, changed[IndexOf("GF")]);
        Assert.Equal(0, changed[IndexOf("PACE")]);
        AssertShare(1 / 250.0, changed[IndexOf("FLC")], 100_000);
        AssertShare(1 / 250.0, changed[IndexOf("SUN1")], 100_000);
        AssertShare(1 / 100.0, changed[IndexOf("LUMP")], 100_000);
        AssertShare(1 / 500.0, changed[IndexOf("IRI")], 100_000);
        AssertShare(1 / 1000.0, new[] { "LUM", "MIM", "TCH", "NFR", "MOOD", "THN" }.Sum(code => changed[IndexOf(code)]), 100_000);
        Assert.InRange(anyForm / 100_000.0, 0.06, 0.09); // about 1 in 13
    }

    [Fact]
    public void ASleepingTraitWakesInTwoStepsAndThenStaysAwake()
    {
        var primed = Both(TestGenetics.Kind("annual-02"), "IRI=p");
        var awake = Both(TestGenetics.Kind("annual-02"), "IRI=I LUM=L");

        var woken = Seeds(primed, primed, 40_000).Count(seed => Phenotype.Express(seed).HasTrait("IRI"));

        AssertShare(1 / 1000.0, woken, 40_000);
        Assert.All(Seeds(awake, awake, 5_000), seed => Assert.True(Phenotype.Express(seed) is var plant && plant.HasTrait("IRI") && plant.HasTrait("LUM")));
    }

    [Fact]
    public void ANudgeIsSmallAndStaysInItsRange()
    {
        var tallest = Both(TestGenetics.Kind("annual-02"), "HGT=150");
        var heights = Seeds(tallest, tallest).Select(seed => decimal.Parse(seed.ValuesAt(IndexOf("HGT")).Seed, CultureInfo.InvariantCulture)).ToList();

        Assert.Equal(150, heights.Max());
        Assert.InRange(heights.Min(), 150 - (3 * 6.5m) - 1, 149);
    }

    // A few days more or less would mean nothing to a plant that takes three years to flower (ADR 0037).
    [Fact]
    public void ANudgeOfAShrubsTimesIsAShareOfThem()
    {
        var shrub = TestShrub.Founder;
        var catalogue = TestShrub.Catalogue;
        var changed = Enumerable.Range(0, Many)
            .Select(number => (int)Phenotype.Express(Inheritance.Cross(shrub, shrub, catalogue, number)).GetValue("MAT"))
            .Where(days => days is not (1060 or 1080 or 1100)) // what it gets without a change
            .ToList();

        AssertShare(0.01, changed.Count);
        Assert.InRange(changed.Max(), 1110, 1160);
        Assert.InRange(changed.Min(), 1000, 1050);
    }

    [Fact]
    public void TheNextCatalogueBreedsAnnualsAsThisOneDoes()
    {
        var kinds = Array.ConvertAll(Kinds, TestGenetics.Kind);
        var otherHeights = 0;
        for (var number = 0; number < 5_000; number++)
        {
            var (one, other) = (kinds[number % 7], kinds[number / 7 % 7]);
            var now = Inheritance.Cross(one, other, Catalogue, number);
            var next = Inheritance.Cross(one, other, TestShrub.Catalogue, number);
            foreach (var locus in Catalogue.Loci.Where(locus => locus.Code is not ("GF" or "HGT")))
            {
                Assert.Equal(now.ValuesAt(IndexOf(locus.Code)), next.ValuesAt(NextIndexOf(locus.Code)));
            }

            // Its body is the one that annuals always had, and only a change of height is of another size (P2, P3).
            Assert.All(TestShrub.Catalogue.Loci.Skip(Catalogue.Loci.Count - 1), locus =>
                Assert.Equal((locus.FromOlderParents, locus.FromOlderParents), next.ValuesAt(NextIndexOf(locus.Code))));
            otherHeights += now.ValuesAt(IndexOf("HGT")) == next.ValuesAt(NextIndexOf("HGT")) ? 0 : 1;
        }

        Assert.InRange(otherHeights, 1, 100);

        static int NextIndexOf(string code) => TestShrub.Catalogue.Loci.TakeWhile(locus => locus.Code != code).Count();
    }

    [Fact]
    public void AShrubPassesOnWhatItHides()
    {
        var shrub = Phenotype.Express(TestShrub.Founder);
        Assert.Empty(shrub.Traits);
        Assert.Equal(("W", "S", "F", true), (shrub.GetAllele("FLC").Symbol, shrub.GetAllele("FLD").Symbol, shrub.GetAllele("LFC").Symbol, shrub.AcceptsOwnPollen));

        var seeds = Enumerable.Range(0, Many)
            .Select(number => Phenotype.Express(Inheritance.Cross(TestShrub.Founder, TestShrub.Founder, TestShrub.Catalogue, number))).ToList();
        AssertShare(0.25, seeds.Count(seed => seed.GetAllele("FLD").Symbol == "d"));
        AssertShare(0.25, seeds.Count(seed => seed.GetAllele("LFC").Symbol == "c"));
        AssertShare(0.25, seeds.Count(seed => !seed.AcceptsOwnPollen));
        Assert.All(seeds, seed => Assert.Equal(("Hi", 1m, 22m), (seed.GetAllele("KIN").Symbol, seed.GetValue("WOD"), seed.GetValue("CYC"))));
    }

    [Fact]
    public void StickyTrapsAreRareAmongFirstAnnualsOwnSeedlings()
    {
        var first = TestGenetics.Kind("annual-01");
        Assert.InRange(Seeds(first, first).Count(seed => Phenotype.Express(seed).HasTrait("CARN")), 0, Many / 800);

        // Under version 1 it was one in four, which is why there is a version 2 (Q1).
        var asBefore = Seeds(first, first).Count(seed =>
            Phenotype.Express(seed) is var plant && plant.GetAllele("LFC").Symbol == "c" && plant.GetAllele("GLD").Symbol == "g" && plant.GetValue("TRI") >= 0.7m);
        AssertShare(0.25, asBefore);
    }

    [Fact]
    public void HiddenTraitsStayRareThroughSixGenerations()
    {
        const int trials = 3_000;
        var kinds = Array.ConvertAll(Kinds, TestGenetics.Kind);
        var fromFounders = CountHidden(1);
        var later = CountHidden(6);

        Assert.InRange(fromFounders, 0, trials / 300);
        Assert.InRange(later, trials / 250, trials / 50); // about 1 in 100

        int CountHidden(int generations) => Enumerable.Range(0, trials).AsParallel().Count(number =>
        {
            var random = new Random(number); // only to choose parents
            return Phenotype.Express(Bred(generations)).Traits.Count > 0;

            Genome Bred(int left) => left == 0 ? kinds[random.Next(kinds.Length)] : Inheritance.Cross(Bred(left - 1), Bred(left - 1), Catalogue, random.NextInt64());
        });
    }

    [Fact]
    public void RejectingOwnPollenIsHiddenUntilBothParentsPassItOn()
    {
        var white = TestGenetics.Kind("annual-02"); // written before there was a gene for it
        Assert.True(Phenotype.Express(white).AcceptsOwnPollen);

        var child = Inheritance.Cross(white, white, Catalogue, 1);
        var lines = child.CanonicalText.Split('\n');
        var carrier = Genome.FromStrands(TestGenetics.Change(lines[1], "SLF=A"), TestGenetics.Change(lines[2], "SLF=r"), Catalogue);

        Assert.True(Phenotype.Express(child).AcceptsOwnPollen);
        Assert.True(Phenotype.Express(carrier).AcceptsOwnPollen);
        AssertShare(0.25, Seeds(carrier, carrier).Count(seed => !Phenotype.Express(seed).AcceptsOwnPollen));
        AssertShare(1 / 250.0, Seeds(white, white).Count(seed => seed.ValuesAt(IndexOf("SLF")) != ("A", "A")));
    }

    [Fact]
    public void NoSeedIsBredUnderTheFirstVersion()
    {
        var parent = TestGenetics.Founder;
        Assert.Throws<ArgumentException>(() => Inheritance.Cross(parent, parent, TestGenetics.Catalogue, 1));
    }

    private static int IndexOf(string code) => Catalogue.Loci.TakeWhile(locus => locus.Code != code).Count();

    private static IEnumerable<Genome> Seeds(Genome seedParent, Genome pollenParent, int count = Many) =>
        Enumerable.Range(0, count).AsParallel().AsOrdered().Select(number => Inheritance.Cross(seedParent, pollenParent, Catalogue, number));

    private static Genome Pure(Genome genome)
    {
        var strand = genome.CanonicalText.Split('\n')[1];
        return Genome.FromStrands(strand, strand, genome.Catalogue);
    }

    private static Genome Both(Genome genome, string changes) => With(Pure(genome), changes, changes);

    private static Genome Hybrid(string seedChanges, string pollenChanges) => With(Pure(TestGenetics.Kind("annual-02")), seedChanges, pollenChanges);

    private static Genome With(Genome genome, string seedChanges, string pollenChanges)
    {
        var lines = genome.CanonicalText.Split('\n');
        return Genome.FromStrands(TestGenetics.Change(lines[1], seedChanges.Split(' ')), TestGenetics.Change(lines[2], pollenChanges.Split(' ')), genome.Catalogue);
    }

    // Within five standard deviations, so with fixed seeds a pass stays a pass and a wrong rate fails.
    private static void AssertShare(double expected, int count, int of = Many) =>
        Assert.InRange(count, (expected * of) - Slack(expected, of), (expected * of) + Slack(expected, of));

    private static double Slack(double share, int of) => 5 * Math.Sqrt(of * share * (1 - share));
}
