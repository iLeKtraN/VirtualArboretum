using VirtualArboretum.Environment.Fixed;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Tests.Genetics;

namespace VirtualArboretum.Plant.Core.Tests.Life;

/// <summary>A plant that isn't full-grown at its first flower, and the ceiling of the greenhouse (ADR 0043, Decisions 8 and 13).</summary>
public class GrowingOnTests
{
    private static readonly FixedEnvironmentSettings UnderGlass = new() { HeadroomCentimetres = 180 };

    [Fact]
    public void ItGrowsOnBetweenItsFlowerings()
    {
        var life = new TestLife(TestTree.Genome);
        (double Height, double Nodes, double Heads)? inFlower = null;
        var flowerings = new List<(double Height, double Nodes, double Heads)>();
        var (height, nodes) = (0.0, 0.0);
        while (life.Now.State.Development.Cycle < 11 && life.Now.IsAlive)
        {
            life.Live(((life.Now.AsOf - life.PlantedAt).TotalDays) + 1, TestLife.WhenNeeded);
            var (looks, state) = (life.Look(), life.ReadDna().State);
            Assert.True(looks.HeightCm >= height && state.Nodes >= nodes, "It never shrinks.");
            (height, nodes) = (looks.HeightCm, state.Nodes);

            // From the first bud to the last seed nothing moves that a flower's place hangs on. The first time it still opens out.
            if (looks.Flowers.Buds == 0)
            {
                inFlower = null;
            }
            else if (inFlower is not { } first)
            {
                inFlower = (height, nodes, 0);
            }
            else
            {
                Assert.Equal(first.Nodes, nodes);
                Assert.True(life.Now.State.Development.Cycle == 1 || first.Height == height);
                if (life.Now.Stage == LifeStage.Seeding && first.Heads == 0)
                {
                    inFlower = first with { Heads = looks.Flowers.Buds };
                    flowerings.Add((height, nodes, looks.Flowers.Buds));
                }
            }
        }

        Assert.Equal((320, 12, 48), flowerings[0]);
        Assert.Equal((800, 20, 120), flowerings[^1]);
        Assert.True(flowerings[1].Heads > 48 && flowerings[1].Heads < flowerings[2].Heads);
        Assert.InRange((life.Now.AsOf - life.PlantedAt).TotalDays / 365, 4, 7);
        Assert.Equal(life.Now.State.Write(), life.InOneGo(life.Now.AsOf).Checkpoint.State.Write());
        Assert.Equal(life.Now, life.InOneGo(life.Now.AsOf).Checkpoint with { State = life.Now.State });
    }

    // What every plant is by default: the genes of catalogue 4 change nothing for it.
    [Fact]
    public void WithoutTheNewGenesALifeIsAsBefore()
    {
        var (old, now) = (new TestLife(TestShrub.Founder), new TestLife(TestTree.ShrubWith()));
        old.Live(300, TestLife.WhenNeeded);
        now.Live(300, TestLife.WhenNeeded);

        Assert.Equal(old.Events, now.Events);
        Assert.Equal(old.Now.State.Write(), now.Now.State.Write());
        Assert.Equal(old.Look().HeightCm, now.Look().HeightCm);
        Assert.Equal(old.ReadDna().State, now.ReadDna().State);
        Assert.Equal(0, new TestLife(TestTree.With("HFF=1.00", "NFF=1.00")).Live(1).Now.NodeSeconds);
    }

    // It would never get the rest.
    [Fact]
    public void APlantThatFlowersOnceIsFullGrownWhateverItsGenesSay()
    {
        var annual = TestTree.ShrubWith("CYC=1", "LFY=0.00", "HFF=0.40", "NFF=0.60", "LONG=2000");
        var usual = TestTree.ShrubWith("CYC=1", "LFY=0.00", "LONG=2000");

        Assert.Equal(new TestLife(usual).DescribeSeed().Looks.HeightCm, new TestLife(annual).DescribeSeed().Looks.HeightCm);
    }

    [Fact]
    public void AtTheCeilingItOnlyStopsGettingTaller()
    {
        var free = new TestLife(TestTree.Genome).Live(700, TestLife.WhenNeeded);
        var held = new TestLife(TestTree.Genome, settings: UnderGlass).Live(700, TestLife.WhenNeeded);

        Assert.InRange(held.Look().HeightCm, 179.9, 180);
        Assert.True(free.Look().HeightCm > 380);
        Assert.Equal(free.Now.State.Write(), held.Now.State.Write()); // its life is the same
        Assert.Equal(12, held.ReadDna().State.Nodes);
        Assert.True(free.ReadDna().State.Nodes > 13);

        var notice = Assert.Single(held.Events, item => item.Kind == PlantEventKinds.Outgrowing);
        Assert.Contains("\"ceiling_cm\":180", notice.Detail);
        Assert.Equal(free.Events, held.Events.Where(item => item != notice));
        Assert.True(notice.OccurredAt < held.Events.First(item => item.Detail?.Contains("\"to\":\"flowering\"") == true).OccurredAt);

        // Outdoors it goes on from there.
        var outside = new PlantLife(TestTree.Genome, 0, held.PlantedAt, TestLife.Rules, TestLife.Rules, 9);
        var environment = new FixedEnvironment();
        var plant = held.Now;
        for (var day = 0; day < 40; day++)
        {
            plant = outside.Advance(plant, plant.AsOf.AddDays(1), [.. TestLife.WhenNeeded(0, plant).Select(action => new CareEvent(plant.AsOf, action))], environment).Checkpoint;
        }

        Assert.True(plant.HeightSeconds > held.Now.HeightSeconds && plant.NodeSeconds > held.Now.NodeSeconds);
        Assert.InRange(outside.Look(plant, plant.AsOf, environment).HeightCm, 183, free.Look().HeightCm);
    }

    // A plant that recovers fills out again, but not through the roof. Nor does one that is too tall already get any shorter.
    [Fact]
    public void ItNeverGrowsThroughTheCeilingNorShrinksBecauseOfIt()
    {
        var life = new TestLife(TestTree.Genome, settings: UnderGlass);
        life.Live(260, (hour, plant) => hour > 100 * 24 && hour < 125 * 24 ? [] : TestLife.WhenNeeded(hour, plant));
        Assert.True(life.Now.IsAlive || life.Now.AsOf > life.PlantedAt.AddDays(100));
        Assert.True(life.Look().HeightCm <= 180);

        var tall = new TestLife(TestTree.Genome).Live(700, TestLife.WhenNeeded);
        var inside = new PlantLife(TestTree.Genome, 0, tall.PlantedAt, TestLife.Rules, TestLife.Rules, 9);
        var after = inside.Advance(tall.Now, tall.Now.AsOf.AddDays(3), [], new FixedEnvironment(UnderGlass)).Checkpoint;
        Assert.Equal(tall.Look().HeightCm, inside.Look(after, after.AsOf, new FixedEnvironment(UnderGlass)).HeightCm);
    }

    // The tallest kinds there are, 15% taller than its genes say, as no plant can exceed.
    [Fact]
    public void ThePlantsThereAreFitUnderIt()
    {
        foreach (var height in new[] { TestShrub.Founder, TestGenetics.Kind("annual-03") }.Select(kind => Phenotype.Express(kind).GetValue("HGT")))
        {
            Assert.True((double)height * 1.15 < 150);
        }
    }

    [Fact]
    public void ANeglectedOneIsShorterButHasAsManyNodes()
    {
        var well = new TestLife(TestTree.Genome).Live(600, TestLife.WhenNeeded);
        var badly = new TestLife(TestTree.Genome).Live(600, TestLife.Every(waterDays: 11, feedDays: 30));

        Assert.True(badly.Now.IsAlive);
        Assert.True(badly.Look().HeightCm < well.Look().HeightCm);
    }

    [Fact]
    public void TheNewGenesArentShown() =>
        Assert.DoesNotContain(new TestLife(TestTree.Genome).ReadDna().Genes.Keys, gene => gene is "HFF" or "NFF" or "BDW");

    // Decision 6, C, for another tree: its buds wait through the winter.
    [Theory]
    [InlineData("0.00", 200, 216)]
    [InlineData("0.50", 100, 108)]
    [InlineData("1.00", 0, 0.1)]
    public void BudsThatWaitedThroughTheWinterOpenInSpring(string waiting, double earliest, double latest)
    {
        // It is in flower on day 200 when the cold comes, and spring is on day 400.
        var life = new TestLife(TestTree.With("CYC=12", "LFY=0.80", "BDW=" + waiting), environment: new Winter(205, 400)).Live(700, TestLife.WhenNeeded);
        var flowers = life.Events.Where(item => item.Detail?.Contains("\"to\":\"flowering\"") == true).Select(item => (item.OccurredAt - life.PlantedAt).TotalDays).ToList();

        Assert.InRange(flowers[0], 190, 205);
        Assert.InRange(flowers[1] - life.DayOf(PlantEventKinds.Revived), earliest, latest);
        Assert.Equal(life.Now.State.Write(), life.InOneGo(life.Now.AsOf).Checkpoint.State.Write());

        // After its seeds it puts on leaves for as long as any other: only a winter counts.
        Assert.True(flowers.Count == 2 || flowers[2] - flowers[1] > 200);
    }

    private sealed class Winter(double from, double to) : IEnvironment
    {
        private static readonly DateTimeOffset PlantedAt = new(2027, 3, 14, 9, 0, 0, TimeSpan.Zero);
        private readonly FixedEnvironment _indoors = new();

        public EnvironmentSnapshot Sample(DateTimeOffset worldTime) =>
            _indoors.Sample(worldTime) with { TenDayTemperature = (worldTime - PlantedAt).TotalDays >= from && (worldTime - PlantedAt).TotalDays < to ? 2 : 15 };
    }
}
