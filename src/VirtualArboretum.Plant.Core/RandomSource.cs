namespace VirtualArboretum.Plant.Core;

/// <summary>
/// Repeatable random draws for one plant (ADR 0017, Decision 5a). Each draw is a pure function of the plant's seed,
/// a step index and a named purpose, so the order of draws never matters and a new kind of draw never shifts an
/// existing one. Not <see cref="Random"/>, whose seeded sequence may change between .NET versions.
/// </summary>
/// <remarks>Changing the mixing below would change the life of every plant. Golden values in the tests guard it.</remarks>
public readonly struct RandomSource(long seed)
{
    private const ulong GoldenGamma = 0x9E3779B97F4A7C15;

    /// <summary>A number from 0 up to, but not including, 1.</summary>
    /// <param name="step">The step the draw belongs to.</param>
    /// <param name="purpose">What the draw decides, such as <c>sport.locus</c>. Never reuse one for something else.</param>
    public double NextUnit(long step, string purpose) => (Bits(step, purpose) >> 11) * (1.0 / (1UL << 53));

    /// <summary>A whole number from 0 up to, but not including, <paramref name="count"/>.</summary>
    /// <param name="step">The step the draw belongs to.</param>
    /// <param name="purpose">What the draw decides.</param>
    /// <param name="count">How many outcomes there are, at least 1.</param>
    public int NextIndex(long step, string purpose, int count)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        return (int)Math.BigMul(Bits(step, purpose), (ulong)count, out _);
    }

    private ulong Bits(long step, string purpose)
    {
        ArgumentException.ThrowIfNullOrEmpty(purpose);

        unchecked
        {
            var bits = Mix((ulong)seed + GoldenGamma);
            bits = Mix((bits ^ (ulong)step) + GoldenGamma);
            return Mix((bits ^ Hash(purpose)) + GoldenGamma);
        }
    }

    // SplitMix64's finaliser.
    private static ulong Mix(ulong value)
    {
        unchecked
        {
            value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9;
            value = (value ^ (value >> 27)) * 0x94D049BB133111EB;
            return value ^ (value >> 31);
        }
    }

    // FNV-1a, 64-bit, over the UTF-16 code units. string.GetHashCode differs on every run.
    private static ulong Hash(string text)
    {
        unchecked
        {
            var hash = 0xCBF29CE484222325;
            foreach (var character in text)
            {
                hash = (hash ^ character) * 0x100000001B3;
            }

            return hash;
        }
    }
}
