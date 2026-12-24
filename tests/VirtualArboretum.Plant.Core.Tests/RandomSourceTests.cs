namespace VirtualArboretum.Plant.Core.Tests;

public class RandomSourceTests
{
    // Worked out by a separate implementation. If these change, every plant's life changes.
    [Theory]
    [InlineData(0L, 0L, "sport.happens", 0.838270969863098, 20)]
    [InlineData(42L, 0L, "sport.happens", 0.45070149913350177, 10)]
    [InlineData(42L, 1L, "sport.happens", 0.05825721106865567, 1)]
    [InlineData(42L, 0L, "sport.locus", 0.7369603365042865, 17)]
    [InlineData(-1L, 650L, "sport.locus", 0.4053319425728942, 9)]
    [InlineData(9223372036854775807L, 1099511627776L, "a", 0.734219205026161, 17)]
    public void DrawsNeverChange(long seed, long step, string purpose, double unit, int index)
    {
        var random = new RandomSource(seed);

        Assert.Equal(unit, random.NextUnit(step, purpose));
        Assert.Equal(index, random.NextIndex(step, purpose, 24));
    }

    [Fact]
    public void OrderOfDrawsDoesNotMatter()
    {
        var random = new RandomSource(7);
        var before = random.NextUnit(5, "sport.locus");
        _ = random.NextUnit(5, "something.new");

        Assert.Equal(before, random.NextUnit(5, "sport.locus"));
    }

    [Fact]
    public void DrawsAreSpreadEvenlyAcrossSeedsStepsAndPurposes()
    {
        const int Draws = 24_000;
        AssertEven(Enumerable.Range(0, Draws).Select(seed => new RandomSource(seed).NextIndex(0, "sport.locus", 24)));
        AssertEven(Enumerable.Range(0, Draws).Select(step => new RandomSource(1).NextIndex(step, "sport.locus", 24)));
        AssertEven(Enumerable.Range(0, Draws).Select(number => new RandomSource(1).NextIndex(0, $"purpose.{number}", 24)));

        // 1,000 expected in each of the 24 outcomes; 150 is nearly five standard deviations.
        static void AssertEven(IEnumerable<int> draws)
        {
            var counts = draws.CountBy(draw => draw).ToDictionary();
            Assert.Equal(24, counts.Count);
            Assert.All(counts.Values, count => Assert.InRange(count, 850, 1150));
        }
    }

    [Fact]
    public void ImpossibleDrawsAreRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RandomSource(1).NextIndex(0, "a", 0));
        Assert.Throws<ArgumentException>(() => new RandomSource(1).NextUnit(0, ""));
    }
}
