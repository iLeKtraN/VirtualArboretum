namespace VirtualArboretum.Plant.Core;

/// <summary>
/// The environment port (SPEC §5, ADR 0019): the world as one plant sees it. The host hands the core an
/// environment already set up for the plant's place, so the core never holds a location.
/// </summary>
/// <remarks>
/// Every adapter guarantees that:
/// <list type="bullet">
/// <item>an answer about the past never changes; an answer about the future may, until it arrives;</item>
/// <item>the same instant gives the same answer, whatever was asked before or in what order;</item>
/// <item>a call does no I/O, and instants up to <see cref="EnvironmentPort.Horizon"/> ahead are answered;</item>
/// <item>fractional values are rounded to <see cref="EnvironmentPort.Decimals"/> places;</item>
/// <item>a missing answer is an exception, never a guess.</item>
/// </list>
/// </remarks>
public interface IEnvironment
{
    /// <summary>Conditions at an instant.</summary>
    /// <param name="worldTime">Any UTC instant, not only step starts.</param>
    /// <exception cref="ArgumentException"><paramref name="worldTime"/> is not UTC.</exception>
    EnvironmentSnapshot Sample(DateTimeOffset worldTime);
}
