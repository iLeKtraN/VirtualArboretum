using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Rules;
using VirtualArboretum.Plant.Core.Tests.Genetics;
using static VirtualArboretum.Plant.Core.Tests.Life.TestLife;

namespace VirtualArboretum.Plant.Core.Tests.Life;

public class IndividualityTests
{
    private static readonly Individuality[] Many = [.. Enumerable.Range(0, 50_000).Select(seed => Individuality.Draw(seed, 0.05))];

    // What Colin chose in ADR 0025, 2B: for 65 cm, 9 plants in 10 between about 60 and 70.
    [Fact]
    public void FactorsSpreadAsAgreed()
    {
        Func<Individuality, double>[] picks = [one => one.Height, one => one.Maturity, one => one.Longevity];
        Assert.All(picks, pick =>
        {
            var all = Many.Select(pick).Order().ToArray();
            Assert.Equal(1, all.Average(), 0.001);
            Assert.Equal(0.05, Math.Sqrt(all.Average(value => (value - 1) * (value - 1))), 0.001);
            Assert.InRange(all[0], 0.85, 0.87);
            Assert.InRange(all[^1], 1.13, 1.15);
            Assert.Equal(0.917, all[all.Length / 20], 0.005);
        });
    }

    [Fact]
    public void TheThreeAreDrawnApart()
    {
        Assert.InRange(Many.Average(one => (one.Height - 1) * (one.Maturity - 1)) / (0.05 * 0.05), -0.03, 0.03);
        Assert.InRange(Many.Average(one => (one.Maturity - 1) * (one.Longevity - 1)) / (0.05 * 0.05), -0.03, 0.03);
        Assert.InRange(Many.Average(one => (one.Height - 1) * (one.Longevity - 1)) / (0.05 * 0.05), -0.03, 0.03);
    }

    [Fact]
    public void ItShowsInHowAPlantLives()
    {
        const int Seed = 5;
        var one = Individuality.Draw(Seed, RealRules.Individuality.Spread);
        var usual = Every(2, 7);
        var (typical, real) = (new TestLife().Live(60, usual), new TestLife(rules: RealRules, seed: Seed).Live(60, usual));

        double Flowers(TestLife life) => life.DayOf("stage_changed", "\"to\":\"flowering\"");
        double Lasts(TestLife life) => life.DayOf("died") - Flowers(life);
        Assert.Equal(Flowers(typical) * one.Maturity, Flowers(real), 1.0); // growth rests at night
        Assert.Equal(Lasts(typical) * one.Longevity, Lasts(real), 1.0);

        var tall = new TestLife(rules: RealRules, seed: Seed).Live(Flowers(real) + 5, usual).Look();
        Assert.Equal(65 * one.Height, tall.HeightCm, 0.5);
    }

    [Fact]
    public void TheSameSeedGivesTheSameLifeAndAnotherADifferentOne()
    {
        TestLife Live(long seed) => new TestLife(rules: RealRules, seed: seed).Live(60, Every(2, 7));

        Assert.Equal(Live(1).Events, Live(1).Events);
        Assert.NotEqual(Live(1).DayOf("died"), Live(2).DayOf("died"));
    }

    [Fact]
    public void ThePacketDescribesTheKindAndNotThisPlant()
    {
        var packet = new TestLife(rules: RealRules, seed: 5).DescribeSeed();
        Assert.Equal(65, packet.Looks.HeightCm);
        Assert.Equal(new TestLife().DescribeSeed().LifeDays, packet.LifeDays);
    }

    // SPEC §6.5: every plant of the kind fits in it, and another height gives the same one.
    [Theory]
    [InlineData("HGT=130", 110, 150)]
    [InlineData("HGT=131", 110, 160)]
    [InlineData("HGT=65", 55, 75)]
    [InlineData("HGT=64", 50, 75)]
    public void ThePacketTellsARangeOfHeights(string height, int from, int to)
    {
        var packet = new TestLife(TestShrub.AnnualWith(height), rules: RealRules).DescribeSeed();
        Assert.Equal((new HeightRange(from, to), false), (packet.GrowsToCm, packet.GrowsOnAfterFlowering));
    }

    [Fact]
    public void ThePacketOfAPlantThatGrowsOnSaysSo()
    {
        var packet = new TestLife(TestTree.Genome, rules: RealRules).DescribeSeed();
        Assert.Equal((new HeightRange(650, 950), true, 320), (packet.GrowsToCm, packet.GrowsOnAfterFlowering, packet.Looks.HeightCm));
        Assert.Equal(packet.GrowsToCm, new TestLife(TestTree.With("HGT=790"), rules: RealRules).DescribeSeed().GrowsToCm);
    }

    [Fact]
    public void ALargeSpreadIsRefused() =>
        Assert.Throws<FormatException>(() => CoreRules.Parse(RulesJson.Replace("\"spread\": 0.05", "\"spread\": 0.4", StringComparison.Ordinal)));
}
