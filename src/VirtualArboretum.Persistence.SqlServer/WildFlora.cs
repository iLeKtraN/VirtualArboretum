using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// Works out what grows wild in a region in a week (docs/spec/phase-4.md, M4 to M8). Nothing is stored but the living park's children (ADR 0051): the
/// same region and week always give the same plants, to everybody.
/// </summary>
internal sealed class WildFlora(PlantWorld world, WildWorld wild, IReadOnlyDictionary<string, Genome> founders)
{
    /// <summary>About 30 a week, and never fewer than 24 (ADR 0046, 2B).</summary>
    private const int Fewest = 24;
    private const int Most = 36;
    private const double OpenCountryShare = 0.4;

    /// <summary>Every wild plant of a week, numbered from 1.</summary>
    /// <param name="region">Where.</param>
    /// <param name="week">The Monday on which the week began.</param>
    /// <param name="children">The living park's children of that week. Each takes the place of a common plant (J2).</param>
    public IReadOnlyList<WildPlant> List(RegionParks region, DateOnly week, IReadOnlyList<WildChild> children)
    {
        ArgumentNullException.ThrowIfNull(region);
        var population = PopulationIn(week);
        var zone = population.FindZone(region.Region.Zone, Region.ZonesAround);
        var parks = region.In(week);
        var random = new RandomSource(region.Region.Seed);
        var season = (YearPart)region.Calendar.On(week).Season;
        var count = Fewest + random.NextIndex(week.DayNumber, "wild.count", Most - Fewest + 1);
        var inOpenCountry = (int)Math.Round(OpenCountryShare * count);
        var firstPark = random.NextIndex(week.DayNumber, "wild.first_park", parks.Count);
        List<WildPlant> plants = [.. Enumerable.Range(1, count).Select(Grow)];
        var places = plants.Where(plant => !plant.IsUncommon).OrderBy(plant => random.NextUnit((week.DayNumber * 1000L) + plant.Number, "wild.child")).ToList();
        foreach (var (plant, child) in places.Zip(children))
        {
            var life = world.CreateLife(child.Genome, plant.Seed, DateTimeOffset.UnixEpoch, world.CurrentRules.Version);
            var kind = population.Kinds.FirstOrDefault(each => each.Founder == child.SeasonKind) ?? population.Kinds.First(each => each.Founder == plant.Founder);
            plants[plant.Number - 1] = plant with { Founder = child.Kind, Child = child, Genome = child.Genome, Life = life, State = StateOf(kind, life) };
        }

        // At the other end of the row, so that a bird never takes the place of a child.
        if (places.Count > children.Count && FindOrigin(region, population, week, random) is { } origin)
        {
            var plant = places[^1];
            var (genome, kind, isUncommon) = DrawThere(origin, plant.Seed);
            var life = world.CreateLife(genome, plant.Seed, DateTimeOffset.UnixEpoch, world.CurrentRules.Version);
            plants[plant.Number - 1] = plant with { Founder = kind.Founder, Genome = genome, Life = life, State = StateOf(kind, life), IsUncommon = isUncommon, BroughtFrom = origin };
        }

        return plants;

        // As it would be drawn for that region's own open country (ADR 0052, 3B).
        (Genome Genome, WildKind Kind, bool IsUncommon) DrawThere(RegionParks origin, long seed)
        {
            var (own, home) = (new RandomSource(seed), population.FindZone(origin.Region.Zone, Region.ZonesAround));
            var kind = population.ChooseKind(origin.Region.Seed, home, own.NextUnit(0, "bird.kind"));
            var isUncommon = own.NextUnit(0, "bird.is_uncommon") < population.Uncommon.OpenCountry;
            return (population.Draw(kind, founders[kind.Founder], world.NewestCatalogue, origin.Region.Seed, seed, isUncommon, home), kind, isUncommon);
        }

        WildPlant Grow(int number)
        {
            // Shared out evenly. Which parks get one more changes from week to week.
            var park = number <= inOpenCountry ? null : parks[(firstPark + number - inOpenCountry - 1) % parks.Count];
            var draw = (week.DayNumber * 1000L) + number;
            var seed = BitConverter.DoubleToInt64Bits(random.NextUnit(draw, "wild.plant_1")) ^ (BitConverter.DoubleToInt64Bits(random.NextUnit(draw, "wild.plant_2")) << 20);
            var own = new RandomSource(seed);
            var kind = park is not null && own.NextUnit(0, "wild.is_favourite") < population.FavouriteShare
                ? population.ChooseKind(region.Region.Seed, zone, random.NextUnit(0, $"wild.favourite.{park.Id}"))
                : population.ChooseKind(region.Region.Seed, zone, own.NextUnit(0, "wild.kind"));
            var isUncommon = own.NextUnit(0, "wild.is_uncommon") < (park is null ? population.Uncommon.OpenCountry : population.Uncommon.Parks);
            var genome = population.Draw(kind, founders[kind.Founder], world.NewestCatalogue, region.Region.Seed, seed, isUncommon, zone);
            var life = world.CreateLife(genome, seed, DateTimeOffset.UnixEpoch, world.CurrentRules.Version);
            return new WildPlant(number, park, kind.Founder, StateOf(kind, life), genome, seed, isUncommon, life, own);
        }

        // What sleeps in the cold does so where winters are cold enough.
        GrownState StateOf(WildKind kind, PlantLife life) =>
            season == YearPart.Winter && life.Rest is { } rest && region.ColdestMonth < rest.SleepsBelow ? GrownState.Asleep : kind.Seasons[season];
    }

    /// <summary>
    /// The region from which a bird brings a seed in a week (ADR 0052, 1C): of another zone, and on the birds' way. Mostly one nearby. If there is none nearby,
    /// one further away, and the other way round. Null if no birds fly then, or nothing lies where they come from.
    /// </summary>
    private RegionParks? FindOrigin(RegionParks region, WildPopulations population, DateOnly week, RandomSource random)
    {
        if (population.Birds is not { } birds || birds.In(week) is not { } from)
        {
            return null;
        }

        var onTheWay = wild.Regions.All
            .Where(other => other.Region.Zone != region.Region.Zone
                && (from == BirdsFrom.South ? region.Region.Middle.Latitude - other.Region.Middle.Latitude : other.Region.Middle.Latitude - region.Region.Middle.Latitude) >= birds.ApartDegrees)
            .Select(other => (Region: other, Distance: region.Region.DistanceTo(other.Region))).Where(other => other.Distance <= birds.FarKm).ToList();
        var isFar = random.NextUnit(week.DayNumber, "bird.is_far") < birds.FarShare;
        var choice = onTheWay.Where(other => other.Distance > birds.NearKm == isFar).ToList();
        choice = choice.Count > 0 ? choice : onTheWay;
        return choice.Count == 0 ? null : choice[random.NextIndex(week.DayNumber, "bird.from", choice.Count)].Region;
    }

    /// <summary>The park that a sighting is in. Nobody expects a meadow at an aquarium, so green places come first.</summary>
    public static Park ParkOf(RegionParks region, DateOnly start)
    {
        ArgumentNullException.ThrowIfNull(region);
        var parks = region.In(start);
        var green = parks.Where(park => park.Type is ParkType.Park or ParkType.Reserve or ParkType.Garden or ParkType.Glade).ToList();
        var choice = green.Count > 0 ? green : parks;
        return choice[new RandomSource(region.Region.Seed).NextIndex(start.DayNumber, "sighting.park", choice.Count)];
    }

    /// <summary>How the plants of a sighting look. They are common ones, so they show what their kind does on the shelf.</summary>
    public IEnumerable<(PlantLooks Looks, PlantDna Dna)> Show(Sighting sighting, RegionParks region, DateOnly start)
    {
        ArgumentNullException.ThrowIfNull(sighting);
        ArgumentNullException.ThrowIfNull(region);
        var population = PopulationIn(start);
        var kind = population.Kinds.Single(kind => kind.Founder == sighting.Founder);
        var random = new RandomSource(region.Region.Seed);
        return Enumerable.Range(1, sighting.Plants).Select(number =>
        {
            var seed = BitConverter.DoubleToInt64Bits(random.NextUnit((start.DayNumber * 1000L) + number, "sighting.plant"));
            var own = new RandomSource(seed);
            var genome = population.Draw(kind, founders[kind.Founder], world.NewestCatalogue, region.Region.Seed, seed, isUncommon: false, zone: null);
            return world.CreateLife(genome, seed, DateTimeOffset.UnixEpoch, world.CurrentRules.Version)
                .ShowGrown(sighting.State, own.NextUnit(0, "wild.through"), sighting.IsOld ? 1 : own.NextUnit(0, "wild.years"));
        });
    }

    private WildPopulations PopulationIn(DateOnly week) =>
        wild.Populations.Where(version => version.CountsFrom <= week).MaxBy(version => version.CountsFrom) ?? wild.Populations.MinBy(version => version.CountsFrom)!;

    /// <summary>The genes of the seed that a gardener gets from a wild plant: of its own pollen, and always the same one (ADR 0046, 5B).</summary>
    public Genome SeedFor(WildPlant plant, long gardenerId)
    {
        ArgumentNullException.ThrowIfNull(plant);
        var seed = BitConverter.DoubleToInt64Bits(new RandomSource(plant.Seed).NextUnit(gardenerId, "wild.seed"));
        return Inheritance.Cross(plant.Genome, plant.Genome, world.NewestCatalogue, seed);
    }
}

/// <summary>What grows wild, and where.</summary>
/// <param name="Populations">Every version of what grows wild.</param>
/// <param name="Regions">Every open region.</param>
public sealed record WildWorld(IReadOnlyList<WildPopulations> Populations, OpenRegions Regions);

/// <summary>A plant that grows wild this week. Its genes and whether it is uncommon are never told (X2).</summary>
/// <param name="Number">Which of the week's, from 1.</param>
/// <param name="Park">Where it grows, or null for the open country.</param>
/// <param name="Founder">The code of the founder whose kind it is, or null for a cross from the living park.</param>
/// <param name="State">What it is doing.</param>
/// <param name="Child">Set if its seed came from the region's living park.</param>
/// <param name="BroughtFrom">Set if a bird brought its seed from that region.</param>
internal sealed record WildPlant(
    int Number, Park? Park, string? Founder, GrownState State, Genome Genome, long Seed, bool IsUncommon, PlantLife Life, RandomSource Random, WildChild? Child = null,
    RegionParks? BroughtFrom = null)
{
    /// <summary>What can be seen of it.</summary>
    public (PlantLooks Looks, PlantDna Dna) Show() => Life.ShowGrown(State, Random.NextUnit(0, "wild.through"), Random.NextUnit(0, "wild.years"));
}
