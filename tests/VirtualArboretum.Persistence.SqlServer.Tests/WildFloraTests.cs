using VirtualArboretum.Environment.World;
using VirtualArboretum.Environment.World.Tests;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Tests.Genetics;
using VirtualArboretum.Tests.Shared;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>What grows wild (docs/spec/phase-4.md, M4 to M8; ADR 0046), tried with many thousands of plants. It needs no database.</summary>
public class WildFloraTests
{
    private static readonly DateOnly FirstWeek = new(2026, 12, 28);

    public static IReadOnlyList<WildPopulations> Populations { get; } = [.. Read("wild", "wild-populations.v*.json").Select(WildPopulations.Parse)];

    public static IReadOnlyList<RegionParks> Regions { get; } = [.. Read("regions").Select(RegionParks.Parse)];

    public static Sightings Sightings { get; } = Sightings.Parse(Read("wild", "sightings.json").Single());

    private static readonly WildPopulations Population = Populations[^1];
    internal static readonly Dictionary<string, Genome> Founders = Population.Kinds.ToDictionary(kind => kind.Founder, kind => ReviewedFiles.Founder(kind.Founder));
    private static readonly Dictionary<string, string> ShelfForms = Founders.ToDictionary(founder => founder.Key, founder => FormsOf(founder.Value));
    private static readonly WildFlora Flora = new(TestDatabase.World, new WildWorld(Populations, new OpenRegions(Regions)), Founders);

    // Every region, four weeks a year apart from the next by a season.
    private static readonly Lazy<List<(RegionParks Region, DateOnly Week, IReadOnlyList<WildPlant> Plants)>> Year = new(() =>
        [.. Regions.AsParallel().AsOrdered().SelectMany(region => Enumerable.Range(0, 8).Select(number => FirstWeek.AddDays(number * 7 * 13))
            .Select(week => (region, week, Flora.List(region, week, []))))]);

    private static IEnumerable<WildPlant> All => Year.Value.SelectMany(week => week.Plants);

    // M4 and M5: 2B of the ADR.
    [Fact]
    public void EachWeekHasAboutThirtyPlantsInTheOpenCountryAndEveryPark()
    {
        Assert.All(Year.Value, week =>
        {
            Assert.InRange(week.Plants.Count, 24, 36);
            Assert.Equal(Enumerable.Range(1, week.Plants.Count), week.Plants.Select(plant => plant.Number));
            Assert.InRange(week.Plants.Count(plant => plant.Park is null) / (double)week.Plants.Count, 0.37, 0.43);
            var parks = week.Region.In(week.Week);
            var counts = parks.Select(park => week.Plants.Count(plant => plant.Park == park)).ToList();
            Assert.True(counts.Min() >= 1 && counts.Max() - counts.Min() <= 1);
        });
        Assert.InRange(Year.Value.Average(week => week.Plants.Count), 29, 31);

        // The same for everybody, and another set each week.
        var (region, first, plants) = Year.Value[0];
        Assert.Equal(plants.Select(plant => plant.Genome.CanonicalText), Flora.List(region, first, []).Select(plant => plant.Genome.CanonicalText));
        Assert.Empty(plants.Select(plant => plant.Seed).Intersect(Flora.List(region, first.AddDays(7), []).Select(plant => plant.Seed)));
    }

    // M6 and M8: no hidden trait ever shows, and nothing says more than the eye sees.
    [Fact]
    public void NoWildPlantShowsAHiddenTrait()
    {
        Assert.True(All.Count() > 10_000);
        Assert.All(All, plant =>
        {
            Assert.Empty(Phenotype.Express(plant.Genome).Traits);
            if (!plant.IsUncommon)
            {
                Assert.Equal(ShelfForms[plant.Founder!], FormsOf(plant.Genome));
                Assert.DoesNotContain(Carried(plant.Genome), allele => allele.IsPrimed);
            }
            else
            {
                Assert.True(FormsOf(plant.Genome) != ShelfForms[plant.Founder!] ^ Carried(plant.Genome).Count(allele => allele.IsPrimed) == 1);
            }
        });
    }

    // M8 and 4C.
    [Fact]
    public void ParksHaveMoreUncommonPlantsAndRegionsDiffer()
    {
        var open = All.Where(plant => plant.Park is null).Average(plant => plant.IsUncommon ? 1 : 0);
        var parks = All.Where(plant => plant.Park is not null).Average(plant => plant.IsUncommon ? 1.0 : 0);
        Assert.InRange(open, 0.08, 0.12);
        Assert.InRange(parks, 0.13, 0.17);

        // Every kind is found, in every region, in the end.
        var total = All.Count();
        Assert.All(All.CountBy(plant => plant.Founder!), kind => Assert.InRange(kind.Value / (double)total, 0.03, 0.25));
        Assert.Equal(Founders.Count, All.DistinctBy(plant => plant.Founder).Count());

        // A region's own share of a kind is between a half and twice what it usually is, and that stays so.
        var shares = Regions.Select(region => Enumerable.Range(0, 4000).Count(number => Population.ChooseKind(region.Region.Seed, zone: null, number / 4000.0).Founder == "annual-01") / 4000.0).ToList();
        Assert.True(shares.Max() > 2 * shares.Min());
        Assert.InRange(shares.Min(), 0.04, 0.16);
        Assert.InRange(shares.Max(), 0.16, 0.45);

        // Each park has more of one kind, which grows elsewhere too.
        var region = Regions.Single(region => region.Name == "Seattle");
        var weeks = Enumerable.Range(0, 100).SelectMany(number => Flora.List(region, FirstWeek.AddDays(7 * number), [])).ToList();
        foreach (var park in weeks.Where(plant => plant.Park is not null).GroupBy(plant => plant.Park!.Id).Where(park => park.Count() >= 60))
        {
            var favourite = park.CountBy(plant => plant.Founder!).MaxBy(kind => kind.Value);
            Assert.InRange(favourite.Value / (double)park.Count(), 0.35, 0.8);
            Assert.Contains(weeks, plant => plant.Park?.Id != park.Key && plant.Founder == favourite.Key);
        }
    }

    // ADR 0050, 11B.
    [Fact]
    public void EachZoneIsHomeToFourAnnualsOfItsOwn()
    {
        // Every open region's zone, and those around it, whether open or not.
        var zones = Regions.Select(region => region.Region.Zone).Distinct().ToList();
        Assert.Equal(17, zones.Count);
        foreach (var zone in zones)
        {
            var around = Region.ZonesAround(zone);
            Assert.InRange(around.Count, 5, 6);
            var flora = FloraOf(zone);
            Assert.Equal(4, flora.Homes.Distinct().Count());
            Assert.All(around, other => Assert.NotEqual(flora.Homes, FloraOf(other).Homes));
            var states = Population.Kinds.Where(kind => flora.Homes.Contains(kind.Founder)).SelectMany(kind => kind.Seasons).Where(season => season.Value == GrownState.Flowers)
                .Select(season => season.Key).ToHashSet();
            Assert.True(states.Contains(YearPart.Spring) && states.Contains(YearPart.Summer) && (states.Contains(YearPart.Autumn) || states.Contains(YearPart.Winter)));
        }

        // The same whichever is asked for first, and before zones counted nothing had changed.
        var again = WildPopulations.Parse(Read("wild", "wild-populations.v*.json").Last());
        Assert.All(zones.AsEnumerable().Reverse(), zone => Assert.Equal(FloraOf(zone).Homes, again.FindZone(zone, Region.ZonesAround)!.Homes));
        Assert.True(zones.Select(zone => string.Join(' ', FloraOf(zone).Homes)).Distinct().Count() > 8);
        Assert.Null(Populations[0].FindZone(zones[0], Region.ZonesAround));

        // Three of four annuals are at home, the others are guests, and the shrub and the tree are as common as ever.
        var (annuals, atHome, favoured, otherForms) = (0, 0, 0, 0);
        foreach (var region in Regions)
        {
            var flora = FloraOf(region.Region.Zone);
            var plants = Enumerable.Range(2, 10).SelectMany(week => Flora.List(region, FirstWeek.AddDays(7 * week), [])).ToList();
            annuals += plants.Count(plant => plant.Founder!.StartsWith("annual", StringComparison.Ordinal));
            atHome += plants.Count(plant => flora.Homes.Contains(plant.Founder));
            Assert.True(plants.DistinctBy(plant => plant.Founder).Count() >= 8);
            foreach (var plant in plants.Where(plant => plant.IsUncommon && plant.Founder == "annual-01" && !FormsOf(plant.Genome).Equals(ShelfForms["annual-01"], StringComparison.Ordinal)))
            {
                var isYellow = FormsOf(plant.Genome).Contains("FLC=Y", StringComparison.Ordinal);
                favoured += isYellow == (flora.Colour == "FLC=Y") ? 1 : 0;
                otherForms++;
            }
        }

        Assert.InRange(atHome / (double)annuals, 0.72, 0.78);
        Assert.True(favoured > 0.55 * otherForms, $"{favoured} of {otherForms}");

        ZoneFlora FloraOf(long zone) => Population.FindZone(zone, Region.ZonesAround)!;
    }

    // ADR 0052: one seed a week from another zone, from the south in spring and from the north in autumn.
    [Fact]
    public void BirdsBringSeedsFromOtherZones()
    {
        var weeks = Enumerable.Range(0, 52).Select(number => new DateOnly(2028, 1, 3).AddDays(7 * number)).ToList();
        var rules = Population.Birds!;
        var brought = Regions.AsParallel().AsOrdered().SelectMany(region => weeks.Where(week => rules.In(week) is not null || week.Day < 8).Select(week => (Region: region, Week: week, Plants: Flora.List(region, week, [])))).ToList();
        Assert.All(brought, week => Assert.InRange(week.Plants.Count(plant => plant.BroughtFrom is not null), 0, rules.In(week.Week) is null ? 0 : 1));
        var flying = weeks.Where(week => rules.In(week) is not null).ToList();
        Assert.Equal((new DateOnly(2028, 3, 20), new DateOnly(2028, 10, 30), 22), (flying[0], flying[^1], flying.Count));
        Assert.DoesNotContain(flying, week => week.Month is 6 or 7);
        var birds = brought.Select(week => (week.Region, week.Week, Plant: week.Plants.FirstOrDefault(plant => plant.BroughtFrom is not null))).Where(bird => bird.Plant is not null).ToList();
        Assert.InRange(birds.Count / (Regions.Count * 52 * 30.0), 0.008, 0.016);
        var (far, atHome, annuals) = (0, 0, 0);
        foreach (var (region, week, plant) in birds)
        {
            var origin = plant!.BroughtFrom!;
            Assert.NotEqual(region.Region.Zone, origin.Region.Zone);
            Assert.InRange((region.Region.Middle.Latitude - origin.Region.Middle.Latitude) * (week.Month < 6 ? 1 : -1), rules.ApartDegrees, 15);
            var distance = region.Region.DistanceTo(origin.Region);
            Assert.InRange(distance, 100, rules.FarKm);
            far += distance > rules.NearKm ? 1 : 0;
            annuals += plant.Founder!.StartsWith("annual", StringComparison.Ordinal) ? 1 : 0;
            atHome += Population.FindZone(origin.Region.Zone, Region.ZonesAround)!.Homes.Contains(plant.Founder) ? 1 : 0;
            Assert.Empty(Phenotype.Express(plant.Genome).Traits);
        }

        Assert.InRange(far / (double)birds.Count, 0.2, 0.35);
        Assert.InRange(atHome / (double)annuals, 0.7, 0.8);

        // Only where the map ends nothing comes in one of the two seasons.
        var silent = Regions.SelectMany(region => new[] { BirdsFrom.South, BirdsFrom.North }.Where(from => !birds.Any(bird => bird.Region == region && rules.In(bird.Week) == from))
            .Select(from => $"{region.Name} {from}")).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(
            "Anaheim South, Kitimat North, Long Beach South, Los Angeles South, Palm Springs South, Prince Rupert North, San Diego South, Terrace North", string.Join(", ", silent));

        // Before the day on which they count there are none, and the park's children never take a bird's place.
        var seattle = Regions.Single(region => region.Name == "Seattle");
        Assert.DoesNotContain(Flora.List(seattle, new DateOnly(2027, 3, 8), []), plant => plant.BroughtFrom is not null);
        var child = new WildChild("annual-02", null, null, [], "annual-02", Founders["annual-02"]);
        var (alone, among) = (Flora.List(seattle, new DateOnly(2027, 3, 15), []), Flora.List(seattle, new DateOnly(2027, 3, 15), [child, child, child, child]));
        Assert.Equal(BirdOf(alone), BirdOf(among));
        Assert.Equal(4, among.Count(plant => plant.Child is not null));

        static (int, string, string) BirdOf(IReadOnlyList<WildPlant> plants) =>
            plants.Where(plant => plant.BroughtFrom is not null).Select(plant => (plant.Number, plant.BroughtFrom!.Name, plant.Genome.CanonicalText)).Single();
    }

    // 3B: every season has flowers, and a plant without any keeps its colour to itself.
    [Fact]
    public void PlantsFollowTheSeasonsOfTheirRegion()
    {
        foreach (var (region, week, plants) in Year.Value)
        {
            var season = region.Calendar.On(week).Season;
            foreach (var plant in plants)
            {
                var (looks, dna) = plant.Show();
                var isInFlower = plant.State == GrownState.Flowers;
                Assert.Equal(isInFlower, looks.Flowers.Opened - looks.Flowers.Spent > 0);
                Assert.Equal(isInFlower, looks.Plant.FlowerColour is not null);
                Assert.Equal(isInFlower, dna.Genes["FLC"] is not null);
                Assert.Equal(isInFlower || plant.State == GrownState.Pods, dna.Genes["FLN"] is not null); // pods can't be drawn without it
                Assert.Equal(plant.State == GrownState.Pods, looks.Flowers.Pods > 0);
                Assert.Equal(plant.State == GrownState.Asleep, looks.Bush?.IsAsleep == true);
                Assert.True(looks.HeightCm > 2 && looks is { Browning: 0, Droop: 0, Branch: null } && (looks.LeafPairs > 0 || plant.State == GrownState.Asleep), $"{plant.Founder} {plant.State} {looks}");
                if (plant.State == GrownState.Asleep)
                {
                    Assert.True(season == Season.Winter && plant.Founder is "shrub-01" or "goldenbough-01");
                }
            }
        }

        // Regions' shares differ, but there is always something to see.
        Assert.All(
            Year.Value.GroupBy(week => week.Region.Calendar.On(week.Week).Season),
            season => Assert.True(season.SelectMany(week => week.Plants).Average(plant => plant.State == GrownState.Flowers ? 1 : 0) > 0.04));
    }

    // M9 and 6B.
    [Fact]
    public void EachSeasonHasItsSighting()
    {
        var starts = new List<(string Region, DateOnly Start, string Park)>();
        foreach (var region in Regions)
        {
            // Week by week for six years: each is on for two whole weeks, once in each season.
            for (var year = 2027; year < 2033; year++)
            {
                var weeks = Enumerable.Range(0, 53).Select(number => new DateOnly(year, 1, 1).AddDays(number * 7)).Select(day => day.AddDays(-(((int)day.DayOfWeek + 6) % 7)))
                    .Where(week => Sightings.Of(region, week) is var (_, start) && start <= week && week < start.AddDays(Sightings.Days)).ToList();
                Assert.InRange(weeks.Count, 7, 9); // one can lie across New Year
            }

            foreach (var week in Enumerable.Range(0, 24).Select(number => FirstWeek.AddDays(number * 91)))
            {
                var (sighting, start) = Sightings.Of(region, week);
                Assert.Equal(DayOfWeek.Monday, start.DayOfWeek);
                Assert.Equal(sighting.Season, region.Calendar.On(start).Season);
                Assert.Equal(sighting.Season, region.Calendar.On(start.AddDays(Sightings.Days - 1)).Season);
                starts.Add((region.Region.Code, start, WildFlora.ParkOf(region, start).Id));
            }

            foreach (var sighting in Sightings.All)
            {
                var plants = Flora.Show(sighting, region, FirstWeek).ToList();
                Assert.Equal(sighting.Plants, plants.Count);
                Assert.All(plants, plant =>
                {
                    Assert.True(sighting.State == GrownState.Flowers ? plant.Looks.Flowers.Opened > plant.Looks.Flowers.Spent : plant.Looks.Flowers.Pods > 0);
                    Assert.True(plant.Looks.LeafPairs > 0);
                    Assert.Null(plant.Looks.Branch);
                    Assert.NotNull(plant.Dna.Genes["FLN"]);
                });
            }

            // The old tree is taller than any that grows wild here.
            var old = Flora.Show(Sightings.All.Single(sighting => sighting.IsOld), region, FirstWeek).Single().Looks.HeightCm;
            Assert.True(old > 150, $"{old} cm");
        }

        // Neither the day nor the park is the same every year.
        Assert.All(starts.GroupBy(start => start.Region), region =>
        {
            Assert.True(region.Select(start => start.Start.DayOfYear).Distinct().Count() > 12);
            Assert.True(region.Select(start => start.Park).Distinct().Count() > 1);
        });
    }

    // 5B: one seed for each gardener, which looks like the wild plant or like what it carries.
    [Fact]
    public void AGardenerGetsTheSameSeedEveryTime()
    {
        var plant = All.First();
        Assert.Equal(Flora.SeedFor(plant, 7).CanonicalText, Flora.SeedFor(plant, 7).CanonicalText);
        Assert.True(Enumerable.Range(1, 20).Select(gardener => Flora.SeedFor(plant, gardener).CanonicalText).Distinct().Count() > 10);

        // As rare as in seeds from a garden.
        var seeds = All.Take(8000).Select(wild => Phenotype.Express(Flora.SeedFor(wild, 7))).ToList();
        Assert.InRange(seeds.Count(seed => seed.Traits.Count > 0) / 8000.0, 0.0001, 0.03);
    }

    private static string FormsOf(Genome genome)
    {
        var shown = Phenotype.Express(genome);
        return string.Join(' ', genome.Catalogue.Loci.OfType<DiscreteLocus>().Where(locus => locus.Role == LocusRole.Ordinary && locus.Code is "FLC" or "FLD" or "LFC" or "GLD")
            .Select(locus => $"{locus.Code}={shown.GetAllele(locus.Code).Symbol}"));
    }

    private static IEnumerable<Allele> Carried(Genome genome)
    {
        var loci = genome.Catalogue.Loci.OfType<DiscreteLocus>().ToDictionary(locus => locus.Code);
        return genome.CanonicalText.Split([' ', '\n', '|'], StringSplitOptions.RemoveEmptyEntries).Select(gene => gene.Split('='))
            .Where(gene => gene.Length == 2 && loci.ContainsKey(gene[0])).Select(gene => loci[gene[0]].Alleles.First(allele => allele.Symbol == gene[1]));
    }

    private static IEnumerable<string> Read(string folder, string files = "*.json") =>
        Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "TestData", folder), files).Order(StringComparer.Ordinal).Select(File.ReadAllText);
}
