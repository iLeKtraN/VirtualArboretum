namespace VirtualArboretum.Plant.Core.Life;

/// <summary>
/// How far one plant is from what its genes alone would give (ADR 0025), each as a factor around 1. It is settled by the
/// plant's own seed for its whole life, and is not inherited.
/// </summary>
/// <param name="Height">On <c>HGT</c>.</param>
/// <param name="Maturity">On <c>MAT</c>, the time to the first flower.</param>
/// <param name="Longevity">On <c>LONG</c>, the time from the first flower to death.</param>
internal sealed record Individuality(double Height, double Maturity, double Longevity)
{
    /// <summary>A plant exactly as its genes give it.</summary>
    public static readonly Individuality None = new(Height: 1, Maturity: 1, Longevity: 1);

    // The sum of three draws from 0 to 1 has a mean of 1.5 and a standard deviation of 0.5.
    private const int Draws = 3;

    /// <param name="seed">The plant's own seed.</param>
    /// <param name="spread">The standard deviation. No factor is further from 1 than three times this.</param>
    public static Individuality Draw(long seed, double spread)
    {
        var random = new RandomSource(seed);
        return new Individuality(Factor("individual.height"), Factor("individual.maturity"), Factor("individual.longevity"));

        double Factor(string purpose)
        {
            var sum = 0.0;
            for (var draw = 0; draw < Draws; draw++)
            {
                sum += random.NextUnit(draw, purpose);
            }

            return 1 + (spread * ((sum * 2) - Draws));
        }
    }
}
