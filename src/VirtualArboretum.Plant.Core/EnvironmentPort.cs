namespace VirtualArboretum.Plant.Core;

/// <summary>Constants and checks shared by every environment adapter (ADR 0019, P2, P3 and P6).</summary>
public static class EnvironmentPort
{
    /// <summary>Decimal places kept in every fractional value, matching the plant state (ADR 0015).</summary>
    public const int Decimals = 6;

    /// <summary>How far ahead an adapter must answer: the prediction horizon (ADR 0017).</summary>
    public static readonly TimeSpan Horizon = TimeSpan.FromDays(14);

    /// <summary>Throws unless <paramref name="worldTime"/> has a zero offset.</summary>
    public static void RequireUtc(DateTimeOffset worldTime)
    {
        if (worldTime.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException($"World time must be UTC, but its offset is {worldTime.Offset}.", nameof(worldTime));
        }
    }
}
