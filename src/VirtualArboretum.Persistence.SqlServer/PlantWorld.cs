using System.Globalization;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Rules;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>What a stored plant needs to live that the database doesn't hold. The host reads the files and sets the factor.</summary>
public sealed class PlantWorld
{
    private readonly Dictionary<int, GeneCatalogue> _catalogues;
    private readonly Dictionary<int, CoreRules> _rules;

    /// <param name="catalogues">Every version of the gene catalogue, since a genome keeps the one it was made under.</param>
    /// <param name="rules">Every version of the rules, since a plant keeps some from its planting. The newest is in force.</param>
    /// <param name="compressionFactor">Biological time per world time (ADR 0002).</param>
    /// <param name="greenhouse">The world of every plant that isn't outdoors.</param>
    /// <param name="gardenRules">What happens between plants.</param>
    /// <param name="timeZone">Whose days and hours notices speak of. UTC if left out.</param>
    public PlantWorld(
        IEnumerable<GeneCatalogue> catalogues, IEnumerable<CoreRules> rules, double compressionFactor, IEnvironment greenhouse, GardenRules gardenRules,
        TimeZoneInfo? timeZone = null)
    {
        ArgumentNullException.ThrowIfNull(catalogues);
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(greenhouse);
        ArgumentNullException.ThrowIfNull(gardenRules);

        _catalogues = catalogues.ToDictionary(catalogue => catalogue.Version);
        _rules = rules.ToDictionary(version => version.Version);
        CurrentRules = _rules.Values.MaxBy(version => version.Version) ?? throw new ArgumentException("There are no rules.", nameof(rules));
        CompressionFactor = compressionFactor;
        Greenhouse = greenhouse;
        GardenRules = gardenRules;
        TimeZone = timeZone ?? TimeZoneInfo.Utc;
    }

    /// <summary>Biological time per world time.</summary>
    public double CompressionFactor { get; }

    /// <summary>The world of every plant that isn't outdoors: the same as in Phase 1 (docs/spec/phase-2.md, R6).</summary>
    public IEnvironment Greenhouse { get; }

    /// <summary>What happens between plants.</summary>
    public GardenRules GardenRules { get; }

    /// <summary>Real weather for outdoors. The host fills it; without it weather is made up.</summary>
    public Forecasts Forecasts { get; } = new();

    /// <summary>What grows wild, from which insects bring pollen. Without it they stay in the garden.</summary>
    public WildWorld? Wild { get; init; }

    /// <summary>Whose days and hours notices speak of.</summary>
    public TimeZoneInfo TimeZone { get; }

    /// <summary>The newest rules.</summary>
    public CoreRules CurrentRules { get; }

    /// <summary>The newest gene catalogue, under which seeds are written.</summary>
    internal GeneCatalogue NewestCatalogue => _catalogues.Values.MaxBy(catalogue => catalogue.Version)!;

    /// <summary>What a trait is called, by its code. The newest catalogue's name counts.</summary>
    public string NameTrait(string code) =>
        _catalogues.Values.OrderByDescending(catalogue => catalogue.Version)
            .SelectMany(catalogue => catalogue.Traits)
            .FirstOrDefault(trait => trait.Code == code)?.Name ?? code;

    internal GeneCatalogue GetCatalogue(int version) =>
        _catalogues.TryGetValue(version, out var catalogue)
            ? catalogue
            : throw new InvalidOperationException($"Gene catalogue version {version} is not available.");

    internal PlantLife CreateLife(
        Genome genome, long randomSeed, DateTimeOffset plantedAt, int lifeRulesVersion, PlantStart start = PlantStart.Seed, double? startWater = null) =>
        _rules.TryGetValue(lifeRulesVersion, out var lifeRules)
            ? new PlantLife(genome, randomSeed, plantedAt, CurrentRules, lifeRules, CompressionFactor, start, startWater)
            : throw new InvalidOperationException($"Core rules version {lifeRulesVersion} is not available.");

    // What it says about days is true for the greenhouse. No plant is made, so its seed and when it is planted don't matter.
    internal SeedPacket DescribeSeed(Genome genome) =>
        CreateLife(genome, randomSeed: 0, DateTimeOffset.UnixEpoch, CurrentRules.Version).DescribeSeed(Greenhouse);

    /// <summary>Whether such a plant flowers again and again, and rests in winter.</summary>
    internal bool LivesForYears(Genome genome) => CreateLife(genome, randomSeed: 0, DateTimeOffset.UnixEpoch, CurrentRules.Version).Rest is not null;

    /// <summary>What <c>plant.rules_version</c> records: the rules, then the genome's catalogue, such as <c>R1 C1</c>.</summary>
    internal string DescribeVersions(Genome genome) =>
        string.Create(CultureInfo.InvariantCulture, $"R{CurrentRules.Version} C{genome.Catalogue.Version}");
}
