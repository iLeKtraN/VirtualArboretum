using System.Text.Json;
using System.Text.Json.Serialization;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>What the plants of a variety have in common (docs/spec/phase-3.md, F26). All of it was seen on them.</summary>
/// <param name="Traits">Codes of the hidden traits they have shown, in alphabetical order.</param>
internal sealed record VarietyLooks(FlowerColour FlowerColour, PetalForm PetalForm, LeafForm LeafForm, bool HasGlands, IReadOnlyList<string> Traits)
{
    private static readonly JsonSerializerOptions Format = new(JsonSerializerOptions.Strict)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false) },
    };

    public static VarietyLooks Create(Character character, IEnumerable<string> traits)
    {
        var (flowerColour, petalForm, leafForm, hasGlands) = character;
        return new VarietyLooks(flowerColour, petalForm, leafForm, hasGlands, [.. traits.Order(StringComparer.Ordinal)]);
    }

    public static VarietyLooks Parse(string text) => JsonSerializer.Deserialize<VarietyLooks>(text, Format)!;

    /// <summary>The same looks always give the same text, which is how <c>variety.looks</c> tells them apart.</summary>
    public string Write() => JsonSerializer.Serialize(this, Format);

    /// <summary>
    /// Whether nothing seen of a plant so far says that it is something else (F27). A trait that it lacks counts once its flowers are over.
    /// </summary>
    public bool CanBe(Phenotype phenotype, PlantCheckpoint plant)
    {
        var character = Character.Of(phenotype);
        var hasFlowered = plant.State.Development.Cycle > 1; // a shrub that is back to leaves
        var shown = plant.State.DiscoveredTraits.Where(code => phenotype.HasTrait(code) && Character.ShowsByItself(code)).ToHashSet();
        return (plant.Stage < LifeStage.Vegetative || (character.LeafForm, character.HasGlands) == (LeafForm, HasGlands))
            && ((plant.Stage < LifeStage.Flowering && !hasFlowered) || (character.FlowerColour, character.PetalForm) == (FlowerColour, PetalForm))
            && shown.IsSubsetOf(Traits)
            && ((plant.Stage < LifeStage.Seeding && !hasFlowered) || Traits.Where(Character.ShowsByItself).All(shown.Contains));
    }
}
