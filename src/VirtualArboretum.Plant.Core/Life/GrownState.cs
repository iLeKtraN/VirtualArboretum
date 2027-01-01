namespace VirtualArboretum.Plant.Core.Life;

/// <summary>What a full-grown plant does in some season.</summary>
public enum GrownState
{
    /// <summary>It has leaves, and no buds yet.</summary>
    Leaves,

    /// <summary>It is in flower.</summary>
    Flowers,

    /// <summary>It bears ripe pods.</summary>
    Pods,

    /// <summary>It sleeps through the winter.</summary>
    Asleep,
}
