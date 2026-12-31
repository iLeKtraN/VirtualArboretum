using VirtualArboretum.Environment.Fixed;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.State;
using VirtualArboretum.Plant.Core.Tests.Genetics;
using static VirtualArboretum.Plant.Core.Tests.Life.TestLife;

namespace VirtualArboretum.Plant.Core.Tests.Life;

/// <summary>What can be seen of a plant (SPEC §6).</summary>
public class PortraitTests
{
    [Fact]
    public void AWellKeptPlantGrowsSmoothlyUntilItFades()
    {
        var life = new TestLife();
        Assert.Equal((0, 0, 0), (life.Look().HeightCm, life.Look().LeafPairs, life.Look().Flowers.Buds));

        var before = life.Look();
        for (var hour = 1; ; hour++)
        {
            life.Live(hour / 24.0, WhenNeeded);
            var looks = life.Look();
            if (!life.Now.IsAlive)
            {
                break;
            }

            // Nothing jumps from one hour to the next. The first flower is the one exception.
            Assert.InRange(looks.HeightCm - before.HeightCm, 0, 1);
            Assert.InRange(looks.LeafPairs - before.LeafPairs, 0, 0.2);
            Assert.InRange(looks.SideShoots - before.SideShoots, 0, 0.2);
            Assert.InRange(looks.Flowers.Opened - before.Flowers.Opened, 0, 1.2);
            Assert.InRange(looks.Browning - before.Browning, 0, 0.06);
            Assert.True(looks.Flowers is var (buds, opened, spent, pods, _) && buds >= opened && opened >= spent && opened >= pods);
            before = looks;
        }

        Assert.Equal(65, before.HeightCm);
        Assert.Equal(before.Flowers.Opened, before.Flowers.Pods);
        Assert.InRange(before.FallenLeafPairs / before.LeafPairs, 0.55, 0.6);
        Assert.InRange(before.Browning, 0.8, 0.9);
        Assert.Equal(1, life.Look().Browning); // dead
    }

    // Each milestone the gardener is told about can be seen by the next day.
    [Theory]
    [InlineData("true_leaves")]
    [InlineData("second_leaf_pair")]
    [InlineData("side_shoots")]
    [InlineData("half_height")]
    [InlineData("full_leaf")]
    [InlineData("buds_forming")]
    [InlineData("full_bloom")]
    public void EveryMilestoneCanBeSeen(string milestone)
    {
        var day = new TestLife().Live(30, WhenNeeded).DayOf("milestone", milestone);
        var (before, after) = (new TestLife().Live(day, WhenNeeded).Look(), new TestLife().Live(day + 1, WhenNeeded).Look());

        Assert.True(milestone switch
        {
            "true_leaves" => before.LeafPairs == 0 && after.LeafPairs > 0,
            "second_leaf_pair" => before.LeafPairs <= 1 && after.LeafPairs > 1,
            "side_shoots" => before.SideShoots == 0 && after.SideShoots > 0,
            "half_height" => before.HeightCm <= 32.5 && after.HeightCm > 32.5,
            "full_leaf" => after.LeafPairs == 6.5,
            "buds_forming" => before.Flowers.Buds == 0 && after.Flowers.Buds > 0,
            _ => after.Flowers.Opened == after.Flowers.Buds && after.HeightCm == 65,
        });
    }

    [Fact]
    public void APlantInFlowerHasAnOpenFlower()
    {
        var day = new TestLife().Live(30, WhenNeeded).DayOf("stage_changed", "\"to\":\"flowering\"");
        Assert.InRange(new TestLife().Live(day + (1 / 24.0), WhenNeeded).Look().Flowers.Opened, 1, 2);
    }

    [Fact]
    public void AWellKeptPlantHasMoreFlowers()
    {
        double FlowersWhenWateredEvery(double days)
        {
            var life = new TestLife().Live(60, Every(days, 7));
            var bloom = life.DayOf("milestone", "full_bloom");
            return new TestLife().Live(bloom + 1, Every(days, 7)).Look().Flowers.Opened;
        }

        Assert.True(FlowersWhenWateredEvery(2.5) > FlowersWhenWateredEvery(4) + 0.5);
    }

    [Fact]
    public void PruningTakesTheSpentFlowersAway()
    {
        var life = new TestLife().Live(21, WhenNeeded);
        Assert.InRange(life.Look().Flowers.Spent, 1, 10);

        var before = life.Look().Flowers;
        life.Live(21 + (1 / 24.0), (_, _) => [CareAction.PruneSpentFlowers]);
        var after = life.Look().Flowers;
        Assert.InRange(after.Spent, 0, 0.2);

        // They are gone, not fresh again.
        Assert.Equal(Math.Round(before.Spent), after.Pruned);
        Assert.InRange(after.Opened, before.Opened - after.Pruned, before.Opened - after.Pruned + 0.4);
        Assert.InRange(after.Buds, before.Buds - after.Pruned, before.Buds - after.Pruned + 0.4);
    }

    [Fact]
    public void APrunedFlowerIsFollowedByANewOne()
    {
        var life = new TestLife().Live(20, WhenNeeded);
        life.Live(20 + (1 / 24.0), (_, _) => [CareAction.PruneSpentFlowers]);
        var cut = life.Look().Flowers;
        Assert.True(cut.Pruned >= 2);

        // They come one after another, not at once.
        var before = cut;
        for (var hour = 2; life.Now.NewHeads < cut.Pruned; hour++)
        {
            life.Live(20 + (hour / 24.0), WhenNeeded);
            Assert.InRange(life.Look().Flowers.Opened - before.Opened, 0, 0.6);
            before = life.Look().Flowers;
            Assert.True(life.Now.Stage == LifeStage.Flowering);
        }

        Assert.Equal(10, before.Opened); // as many as before the cut
        Assert.Equal(cut.Pruned, before.Pruned);
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(2, 3)]
    [InlineData(3.5, 2)]
    public void APlantDeadheadedOftenStillHasFlowers(double waterDays, double deadheadDays)
    {
        var life = new TestLife();
        var bloom = new LifePlan(Phenotype.Express(TestGenetics.Founder), LifePattern.Of(TestLife.Rules, Phenotype.Express(TestGenetics.Founder)), Individuality.None).AgeOf("full_bloom");
        for (var hour = 1; life.Now.Stage < LifeStage.Seeding; hour++)
        {
            life.Live(hour / 24.0, Every(waterDays, 7, deadheadDays));
            var flowers = life.Look().Flowers;
            Assert.True(life.Now.Stage != LifeStage.Flowering || flowers.Opened >= (life.Now.BiologicalAgeSeconds > bloom ? 5 : 1), $"{hour / 24.0:0.0} {flowers}");
        }
    }

    /// <summary>What has grown stays, however the plant is cared for (ADR 0040).</summary>
    [Fact]
    public void NothingThatHasGrownIsLostUnlessItIsCutOrDies()
    {
        var pruned = 0;
        for (var seed = 0; seed < 40; seed++)
        {
            var random = new Random(seed);
            var life = new TestLife(rules: RealRules, seed: seed);
            var (waterDays, deadheadDays) = (1.5 + (random.NextDouble() * 5), 1 + random.Next(6));
            var (looks, loss) = (life.Look(), 0.0);
            for (var hour = 1; hour <= 24 * 40 && life.Now.IsAlive; hour++)
            {
                life.Live(hour / 24.0, Every(waterDays, 7, deadheadDays));
                var (before, lost) = (looks, loss);
                (looks, loss) = (life.Look(), life.Now.State.Condition.SizeLoss);
                Assert.True(looks.Flowers.Pruned >= before.Flowers.Pruned);
                Assert.True(looks.Flowers.Buds + looks.Flowers.Pruned >= before.Flowers.Buds + before.Flowers.Pruned);
                Assert.True(looks.Flowers.Opened + looks.Flowers.Pruned >= before.Flowers.Opened + before.Flowers.Pruned);
                if (loss == lost)
                {
                    Assert.True(looks.HeightCm >= before.HeightCm, $"Seed {seed}, hour {hour}: {before.HeightCm} to {looks.HeightCm} cm");
                    Assert.True(looks.LeafPairs >= before.LeafPairs && looks.SideShoots >= before.SideShoots, $"Seed {seed}, hour {hour}");
                }
            }

            pruned += looks.Flowers.Pruned;
        }

        Assert.True(pruned > 40);
    }

    [Fact]
    public void ANeglectedPlantStopsGrowingInsteadOfShrinking()
    {
        var life = new TestLife().Live(12, WhenNeeded);
        while (life.Now.State.Condition.Band < ConditionBand.Wilting)
        {
            life.Live(((life.Now.AsOf - life.PlantedAt).TotalHours + 1) / 24);
        }

        var wilted = life.Look();
        while (life.Now.State.Condition.Band < ConditionBand.Dying)
        {
            Assert.Equal((wilted.HeightCm, wilted.LeafPairs, wilted.SideShoots), (life.Look().HeightCm, life.Look().LeafPairs, life.Look().SideShoots));
            life.Live(((life.Now.AsOf - life.PlantedAt).TotalHours + 1) / 24);
        }
    }

    /// <summary>A plant saved before this was kept goes on from its average.</summary>
    [Fact]
    public void AnOlderPlantGoesOnFromItsAverage()
    {
        var life = new TestLife().Live(16, Every(4, 7));
        var old = life.Now with { SizeShare = null };
        var next = life.Advance(old, old.AsOf.AddHours(12)).Checkpoint;
        Assert.InRange(life.LookByDay(old).HeightCm, 1, life.LookByDay(life.Now).HeightCm);
        Assert.True(life.LookByDay(next).HeightCm >= life.LookByDay(old).HeightCm);
    }

    [Fact]
    public void ANeglectedPlantSinksAndBrownsAndStaysSmaller()
    {
        var life = new TestLife().Live(12, WhenNeeded);
        var last = life.Look();
        Assert.Equal((0, 0), (last.Droop, last.Browning));

        while (life.Now.IsAlive)
        {
            life.Live(((life.Now.AsOf - life.PlantedAt).TotalHours + 1) / 24);
            Assert.True(life.Look().Droop >= last.Droop && life.Look().Browning >= last.Browning);
            last = life.Look();
        }

        Assert.Equal((1, 1), (last.Droop, last.Browning));

        // Saved in time, it lifts at once but never gets as tall as it could have been.
        var saved = new TestLife().Live(12, WhenNeeded).Live(18);
        var droop = saved.Look().Droop;
        saved.Live(18 + (1 / 24.0), (_, _) => [CareAction.Water]);
        Assert.InRange(saved.Look().Droop, 0.1, droop * 0.7);
        Assert.InRange(saved.Live(28, WhenNeeded).Look().HeightCm, 30, 64);
    }

    [Theory]
    [InlineData("LUM", "L")]
    [InlineData("MIM", "B")]
    [InlineData("NFR", "N")]
    [InlineData("MOOD", "M")]
    [InlineData("THN", "T")]
    [InlineData("TCH", "T")]
    [InlineData("GLD", "g")]
    public void AHiddenTraitIsSeenOnlyOnceFoundAndOnlyOnItsBranch(string locus, string symbol)
    {
        var life = new TestLife(seed: SeedWithSport(TestGenetics.Founder, sport => sport.LocusCode == locus && sport.Phenotype.GetAllele(locus).Symbol == symbol));
        var hasShown = false;
        for (var hour = 1; hour <= 24 * 25; hour++)
        {
            // Dry for a while in every week, so that stress shows too, and touched once a day.
            life.Live(hour / 24.0, (now, plant) =>
            [
                .. now % (24 * 7) > 24 * 5 || plant.State.Condition.Stress > 0.4 ? WhenNeeded(now, plant) : [],
                .. now % 24 == 12 ? [CareAction.Touch] : Array.Empty<CareAction>(),
            ]);

            var looks = life.Look();
            Assert.Empty(Hidden(looks.Plant));
            Assert.Equal(life.Sports.Count > 0, looks.Branch is not null);
            if (looks.Branch?.Part is { } part)
            {
                Assert.True(life.Had("trait_discovered") || !Hidden(part).Any());
                hasShown |= Hidden(part).Any();
                Assert.True(looks.IsDaylight ? part.Glow is null && part.Scent is null : true);
                Assert.True(part.MoodHue is null || life.Now.State.Condition.Band >= ConditionBand.Stressed);
            }
        }

        Assert.True(life.Now.IsAlive);
        Assert.True(hasShown);

        life.Live(25 + (1 / 24.0), (_, _) => [CareAction.PruneSport]);
        Assert.NotNull(life.Look().Branch);
        Assert.Null(life.Look().Branch!.Part);

        static IEnumerable<object> Hidden(PartLooks part) => new object?[]
        {
            part.HasStickyTraps ? "traps" : null, part.Glow, part.Mimicry, part.ClosingSpeed, part.Scent, part.MoodHue, part.ThornLength, part.FrostPattern,
            part.Iridescence, part.MoonBloom, part.SapHue, part.FollowsSun ? "sun" : null, part.PodSound, part.StemHabit,
        }.OfType<object>();
    }

    /// <summary>The eight looks that only bred plants can have: nothing before they are found, then what the genes say.</summary>
    [Theory]
    [InlineData("IRI", "iridescence 0.7", "IRI=I", "IRII=0.70")]
    [InlineData("XSP", "sap 0.3", "XSP=X", "XSPH=0.30")]
    [InlineData("MNB", "moon", "MNB=M")]
    [InlineData("SUN", "sun", "SUN1=s", "SUN2=s")]
    [InlineData("PODR", "Rattling", "PODA=r", "PODD=d")]
    [InlineData("PODX", "Popping", "PODA=x", "PODD=d")]
    [InlineData("FRMW", "Weeping", "FRM=w", "STF=f")]
    [InlineData("FRMK", "Corkscrew", "FRM=k", "STF=f")]
    public void ATraitOfBredPlantsIsToldOnceFound(string trait, string expected, params string[] genes)
    {
        var life = new TestLife(TestGenetics.FounderWith(genes), environment: new FullMoonInFlower());
        var ordinary = new TestLife(environment: new FullMoonInFlower());
        for (var hour = 1; ; hour++)
        {
            life.Live(hour / 24.0, Care);
            ordinary.Live(hour / 24.0, Care);
            if (!life.Now.IsAlive || !ordinary.Now.IsAlive)
            {
                break;
            }

            var isFound = life.Now.State.DiscoveredTraits.Contains(trait);
            var part = life.Look().Plant;
            Assert.Equal(isFound ? expected : "", Tell(part));
            Assert.Equal("", Tell(ordinary.Look().Plant));
        }

        Assert.Contains(trait, life.Now.State.DiscoveredTraits);

        IEnumerable<CareAction> Care(int hour, PlantCheckpoint plant) => [.. WhenNeeded(hour, plant), .. hour == 24 * 19 ? [CareAction.PruneSpentFlowers] : Array.Empty<CareAction>()];

        static string Tell(PartLooks part) => string.Join(' ', new object?[]
        {
            part.Iridescence is { } shimmer ? FormattableString.Invariant($"iridescence {shimmer}") : null,
            part.SapHue is { } hue ? FormattableString.Invariant($"sap {hue}") : null,
            part.MoonBloom is null ? null : "moon", part.FollowsSun ? "sun" : null, part.PodSound, part.StemHabit,
        }.OfType<object>());
    }

    [Fact]
    public void MoonFlowersOpenOnlyNearFullMoon()
    {
        var life = new TestLife(TestGenetics.FounderWith("MNB=M"), environment: new FullMoonInFlower());
        var environment = new FullMoonInFlower();
        var (open, closed) = (0, 0);
        for (var hour = 1; life.Now.IsAlive; hour++)
        {
            life.Live(hour / 24.0, WhenNeeded);
            if (life.Now.IsAlive && life.Look().Plant.MoonBloom is { } bloom)
            {
                var isNear = Math.Abs(environment.Sample(life.Now.AsOf).MoonPhase - 0.5) <= 0.1;
                Assert.Equal(isNear && life.Now.Stage == LifeStage.Flowering, bloom.IsOpen);
                (open, closed) = bloom.IsOpen ? (open + 1, closed) : (open, closed + 1);
            }
        }

        Assert.True(open > 0 && closed > 0, $"{open} {closed}");
    }

    [Fact]
    public void ABranchShowsWhatIsDifferentAboutIt()
    {
        var seed = SeedWithSport(TestGenetics.Founder, sport => sport.LocusCode == "FLC" && sport.Phenotype.GetAllele("FLC").Symbol == "Y");
        var looks = new TestLife(seed: seed).Live(24, WhenNeeded).Look();

        Assert.Equal(FlowerColour.Red, looks.Plant.FlowerColour);
        Assert.Equal(looks.Plant with { FlowerColour = FlowerColour.Yellow }, looks.Branch!.Part);
        Assert.InRange(looks.Branch.Size, 0.1, 1);
    }

    [Fact]
    public void ThePacketShowsAPlantAtItsBestAndNothingHidden()
    {
        // This one glows and has a branch coming, and the packet must not say so.
        var genome = TestGenetics.FounderWith("LUM=L");
        var packet = new TestLife(genome, seed: SeedWithSport(genome, _ => true)).DescribeSeed();

        Assert.Equal((65, 10, 10), (packet.Looks.HeightCm, packet.Looks.Flowers.Opened, packet.Looks.Flowers.Buds));
        Assert.Equal((LeafForm.Cupped, FlowerColour.Red, PetalForm.Single), (packet.Looks.Plant.LeafForm, packet.Looks.Plant.FlowerColour, packet.Looks.Plant.PetalForm));
        Assert.Equal((0, 0), (packet.Looks.Droop, packet.Looks.Browning));
        Assert.Null(packet.Looks.Branch);
        Assert.Null(packet.Looks.Plant.Glow);

        // The founder really lives about that long.
        var life = new TestLife().Live(60, WhenNeeded);
        Assert.Equal(life.DayOf("died"), new TestLife().DescribeSeed().LifeDays, 1.0);
    }

    // Every allele that can show has a name the picture knows.
    [Theory]
    [InlineData("LFC")]
    [InlineData("FLC")]
    [InlineData("FLD")]
    public void EveryFormCanBeDrawn(string locus)
    {
        var alleles = TestGenetics.Founder.Catalogue.Loci.OfType<DiscreteLocus>().Single(item => item.Code == locus).Alleles;
        Assert.All(alleles, allele => new TestLife(TestGenetics.FounderWith($"{locus}={allele.Symbol}")).Look());
    }

    /// <summary>The fixed environment with another moon, which is full while the plant is in flower.</summary>
    private sealed class FullMoonInFlower : IEnvironment
    {
        private readonly FixedEnvironment _environment = new();

        public EnvironmentSnapshot Sample(DateTimeOffset worldTime)
        {
            var conditions = _environment.Sample(worldTime);
            return conditions with { MoonPhase = (conditions.MoonPhase + 0.6) % 1 };
        }
    }
}
