using System.Text.Json;
using System.Text.Json.Serialization;
using VirtualArboretum.Environment.World;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// Which founders' seeds are offered when, and their Latin names: the reviewed file <c>shelf/seed-shelf.json</c>
/// (docs/spec/phase-2.md, R25, R26; ADR 0032, Decision 4). Unlike a founder, it can be corrected later.
/// </summary>
public sealed class SeedShelf
{
    private static readonly JsonSerializerOptions Format = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false) },
    };

    private readonly Dictionary<string, ShelfEntry> _entries;

    private SeedShelf(IEnumerable<ShelfEntry> entries) => _entries = entries.ToDictionary(entry => entry.Founder);

    /// <summary>Every founder on the shelf at some time of the year.</summary>
    public IReadOnlyCollection<ShelfEntry> Entries => _entries.Values;

    /// <summary>Reads the file.</summary>
    /// <exception cref="FormatException">It names a founder twice, or there isn't exactly one seed for each season.</exception>
    public static SeedShelf Parse(string json)
    {
        var entries = JsonSerializer.Deserialize<ShelfFile>(json, Format)!.Seeds;
        if (entries.DistinctBy(entry => entry.Founder).Count() != entries.Count)
        {
            throw new FormatException("The seed shelf has a founder twice.");
        }

        if (!entries.Select(entry => entry.Season).OfType<Season>().Order().SequenceEqual(Enum.GetValues<Season>()))
        {
            throw new FormatException("The seed shelf needs one seed for each season.");
        }

        return new SeedShelf(entries);
    }

    /// <summary>A founder's place on the shelf, or null if its seed is never offered.</summary>
    public ShelfEntry? Find(string? founderCode) => founderCode is null ? null : _entries.GetValueOrDefault(founderCode);

    private sealed record ShelfFile(IReadOnlyList<ShelfEntry> Seeds);
}

/// <summary>One founder's seed on the shelf.</summary>
/// <param name="Founder">The founder's code.</param>
/// <param name="LatinName">What it is called in Latin.</param>
/// <param name="Season">When it can be taken, or null if it is always there.</param>
/// <param name="SaplingSeason">When there is a sapling of it too, or null for never (docs/spec/phase-3.md, F30).</param>
public sealed record ShelfEntry(string Founder, string LatinName, Season? Season, Season? SaplingSeason = null);
