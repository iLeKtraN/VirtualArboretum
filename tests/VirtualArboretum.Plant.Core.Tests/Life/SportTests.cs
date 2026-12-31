using System.Text.Json.Nodes;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Tests.Genetics;
using static VirtualArboretum.Plant.Core.Tests.Life.TestLife;

namespace VirtualArboretum.Plant.Core.Tests.Life;

public class SportTests
{
    private const long Day = 86400;

    private static readonly LifePlan Plan = new(Phenotype.Express(TestGenetics.Founder), LifePattern.Of(TestLife.Rules, Phenotype.Express(TestGenetics.Founder)), Individuality.None);

    // The odds Colin chose in ADR 0021, 1C, over enough plants to see the rarest kinds.
    [Fact]
    public void FounderHasTheAgreedOdds()
    {
        const int Lives = 400_000;
        var sports = Draw(TestGenetics.Founder, Lives);
        var results = sports.CountBy(Describe).ToDictionary();

        Assert.InRange(sports.Count, 19_500, 20_500);
        string[] looks = ["FLC=Y", "FLD=d", "LFC=F"];
        Assert.All(looks, look => Assert.InRange(results[look], 6_100, 6_700)); // 48 in 50, split three ways

        // 1 in 50 sports each, give or take four standard deviations.
        Assert.InRange(results["CARN"], 320, 480);
        Assert.InRange(sports.Count - looks.Sum(look => results[look]) - results["CARN"], 320, 480);

        // Every trait one activation away, and nothing else.
        Assert.Equal(["CARN", "FLC=Y", "FLD=d", "LFC=F", "LUM", "MIMB", "MIME", "MIMM", "MOOD", "NFR", "TCH", "THN"], results.Keys.Order(StringComparer.Ordinal));
        Assert.True(results["THN"] < results["LUM"]); // half the weight
    }

    [Fact]
    public void SportsAppearBetweenSeedlingAndTheEndOfFlowering()
    {
        var sports = Draw(TestGenetics.Founder, 100_000);

        Assert.All(sports, sport => Assert.InRange(sport.AgeSeconds, Plan.EndOf(LifeStage.Seedling), Plan.EndOf(LifeStage.Flowering) - 1));
        Assert.All(sports.Where(sport => sport.LocusCode is "FLC" or "FLD" or "MIM" or "NFR"), sport => Assert.True(sport.AgeSeconds >= Plan.EndOf(LifeStage.Vegetative)));
        Assert.True(sports.Min(sport => sport.AgeSeconds) < Plan.EndOf(LifeStage.Seedling) + Day);
        Assert.True(sports.Max(sport => sport.AgeSeconds) > Plan.EndOf(LifeStage.Flowering) - Day);
    }

    [Fact]
    public void ASportChangesOneValueOnOneStrand() =>
        Assert.All(Draw(TestGenetics.Founder, 20_000), sport =>
        {
            var before = TestGenetics.Founder.CanonicalText.Split(' ', '\n');
            var after = sport.Genome.CanonicalText.Split(' ', '\n');
            Assert.Equal(1, before.Zip(after).Count(pair => pair.First != pair.Second));
        });

    // Its colours are recessive, so only a change towards dominance shows; no hidden trait is a step away.
    [Fact]
    public void PlantWithNothingToCompleteChangesItsLooksInstead()
    {
        var plain = TestGenetics.FounderWith("FLC=W", "FLD=d", "LFC=F", "GLD=G", "TRI=0.10");
        var results = Draw(plain, 60_000).Select(Describe).Where(result => result.Contains('=')).Distinct().Order(StringComparer.Ordinal);
        Assert.Equal(["FLC=R", "FLC=Y", "FLD=S"], results);
    }

    [Fact]
    public void RebloomIsNeverOfferedToABranch()
    {
        var oneStepAway = TestGenetics.FounderWith("RBL2=b"); // RBL1 is B and b
        Assert.DoesNotContain(Draw(oneStepAway, 60_000), sport => sport.Phenotype.HasTrait("RBL"));

        var followsSun = TestGenetics.FounderWith("SUN2=s");
        Assert.Contains(Draw(followsSun, 60_000), sport => sport.Phenotype.HasTrait("SUN"));
    }

    [Fact]
    public void SportArisesOnceAndIsHandedOver()
    {
        var seed = SeedWithSport(TestGenetics.Founder, sport => sport.LocusCode == "FLC");
        var life = new TestLife(seed: seed).Live(60, Every(2.5, 7));

        var arose = Assert.Single(life.Events, e => e.Kind == "sport_arose");
        Assert.Equal("""{"branch_key":"sport-1","locus":"FLC"}""", arose.Detail);
        Assert.Equal(new SportBranch("sport-1", life.ComingSport!.Genome, arose.OccurredAt), Assert.Single(life.Sports));
        Assert.True(arose.OccurredAt >= life.Events.First(e => e.Detail?.Contains("\"to\":\"flowering\"") == true).OccurredAt);
        Assert.True(life.Now.HasSport);
        Assert.False(life.Had("trait_discovered"));
    }

    [Fact]
    public void PlantThatDiesFirstNeverShowsItsSport()
    {
        var life = new TestLife(seed: SeedWithSport(TestGenetics.Founder, sport => sport.LocusCode == "FLC")).Live(60);
        Assert.False(life.Now.HasSport);
        Assert.Empty(life.Sports);
    }

    [Fact]
    public void StickyTrapBranchFeedsAQuarterAsWellUntilCut()
    {
        var seed = SeedWithSport(TestGenetics.Founder, sport => sport.LocusCode == "GLD");
        var usual = Every(2.5, 7);
        var life = new TestLife(seed: seed).Live(60, usual);
        Assert.Equal(life.DayOf("sport_arose"), life.DayOf("trait_discovered", """{"trait":"CARN","branch_key":"sport-1"}"""));

        // At night nothing grows, so the traps are all that moves the nutrients.
        double NightlyGain(string[] genes, long plantSeed, params CareAction[] care)
        {
            var plant = new TestLife(TestGenetics.FounderWith(genes), seed: plantSeed).Live(20.5, usual); // 21:00
            plant.With(state => state with { Needs = state.Needs with { Nutrients = 0.1, Hydration = 0.9 } });
            return plant.Live(20.5 + (1 / 24.0), (_, _) => care).Now.State.Needs.Nutrients - 0.1;
        }

        Assert.Equal(0.075 * 0.76 / 24, NightlyGain(["GLD=g"], 0), 2e-6);
        Assert.Equal(0.075 * 0.76 / 24 / 4, NightlyGain([], seed), 2e-6);
        Assert.Equal(0, NightlyGain([], seed, CareAction.PruneSport), 2e-6);
    }

    [Fact]
    public void CuttingTheSportIsFinalAndCostsOneHealthyCut()
    {
        var seed = SeedWithSport(TestGenetics.Founder, sport => sport.LocusCode == "LFC");
        var life = new TestLife(seed: seed);
        life.Live(1, (hour, _) => hour == 3 ? [CareAction.PruneSport] : []);
        Assert.Equal(0, life.Now.State.Condition.SizeLoss); // nothing to cut yet

        life.Live(24, Every(2.5, 7)).Live(24 + (1 / 24.0), (_, _) => [CareAction.PruneSport, CareAction.PruneSport]);
        Assert.Equal(["sport-1"], life.Now.State.Pruning.RemovedBranches);
        Assert.Equal(0.05, life.Now.State.Condition.SizeLoss);
        Assert.True(life.Now.HasSport);
        Assert.Single(life.Live(60, Every(2.5, 7)).Events, e => e.Kind == "sport_arose");
    }

    [Theory]
    [InlineData("CARN", "seedling", "GLD=g")]
    [InlineData("LUM", "seedling", "LUM=L")]
    [InlineData("SUN", "seedling", "SUN1=s", "SUN2=s")]
    [InlineData("FRMW", "vegetative", "FRM=w", "STF=f")]
    [InlineData("MIME", "flowering", "MIM=E")]
    [InlineData("IRI", "flowering", "IRI=I")]
    [InlineData("NFR", "flowering", "NFR=N")]
    [InlineData("PODR", "seeding", "PODA=r", "PODD=d")]
    public void TraitIsDiscoveredOnceWithinADayOfItsStage(string trait, string stage, params string[] genes)
    {
        var life = new TestLife(TestGenetics.FounderWith(genes)).Live(60, Every(2.5, 7));

        var found = Assert.Single(life.Events, e => e.Kind == "trait_discovered");
        Assert.Equal(trait, (string?)JsonNode.Parse(found.Detail!)!["trait"]);
        Assert.InRange((found.OccurredAt - life.PlantedAt).TotalDays - life.DayOf("stage_changed", $"\"to\":\"{stage}\""), 0, 1);
        Assert.Equal([trait], life.Now.State.DiscoveredTraits);

        // Dark traits show at night, sun tracking by day.
        var isNight = found.OccurredAt.Hour is < 6 or >= 18;
        Assert.True(trait switch { "LUM" or "NFR" => isNight, "SUN" => !isNight, _ => true });
    }

    [Fact]
    public void ConditionTraitsAreDiscoveredWhenTheirConditionComes()
    {
        var troubled = new TestLife(TestGenetics.FounderWith("MOOD=M", "THN=T")).Live(30);
        Assert.Equal(troubled.DayOf("stressed"), troubled.DayOf("trait_discovered", "MOOD"));
        Assert.Equal(troubled.DayOf("stressed"), troubled.DayOf("trait_discovered", "THN"));
        Assert.False(new TestLife(TestGenetics.FounderWith("MOOD=M", "THN=T")).Live(60, Every(2, 7)).Had("trait_discovered"));

        var sleeper = new TestLife(TestGenetics.FounderWith("RES=R")).Live(30);
        Assert.Equal(sleeper.DayOf("dormant"), sleeper.DayOf("trait_discovered", "RES"));

        var again = new TestLife(TestGenetics.FounderWith("RBL1=b", "RBL2=b")).Live(60, Every(2, 7));
        Assert.InRange(again.DayOf("trait_discovered", "RBL"), again.DayOf("stage_changed", "\"to\":\"flowering\"") + 5, again.DayOf("stage_changed", "\"to\":\"seeding\"") - 1);
    }

    [Fact]
    public void GardenerFindsSomeTraitsByHand()
    {
        var closing = new TestLife(TestGenetics.FounderWith("TCH=T")).Live(5, Every(2, 7));
        Assert.False(closing.Had("trait_discovered"));
        closing.Live(5 + (2 / 24.0), (_, _) => [CareAction.Touch]);
        Assert.Equal("""{"trait":"TCH"}""", Assert.Single(closing.Events, e => e.Kind == "trait_discovered").Detail);

        Assert.False(new TestLife().Live(5, (_, _) => [CareAction.Touch]).Had("trait_discovered"));
        Assert.False(new TestLife(TestGenetics.FounderWith("TCH=T")).Live(0.25, (_, _) => [CareAction.Touch]).Had("trait_discovered")); // a seed

        var crystal = new TestLife(TestGenetics.FounderWith("XSP=X")).Live(6, (hour, _) => hour == 130 ? [CareAction.PruneDamage] : []);
        Assert.Equal(130 / 24.0, crystal.DayOf("trait_discovered", "XSP"), 0.001);
    }

    [Fact]
    public void OnlyTheFirstTouchThatClosesLeavesCounts()
    {
        var closing = new TestLife(TestGenetics.FounderWith("TCH=T"));
        Assert.False(closing.IsFirstTouch()); // a seed

        closing.Live(5, Every(2, 7));
        Assert.True(closing.IsFirstTouch());
        Assert.False(closing.IsFirstTouch(new CareEvent(closing.Now.AsOf.AddMinutes(5), CareAction.Touch))); // touched minutes ago

        closing.Live(5 + (2 / 24.0), (_, _) => [CareAction.Touch]);
        Assert.False(closing.IsFirstTouch());

        Assert.False(new TestLife().Live(5, Every(2, 7)).IsFirstTouch());
    }

    [Fact]
    public void MoonBloomWaitsForTheFullMoon()
    {
        // The founder flowers on days 17 to 23. Planted on 14 March 2027 that is around a new moon, two weeks later a full one.
        var genome = TestGenetics.FounderWith("MNB=M");
        var environment = new VirtualArboretum.Environment.Fixed.FixedEnvironment();
        var discoveries = Enumerable.Range(0, 30).Select(day =>
        {
            var plantedAt = new DateTimeOffset(2027, 3, 14, 9, 0, 0, TimeSpan.Zero).AddDays(day);
            var life = new PlantLife(genome, 0, plantedAt, TestLife.Rules, TestLife.Rules, 9);
            CareEvent[] care = [.. Enumerable.Range(1, 13).Select(n => new CareEvent(plantedAt.AddDays(2 * n), CareAction.Water)), .. new[] { 7, 14, 21 }.Select(n => new CareEvent(plantedAt.AddDays(n), CareAction.Feed))];
            return life.Advance(life.Start(), plantedAt.AddDays(40), [.. care.OrderBy(item => item.OccurredAt)], environment)
                .Events.FirstOrDefault(e => e.Kind == "trait_discovered");
        }).ToList();

        Assert.InRange(discoveries.Count(found => found is not null), 8, 16);
        Assert.All(discoveries.OfType<PlantEvent>(), found => Assert.InRange(environment.Sample(found.OccurredAt).MoonPhase, 0.4, 0.6));
    }

    [Fact]
    public void PredictionsGiveNoSurpriseAway()
    {
        var seed = SeedWithSport(TestGenetics.Founder, sport => sport.LocusCode == "GLD");
        var life = new TestLife(seed: seed);
        var usual = Every(2.5, 7);
        while (life.Now.IsAlive)
        {
            Assert.False(life.Predict(life.Now)?.Event.Kind is "sport_arose" or "trait_discovered");
            life.Live((life.Now.AsOf - life.PlantedAt).TotalDays + 0.25, usual);
        }

        Assert.True(life.Had("trait_discovered"));
    }

    private static List<Sport> Draw(Genome genome, int lives)
    {
        var options = new SportOptions(genome);
        var plan = new LifePlan(Phenotype.Express(genome), LifePattern.Of(TestLife.Rules, Phenotype.Express(genome)), Individuality.None);
        return [.. Enumerable.Range(0, lives).Select(seed => options.Draw(seed, plan, TestLife.Rules.Sports)).OfType<Sport>()];
    }

    /// <summary>What the gardener would see: a new trait, or a new look.</summary>
    private static string Describe(Sport sport) =>
        sport.Phenotype.Traits.Select(trait => trait.Code).FirstOrDefault()
        ?? $"{sport.LocusCode}={sport.Phenotype.GetAllele(sport.LocusCode).Symbol}";
}
