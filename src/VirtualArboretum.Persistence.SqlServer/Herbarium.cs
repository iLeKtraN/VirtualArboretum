using System.Collections.Concurrent;
using System.Text.Json;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// The kinds, colours, forms and hidden traits that a gardener's plants have shown, each with the first plant that did
/// (docs/spec/phase-3.md, F11 to F13).
/// </summary>
/// <remarks>
/// Nothing is stored for it. It is read from what could be seen of each plant hour by hour, so it can't tell more than
/// the gardener could have seen, and past plants count from the first. A plant that lives no further is worked out once
/// for as long as the program runs.
/// </remarks>
public sealed class Herbarium
{
    private readonly string _connectionString;
    private readonly GardenStore _garden;
    private readonly PlantStore _plants;
    private readonly PlantWorld _world;
    private readonly ConcurrentDictionary<Guid, List<Finding>> _finished = [];

    /// <param name="connectionString">The project's database.</param>
    /// <param name="garden">Whose plants there were.</param>
    /// <param name="plants">What works a life out again.</param>
    /// <param name="world">What traits are called.</param>
    public Herbarium(string connectionString, GardenStore garden, PlantStore plants, PlantWorld world)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentNullException.ThrowIfNull(garden);
        ArgumentNullException.ThrowIfNull(plants);
        ArgumentNullException.ThrowIfNull(world);
        (_connectionString, _garden, _plants, _world) = (connectionString, garden, plants, world);
    }

    /// <summary>One specimen for everything that was seen, by group and then by when it was first seen.</summary>
    public async Task<IReadOnlyList<Specimen>> ReadAsync(long gardenerId, CancellationToken cancellationToken = default)
    {
        var found = new List<Specimen>();
        foreach (var plant in await _garden.ListAllAsync(gardenerId, cancellationToken))
        {
            found.AddRange((await ReadPlantAsync(plant, cancellationToken)).Select(finding => new Specimen(plant, finding)));
        }

        return
        [
            .. found
                .GroupBy(specimen => (specimen.Finding.Group, specimen.Finding.Code))
                .Select(same => same.MinBy(specimen => specimen.Finding.SeenAt)!)
                .OrderBy(specimen => specimen.Finding.Group)
                .ThenBy(specimen => specimen.Finding.SeenAt),
        ];
    }

    /// <summary>A plant at its finest while in flower, or null if it hasn't flowered, and the hidden traits seen on it (F25).</summary>
    public async Task<(PlantMoment? InFlower, IReadOnlyList<string> Traits)> ReadInFlowerAsync(PlantSummary plant, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plant);
        var findings = await ReadPlantAsync(plant, cancellationToken);
        return (
            findings.Where(finding => finding.Group == SpecimenGroup.FlowerColour).Select(finding => finding.Pressed).MaxBy(moment => Finest(moment.Looks)),
            [.. findings.Where(finding => finding.Group == SpecimenGroup.HiddenTrait).Select(finding => finding.Code)]);
    }

    private async Task<List<Finding>> ReadPlantAsync(PlantSummary plant, CancellationToken cancellationToken)
    {
        if (_finished.TryGetValue(plant.PublicId, out var known))
        {
            return known;
        }

        var findings = new List<Finding>();
        if (await _plants.ReplayAsync(plant.PublicId, cancellationToken) is { } life)
        {
            var moments = life.Moments.Where(moment => moment.Stage != LifeStage.Seed).ToList();
            if (plant.Kind.Pure is { } kind)
            {
                Find(SpecimenGroup.Kind, kind.Code, kind.Name, _ => true);
            }

            foreach (var colour in Enum.GetValues<FlowerColour>())
            {
                Find(SpecimenGroup.FlowerColour, CodeOf(colour), null, looks => HasFlower(looks, part => part.FlowerColour == colour));
            }

            foreach (var form in Enum.GetValues<PetalForm>())
            {
                Find(SpecimenGroup.PetalForm, CodeOf(form), null, looks => HasFlower(looks, part => part.PetalForm == form));
            }

            foreach (var form in Enum.GetValues<LeafForm>())
            {
                Find(SpecimenGroup.LeafForm, CodeOf(form), null,
                    looks => looks.LeafPairs - looks.FallenLeafPairs >= 1 && Has(looks, part => part.LeafForm == form));
            }

            foreach (var (code, at) in await ReadDiscoveriesAsync(plant.PublicId, cancellationToken))
            {
                Find(SpecimenGroup.HiddenTrait, code, _world.NameTrait(code), _ => true, from: at);
            }

            void Find(SpecimenGroup group, string code, string? name, Func<PlantLooks, bool> shows, DateTimeOffset? from = null)
            {
                var seen = moments.Where(moment => moment.At >= (from ?? DateTimeOffset.MinValue) && shows(moment.Looks)).ToList();
                if (seen.Count > 0)
                {
                    findings.Add(new Finding(group, code, name, from ?? seen[0].At, seen.MaxBy(moment => Finest(moment.Looks))!));
                }
            }
        }

        // Kept only if nothing more can be seen of it.
        if (!plant.IsAlive || plant.ClearedAt is not null)
        {
            _finished.TryAdd(plant.PublicId, findings);
        }

        return findings;
    }

    // With the most open flowers, then upright and green, and then the tallest: what a botanist would press.
    private static (double, double, double) Finest(PlantLooks looks) =>
        (Math.Floor(OpenFlowers(looks.Flowers)), -Math.Round(looks.Droop + looks.Browning, 1), looks.HeightCm);

    private static string CodeOf(Enum value) => JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString());

    private static double OpenFlowers(FlowerLooks flowers) => flowers.Opened - flowers.Spent;

    private static bool HasFlower(PlantLooks looks, Func<PartLooks, bool> shows) => OpenFlowers(looks.Flowers) >= 1 && Has(looks, shows);

    private static bool Has(PlantLooks looks, Func<PartLooks, bool> shows) =>
        shows(looks.Plant) || (looks.Branch is { Size: > 0.5, Part: { } part } && shows(part));

    private Task<List<(string Code, DateTimeOffset At)>> ReadDiscoveriesAsync(Guid plant, CancellationToken cancellationToken) => Work.ReadAsync(
        _connectionString,
        $"""
        SELECT JSON_VALUE(e.detail, '$.trait'), MIN(e.occurred_at)
        FROM dbo.plant_event AS e WITH (FORCESEEK) JOIN dbo.plant AS p ON p.plant_id = e.plant_id
        WHERE p.public_id = @plant AND e.kind = '{PlantEventKinds.TraitDiscovered}'
        GROUP BY JSON_VALUE(e.detail, '$.trait');
        """,
        reader => (reader.GetString(0), reader.GetDateTimeOffset(1)),
        cancellationToken,
        ("@plant", plant));
}

/// <summary>What a mount in the herbarium is for.</summary>
public enum SpecimenGroup
{
    /// <summary>A kind of plant.</summary>
    Kind,

    /// <summary>A colour of open flowers.</summary>
    FlowerColour,

    /// <summary>A form of open flowers.</summary>
    PetalForm,

    /// <summary>A form of leaves.</summary>
    LeafForm,

    /// <summary>A hidden trait that was discovered.</summary>
    HiddenTrait,
}

/// <summary>Something a plant has shown.</summary>
/// <param name="Group">What sort of thing.</param>
/// <param name="Code">Which: a founder, a form, a colour or a trait.</param>
/// <param name="Name">What it is called, for kinds and traits.</param>
/// <param name="SeenAt">When it first could be seen.</param>
/// <param name="Pressed">The plant at its finest while it showed it.</param>
public sealed record Finding(SpecimenGroup Group, string Code, string? Name, DateTimeOffset SeenAt, PlantMoment Pressed);

/// <summary>A pressed plant in the herbarium.</summary>
/// <param name="Plant">The first plant that showed it.</param>
/// <param name="Finding">What it showed.</param>
public sealed record Specimen(PlantSummary Plant, Finding Finding);
