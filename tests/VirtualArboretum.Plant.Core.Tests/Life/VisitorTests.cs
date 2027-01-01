using System.Text.Json;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Tests.Genetics;
using static VirtualArboretum.Plant.Core.Tests.Life.TestLife;

namespace VirtualArboretum.Plant.Core.Tests.Life;

/// <summary>What somebody else may see of a plant (ADR 0047, 1A and Y8).</summary>
public class VisitorTests
{
    private static readonly string[] OfFlowers = ["FLC", "FLD", "PTN", "IRI", "MNB", "MIM", "NFR"];

    // A plant with everything: it glows, its flowers smell and look like a bee, and a branch has other ones.
    private static readonly Lazy<TestLife> Rich = new(() =>
    {
        var genome = TestGenetics.FounderWith("LUM=L", "NFR=N", "FLC=Y");
        return new TestLife(genome, seed: SeedWithSport(genome, sport => sport.LocusCode == "FLC")).Live(24, WhenNeeded);
    });

    [Fact]
    public void WhoVisitsAfterTheOwnerHasSeenItAllSeesTheSame()
    {
        var plant = Rich.Value;
        var (looks, dna) = plant.ShowVisitor(plant.Look().IsDaylight, plant.Now.AsOf, plant.Now.AsOf);
        Assert.Equal(plant.Look(), looks);
        Assert.Equal(JsonSerializer.Serialize(plant.ReadDna()), JsonSerializer.Serialize(dna));
    }

    [Fact]
    public void NothingIsGivenAwayBeforeTheOwnerHasLooked()
    {
        var plant = Rich.Value;
        Assert.True(plant.Look().Flowers.Opened > 0);
        Assert.NotNull(plant.Look().Branch);

        foreach (var isDaylight in new[] { true, false })
        {
            var (looks, dna) = plant.ShowVisitor(isDaylight, null, null);
            Assert.True(looks.Flowers.Buds > 0);
            Assert.Equal((0, 0, 0), (looks.Flowers.Opened, looks.Flowers.Spent, looks.Flowers.Pods));
            Assert.Null(looks.Branch);
            Assert.Null(dna.Branch);
            Assert.Equal((null, null, null, null), (looks.Plant.FlowerColour, looks.Plant.PetalForm, looks.Plant.Glow, looks.Plant.Scent));
            Assert.All([.. OfFlowers, "LUM", "LUMH", "LUMI", "LUMP"], gene => Assert.Null(dna.Genes[gene]));
            Assert.NotNull(dna.Genes["FLN"]); // or the buds can't be drawn where they are
        }
    }

    [Fact]
    public void WhatShowsInTheDarkIsSeenInTheDark()
    {
        var plant = Rich.Value;
        var now = plant.Now.AsOf;
        Assert.Null(plant.ShowVisitor(isDaylight: false, now, null).Looks.Plant.Glow);
        Assert.NotNull(plant.ShowVisitor(isDaylight: false, now, null).Looks.Plant.FlowerColour);

        // By the visitor's time of day, whatever it is at the plant's.
        Assert.NotNull(plant.ShowVisitor(isDaylight: false, now, now).Looks.Plant.Glow);
        Assert.Null(plant.ShowVisitor(isDaylight: false, now, null).Dna.Genes["NFR"]);
        Assert.Equal(true, plant.ShowVisitor(isDaylight: false, now, now).Dna.Genes["NFR"]);
        Assert.Null(plant.ShowVisitor(isDaylight: true, now, now).Looks.Plant.Glow);
        Assert.Equal(true, plant.ShowVisitor(isDaylight: true, now, now).Dna.Genes["LUM"]);
    }

    // An event is dated at the start of its hour and shows when that is over.
    [Fact]
    public void WhatBeganAfterTheLastLookIsHeldBack()
    {
        var plant = Rich.Value;
        var opened = plant.Events.First(item => item.Kind == PlantEventKinds.StageChanged && item.Detail!.Contains("\"to\":\"flowering\"", StringComparison.Ordinal)).OccurredAt;
        var branched = plant.Events.First(item => item.Kind == PlantEventKinds.SportArose).OccurredAt;
        Assert.Null(plant.ShowVisitor(true, opened.AddMinutes(59), null).Looks.Plant.FlowerColour);
        Assert.NotNull(plant.ShowVisitor(true, opened.AddMinutes(60), null).Looks.Plant.FlowerColour);
        Assert.Null(plant.ShowVisitor(true, branched.AddMinutes(59), null).Looks.Branch);
        Assert.NotNull(plant.ShowVisitor(true, branched.AddMinutes(60), null).Looks.Branch);
    }

    [Fact]
    public void FlowersThatComeAgainAreHeldBackToo()
    {
        var plant = new TestLife(TestGenetics.FounderWith("RBL1=b", "RBL2=b"));
        while (!plant.Now.State.DiscoveredTraits.Contains("RBL") || plant.Look().Flowers.Opened == 0)
        {
            Assert.True(plant.Now.IsAlive);
            plant.Live((plant.Now.AsOf - plant.PlantedAt).TotalDays + 1, Every(2, 7));
        }

        var found = plant.Events.First(item => item.Kind == PlantEventKinds.TraitDiscovered && item.Detail!.Contains("RBL", StringComparison.Ordinal)).OccurredAt;
        Assert.True(HeldBack.Find(plant.Now, plant.Events, found, null).Flowers);
        Assert.False(HeldBack.Find(plant.Now, plant.Events, found.AddHours(1), null).Flowers);
    }
}
