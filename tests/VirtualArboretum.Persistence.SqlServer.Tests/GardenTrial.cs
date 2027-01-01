using System.Globalization;
using System.IO.Compression;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Environment.World.Tests;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.State;
using VirtualArboretum.Tests.Shared;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>
/// A garden outdoors with real weather, without a database: one Winterwake and six annuals, sown in spring (ADR 0044, "How it was tried"). It
/// uses the same soil as the program, and the same rules for seedlings. Only the pods are made simpler: each plant leaves one to three, and two
/// of five seeds are crosses. A gardener who is there waters and feeds what needs it, and sows a new annual where one has died.
/// </summary>
internal sealed class GardenTrial
{
    /// <summary>How long the gardener is always there.</summary>
    public static readonly int TendedDays = 92;

    private static readonly Genome Winterwake = ReviewedFiles.Founder("shrub-01");
    private static readonly Genome[] Annuals = [.. Enumerable.Range(1, 7).Select(number => ReviewedFiles.Founder($"annual-0{number}"))];

    private readonly SoilRules? _rules;
    private readonly SoilDays _soil;
    private readonly OutdoorEnvironment _outdoors;
    private readonly Random _random;
    private readonly Standing?[] _plants = new Standing?[SoilDays.Places];
    private readonly Seedlings? _seedlings;
    private readonly List<(Genome Genome, DateTimeOffset FellAt)> _ground = []; // the newest first

    /// <param name="outdoors">The weather.</param>
    /// <param name="random">Decides which annuals are sown and how they differ.</param>
    /// <param name="rules">The soil, or null for a garden whose places give each other nothing, as before ADR 0044.</param>
    /// <param name="sowsItself">Whether seeds fall and come up.</param>
    public GardenTrial(OutdoorEnvironment outdoors, Random random, SoilRules? rules, bool sowsItself = true)
    {
        (_outdoors, _random, _rules) = (outdoors, random, rules);
        _soil = new SoilDays(rules ?? TestDatabase.GardenRules.Soil, TestDatabase.Rules.Needs);
        _seedlings = rules is not null && sowsItself ? new Seedlings(random.NextInt64(), Rules) : null;
    }

    /// <summary>How often the gardener watered, and fed, once the garden could have been left alone.</summary>
    public (int Water, int Feed) Care { get; private set; }

    /// <summary>The days that plants were alive in that time, added up.</summary>
    public int PlantDays { get; private set; }

    /// <summary>On how many days of each year after that at least three plants were alive.</summary>
    public List<int> GoodDays { get; } = [];

    /// <summary>Lives the first three months and then some more days.</summary>
    /// <param name="start">When the garden is sown.</param>
    /// <param name="days">How long it goes on after that.</param>
    /// <param name="isTended">Whether the gardener stays.</param>
    public GardenTrial Live(DateTimeOffset start, int days, bool isTended)
    {
        Sow(1, Winterwake, start);
        foreach (var index in new[] { 0, 2, 3, 4, 5, 6 })
        {
            Sow(index, Annuals[_random.Next(Annuals.Length)], start);
        }

        SoilPlace[] soil = [.. Enumerable.Repeat(_soil.Start(start), SoilDays.Places)];
        DateTimeOffset? previous = null;
        for (var day = 0; day < TendedDays + days; day++)
        {
            var today = start.AddDays(day);
            if (_rules is not null)
            {
                soil = MakeRoom(soil, previous, today, isTended || day < TendedDays);
                var (settled, given) = _soil.Turn(soil, [.. _plants.Select(plant => plant is null ? null : new SoilPlant(plant.Life, plant.Now, plant.World.LastDay))], previous, today, _outdoors);
                (soil, previous) = (settled, today);
                foreach (var (index, gift) in given.Index())
                {
                    if (gift is not null)
                    {
                        _plants[index]!.World.Add(gift, today.AddDays(1));
                    }
                }
            }

            for (var index = 0; index < _plants.Length; index++)
            {
                LiveDay(index, today, counts: day >= TendedDays, isTended: isTended || day < TendedDays);
                PlantDays += day >= TendedDays && _plants[index]?.Now.IsAlive == true ? 1 : 0;
            }

            if (day >= TendedDays)
            {
                GoodDays.AddRange((day - TendedDays) % 365 == 0 ? [0] : []);
                GoodDays[^1] += _plants.Count(plant => plant?.Now.IsAlive == true) >= 3 ? 1 : 0;
            }
        }

        return this;
    }

    /// <summary>Reads the weather of a city (Weather/README.md).</summary>
    public static Dictionary<DateTimeOffset, WeatherHour> ReadWeather(string city)
    {
        using var file = new StreamReader(new GZipStream(File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Weather", $"{city}.csv.gz")), CompressionMode.Decompress));
        var hour = DateTimeOffset.Parse(file.ReadLine()!, CultureInfo.InvariantCulture);
        var weather = new Dictionary<DateTimeOffset, WeatherHour>();
        while (file.ReadLine() is { } line)
        {
            var numbers = line.Split(',').Select(number => decimal.Parse(number, CultureInfo.InvariantCulture)).ToArray();
            weather.Add(hour, new WeatherHour(numbers[0], numbers[1], numbers[2]));
            hour += StepGrid.Step;
        }

        return weather;
    }

    private static SeedlingRules Rules => TestDatabase.GardenRules.Seedlings;

    // As the program does it at the start of a day.
    private SoilPlace[] MakeRoom(SoilPlace[] soil, DateTimeOffset? previous, DateTimeOffset today, bool isTended)
    {
        if (_seedlings is null)
        {
            return soil; // then a dead plant stands until another is sown there
        }

        var rotted = _ground.RemoveAll(seed => _seedlings.HasSeedRotted(seed.FellAt, today));
        var ground = _ground.ToList();
        for (var index = 0; index < _plants.Length; index++)
        {
            if (_plants[index] is { } plant)
            {
                if (!plant.Now.IsAlive && (isTended || _seedlings.HasRotted(plant.Now, today)))
                {
                    soil = isTended ? _soil.Leave(soil, index, new SoilPlant(plant.Life, plant.Now, plant.World.LastDay), previous) : soil;
                    LetFall(plant, today);
                    _plants[index] = null;
                }
            }
            else if (_outdoors.Sample(today).SeedsMaySprout
                && _seedlings.ComesUp(index, today, ground.Count, () => _soil.DryOut(soil[index], today, _outdoors).Moisture) is { } which)
            {
                var seed = ground[which];
                ground.RemoveAt(which);
                _ground.Remove(seed);
                Sow(index, seed.Genome, today, PlantState.Round(_soil.DryOut(soil[index], today, _outdoors).Moisture));
            }
        }

        return SoilDays.RotSeeds(soil, rotted * Rules.FoodOfSeed);
    }

    private void LetFall(Standing plant, DateTimeOffset today)
    {
        if (plant.Now.Stage < LifeStage.Seeding && plant.Now.State.Development.Cycle == 1)
        {
            return;
        }

        var others = _plants.OfType<Standing>()
            .Where(other => other != plant && other.Now.Stage >= LifeStage.Flowering && Phenotype.Express(other.Genome).CanCrossWith(Phenotype.Express(plant.Genome))).ToList();
        for (var seed = 0; seed < Math.Min(Rules.MostFromOnePlant, 3 * _random.Next(1, 4)); seed++)
        {
            var pollen = others.Count > 0 && _random.NextDouble() < 0.4 ? others[_random.Next(others.Count)] : plant;
            _ground.Insert(0, (Inheritance.Cross(plant.Genome, pollen.Genome, TestDatabase.World.NewestCatalogue, _random.NextInt64()), today));
        }
    }

    private void LiveDay(int index, DateTimeOffset today, bool counts, bool isTended)
    {
        if (_plants[index] is not { Now.IsAlive: true } plant)
        {
            if (isTended && _plants.Count(standing => standing is { IsWoody: false, Now.IsAlive: true }) < 6)
            {
                Sow(index, Annuals[_random.Next(Annuals.Length)], today.AddDays(1));
            }

            return;
        }

        var care = new List<CareEvent>();
        if (isTended && plant.Now.State is { Dormancy: null, Needs: var needs })
        {
            var (isDry, isHungry) = (needs.Hydration < 0.42, needs.Nutrients < 0.25);
            care.AddRange(isDry ? [new CareEvent(today.AddMinutes(5), CareAction.Water)] : []);
            care.AddRange(isHungry ? [new CareEvent(today.AddMinutes(5), CareAction.Feed)] : []);
            Care = counts ? (Care.Water + (isDry ? 1 : 0), Care.Feed + (isHungry ? 1 : 0)) : Care;
        }

        plant.Now = today < plant.Now.AsOf ? plant.Now : plant.Life.Advance(plant.Now, today.AddDays(1), care, plant.World).Checkpoint;
    }

    private void Sow(int index, Genome genome, DateTimeOffset at, double? water = null)
    {
        var life = new PlantLife(genome, _random.NextInt64(), at, TestDatabase.Rules, TestDatabase.Rules, compressionFactor: 9, startWater: water);
        _plants[index] = new Standing(genome, life, new SoilEnvironment(_outdoors, _ => true, [], null), life.Start());
    }

    private sealed class Standing(Genome genome, PlantLife life, SoilEnvironment world, PlantCheckpoint start)
    {
        public Genome Genome => genome;

        public PlantLife Life => life;

        public bool IsWoody => life.Woodiness > 0.5;

        public SoilEnvironment World => world;

        public PlantCheckpoint Now { get; set; } = start;
    }
}
