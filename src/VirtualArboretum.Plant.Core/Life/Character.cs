using VirtualArboretum.Plant.Core.Genetics;

namespace VirtualArboretum.Plant.Core.Life;

/// <summary>The forms and colours that every plant shows once it has leaves and flowers. They tell varieties apart (docs/spec/phase-3.md, F26).</summary>
public sealed record Character(FlowerColour FlowerColour, PetalForm PetalForm, LeafForm LeafForm, bool HasGlands)
{
    // Those in PlantWalk.Shows that need no more than leaves or flowers, and a day and a night.
    private static readonly HashSet<string> ShownByEveryPlant = ["CARN", "LUM", "NFR", "MIME", "MIMB", "MIMM", "IRI", "SUN", "FRMW", "FRMK"];

    /// <summary>What these genes look like.</summary>
    public static Character Of(Phenotype phenotype)
    {
        ArgumentNullException.ThrowIfNull(phenotype);
        return new Character(
            Enum.Parse<FlowerColour>(phenotype.GetAllele("FLC").Name),
            Enum.Parse<PetalForm>(phenotype.GetAllele("FLD").Name),
            Enum.Parse<LeafForm>(phenotype.GetAllele("LFC").Name),
            phenotype.GetAllele("GLD").Symbol == "g");
    }

    /// <summary>
    /// Whether every plant that has a hidden trait shows it within a day of its first flower. The others wait for something, such as
    /// frost, a touch or a full moon, so that a plant without one may only not have shown it.
    /// </summary>
    public static bool ShowsByItself(string traitCode) => ShownByEveryPlant.Contains(traitCode);
}
