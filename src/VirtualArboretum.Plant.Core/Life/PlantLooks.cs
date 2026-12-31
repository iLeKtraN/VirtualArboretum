namespace VirtualArboretum.Plant.Core.Life;

/// <summary>
/// What can be seen of a plant, and nothing else (SPEC §6.1). The page draws from this, so it must never hold a genome,
/// a stress number or a hidden trait that hasn't shown.
/// </summary>
/// <remarks>
/// Counts can have a fraction, so that the picture grows smoothly: 3.4 pairs of leaves are three full pairs and a fourth
/// that is 40% grown.
/// </remarks>
public sealed record PlantLooks
{
    /// <summary>Height above the soil.</summary>
    public required double HeightCm { get; init; }

    /// <summary>Pairs of true leaves grown so far, the fallen ones included.</summary>
    public required double LeafPairs { get; init; }

    /// <summary>How many of those have dropped, from the lowest up.</summary>
    public required double FallenLeafPairs { get; init; }

    /// <summary>Side shoots, without the mutated branch.</summary>
    public required double SideShoots { get; init; }

    /// <summary>The flowers.</summary>
    public required FlowerLooks Flowers { get; init; }

    /// <summary>0 is upright and 1 is hanging down.</summary>
    public required double Droop { get; init; }

    /// <summary>0 is fresh and 1 is brown all over.</summary>
    public required double Browning { get; init; }

    /// <summary>Whether it is day where the plant is.</summary>
    public required bool IsDaylight { get; init; }

    /// <summary>Leaves and petals of the plant itself.</summary>
    public required PartLooks Plant { get; init; }

    /// <summary>The mutated branch, or null if there never was one.</summary>
    public required BranchLooks? Branch { get; init; }

    /// <summary>What a plant with several woody stems shows besides, or null for one with a single green stem.</summary>
    public required BushLooks? Bush { get; init; }
}

/// <summary>A bush (ADR 0037, Decision 7).</summary>
/// <param name="Stems">Woody stems from the ground. There are more each year.</param>
/// <param name="LeafSize">0 to 1. After a winter its leaves come out again, all at once and small at first.</param>
/// <param name="Autumn">0 is green and 1 is red and gold all over, just before its rest.</param>
/// <param name="IsAsleep">Whether it rests, with bare twigs.</param>
public sealed record BushLooks(double Stems, double LeafSize, double Autumn, bool IsAsleep);

/// <summary>
/// The flower heads. Each number counts from the oldest head up and is part of the one before it: of the buds formed some
/// have opened, and of those some are spent or have become pods. A pod is no longer a flower, spent or not. Pruned heads
/// are in none of these.
/// </summary>
/// <param name="Pruned">How many heads were pruned in this flowering. They were the oldest, so the oldest one left has this number, counted from 0.</param>
public sealed record FlowerLooks(double Buds, double Opened, double Spent, double Pods, int Pruned);

/// <summary>The branch that mutated.</summary>
/// <param name="Size">0 to 1, where 1 is a full-grown side shoot.</param>
/// <param name="Part">How its leaves and petals look, or null once it is cut and only a stub is left.</param>
public sealed record BranchLooks(double Size, PartLooks? Part);

/// <summary>How the leaves and petals of the plant, or of its mutated branch, look.</summary>
public sealed record PartLooks
{
    /// <summary>The shape of the leaves.</summary>
    public required LeafForm LeafForm { get; init; }

    /// <summary>Whether the leaves have glands.</summary>
    public required bool HasGlands { get; init; }

    /// <summary>How hairy the leaves are, 0 to 1.</summary>
    public required double Hairs { get; init; }

    /// <summary>The colour of the petals. Null only where it is held back because nobody can have seen it yet.</summary>
    public required FlowerColour? FlowerColour { get; init; }

    /// <summary>The form of the flowers, or null like their colour.</summary>
    public required PetalForm? PetalForm { get; init; }

    // Hidden traits (SPEC §6.3), each null or false until it has shown, and while it can't be seen.

    /// <summary>Whether the leaves are sticky traps.</summary>
    public required bool HasStickyTraps { get; init; }

    /// <summary>The light the leaves give now.</summary>
    public required GlowLooks? Glow { get; init; }

    /// <summary>The animal the petals look like.</summary>
    public required MimicryLooks? Mimicry { get; init; }

    /// <summary>How fast the leaves close when touched, 0 to 1.</summary>
    public required double? ClosingSpeed { get; init; }

    /// <summary>How strongly the flowers smell now, 0 to 1.</summary>
    public required double? Scent { get; init; }

    /// <summary>The hue the leaves have changed to for now, 0 to 1.</summary>
    public required double? MoodHue { get; init; }

    /// <summary>How long the thorns are, 0 to 1.</summary>
    public required double? ThornLength { get; init; }

    /// <summary>How densely frost flowers cover the leaves, 0 to 1. The first frost draws them and they stay.</summary>
    public required double? FrostPattern { get; init; }

    /// <summary>How strongly the petals shimmer, 0 to 1.</summary>
    public required double? Iridescence { get; init; }

    /// <summary>Flowers that open for the full moon.</summary>
    public required MoonBloomLooks? MoonBloom { get; init; }

    /// <summary>The hue of the sap that has set to crystals where it was cut, 0 to 1. The first pruning shows it and it stays.</summary>
    public required double? SapHue { get; init; }

    /// <summary>Whether it turns after the sun now. False at rest.</summary>
    public required bool FollowsSun { get; init; }

    /// <summary>What its pods do, from its first seeding on.</summary>
    public required PodSound? PodSound { get; init; }

    /// <summary>How its stems grow, if not upright.</summary>
    public required StemHabit? StemHabit { get; init; }
}

/// <summary>Flowers that open for the full moon.</summary>
/// <param name="IsOpen">Whether they are open now. At other times those that count as opened are closed.</param>
public sealed record MoonBloomLooks(bool IsOpen);

/// <summary>What dry pods do.</summary>
public enum PodSound
{
    /// <summary>They rattle when they move.</summary>
    Rattling,

    /// <summary>They burst with a pop.</summary>
    Popping,
}

/// <summary>A way for stems to grow other than upright.</summary>
public enum StemHabit
{
    /// <summary>Hanging down.</summary>
    Weeping,

    /// <summary>Twisted like a corkscrew.</summary>
    Corkscrew,
}

/// <summary>Light from the leaves.</summary>
/// <param name="Hue">0 to 1, from green over cyan to blue.</param>
/// <param name="Strength">0 to 1.</param>
/// <param name="IsPulsing">Whether it swells and fades.</param>
public sealed record GlowLooks(double Hue, double Strength, bool IsPulsing);

/// <summary>Petals that look like an animal.</summary>
/// <param name="Pattern">Which.</param>
/// <param name="Fidelity">How true to life, 0 to 1.</param>
public sealed record MimicryLooks(MimicryPattern Pattern, double Fidelity);

/// <summary>What a seed says about itself before it is planted (SPEC §6.5): only what shows on an ordinary plant.</summary>
/// <param name="Looks">The plant well kept and in its first full flower.</param>
/// <param name="LifeDays">About how many days it lives if well kept.</param>
/// <param name="GrowsToCm">How tall such plants can get.</param>
/// <param name="GrowsOnAfterFlowering">Whether it flowers well before it is as tall as that.</param>
public sealed record SeedPacket(PlantLooks Looks, double LifeDays, HeightRange GrowsToCm, bool GrowsOnAfterFlowering);

/// <summary>
/// The full heights that well-kept plants of one kind can have, in centimetres. It is rounded outward to simple steps, so
/// that it doesn't tell the exact value of the gene (SPEC §6.5).
/// </summary>
/// <param name="From">The least.</param>
/// <param name="To">The greatest.</param>
public sealed record HeightRange(int From, int To)
{
    /// <param name="height">What the genes say.</param>
    /// <param name="spread">The standard deviation between plants. None is further off than three times this (ADR 0025).</param>
    internal static HeightRange Of(decimal height, decimal spread)
    {
        // The largest of 1, 2, 5, 10, 20, 50 ... that is no more than a tenth of the height.
        var step = 1;
        foreach (var next in new[] { 2, 5, 10, 20, 50, 100, 200, 500 })
        {
            step = next * 10 <= height ? next : step;
        }

        return new HeightRange(
            (int)Math.Floor(height * (1 - (3 * spread)) / step) * step,
            (int)Math.Ceiling(height * (1 + (3 * spread)) / step) * step);
    }
}

/// <summary>The shape of a leaf.</summary>
public enum LeafForm
{
    /// <summary>Flat.</summary>
    Flat,

    /// <summary>Cupped.</summary>
    Cupped,
}

/// <summary>The colour of the petals.</summary>
public enum FlowerColour
{
    /// <summary>Red.</summary>
    Red,

    /// <summary>Yellow.</summary>
    Yellow,

    /// <summary>White.</summary>
    White,
}

/// <summary>The form of a flower.</summary>
public enum PetalForm
{
    /// <summary>One ring of petals.</summary>
    Single,

    /// <summary>Many petals.</summary>
    Double,
}

/// <summary>What a flower pretends to be.</summary>
public enum MimicryPattern
{
    /// <summary>Eye-spots.</summary>
    EyeSpots,

    /// <summary>A bee-shaped lip.</summary>
    Bee,

    /// <summary>A moth's wings.</summary>
    MothWing,
}
