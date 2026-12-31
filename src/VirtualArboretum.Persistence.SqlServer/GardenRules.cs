using System.Text.Json;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// The numbers for what happens between plants (<c>rules/garden-rules.json</c>). They are apart from the plants' own rules, because they
/// change nothing about how a plant lives. What has happened is kept, so a new number counts only for hours that weren't worked out yet.
/// </summary>
/// <param name="Insects">How insects carry pollen.</param>
public sealed record GardenRules(InsectRules Insects)
{
    private static readonly JsonSerializerOptions Format = new(JsonSerializerOptions.Strict) { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    /// <summary>Reads the file.</summary>
    /// <exception cref="FormatException">It isn't a usable rules file.</exception>
    public static GardenRules Parse(string json)
    {
        GardenRules rules;
        try
        {
            rules = JsonSerializer.Deserialize<GardenRules>(json, Format) ?? throw new FormatException("Garden rules: the file is null.");
        }
        catch (JsonException problem)
        {
            throw new FormatException($"Garden rules: {problem.Message}", problem);
        }

        return new[] { rules.Insects.VisitsPerHour, rules.Insects.OwnPollenShare, rules.Insects.BranchShare }.All(share => share is >= 0 and <= 1)
            ? rules
            : throw new FormatException("Garden rules: a share has to be from 0 to 1.");
    }
}

/// <summary>How insects carry pollen (docs/spec/phase-3.md, F15; ADR 0036, Decisions 3 and 4, B2 and B3).</summary>
/// <param name="VisitsPerHour">The chance that one comes to a plant with an open flower in an hour that suits them.</param>
/// <param name="OwnPollenShare">How many of them bring pollen from the same plant.</param>
/// <param name="BranchShare">How many go to the mutated branch, if it has a flower too, and how many come from there.</param>
/// <param name="WarmFrom">From how many °C on they fly.</param>
public sealed record InsectRules(double VisitsPerHour, double OwnPollenShare, double BranchShare, double WarmFrom);
