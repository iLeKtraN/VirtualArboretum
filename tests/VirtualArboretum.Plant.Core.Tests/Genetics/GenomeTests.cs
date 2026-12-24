using VirtualArboretum.Plant.Core.Genetics;

namespace VirtualArboretum.Plant.Core.Tests.Genetics;

public class GenomeTests
{
    // The migration runner stored this hash when it loaded annual-01 (ADR 0014). It must never change.
    private const string FounderHash = "9CC6912AF6686BCD20B98A7080FEF2D7EC57F8D09E2E4CF2B1D8260ED88267B7";

    [Fact]
    public void FounderHashMatchesTheDatabase() =>
        Assert.Equal(FounderHash, Convert.ToHexString(TestGenetics.Founder.Hash.AsSpan()));

    [Fact]
    public void CanonicalTextReadsBackAsTheSameGenome()
    {
        var founder = TestGenetics.Founder;
        var copy = Genome.Parse(founder.CanonicalText, TestGenetics.Catalogue);

        Assert.Equal(founder, copy);
        Assert.Equal(founder.Hash.AsSpan(), copy.Hash.AsSpan());
        Assert.StartsWith("VA1 C1\nPACE=1.00 GF=a ", founder.CanonicalText);
    }

    [Fact]
    public void AnyChangeMakesAnotherGenome()
    {
        var changed = TestGenetics.FounderWith("FLC=W");

        Assert.NotEqual(TestGenetics.Founder, changed);
        Assert.False(TestGenetics.Founder.Hash.SequenceEqual(changed.Hash));
    }

    [Fact]
    public void SwappedParentsMakeAnotherGenome() =>
        Assert.NotEqual(
            TestGenetics.Founder,
            Genome.FromStrands(TestGenetics.FounderStrands[1], TestGenetics.FounderStrands[0], TestGenetics.Catalogue));

    [Theory]
    [InlineData("FLC=r")] // case matters
    [InlineData("FLC=")]
    [InlineData("FLC=R=R")]
    [InlineData("MAT=75.0")] // one spelling only
    [InlineData("PACE=1")]
    [InlineData("PACE=01.00")]
    [InlineData("PACE=+1.00")]
    [InlineData("PACE=1,00")]
    [InlineData("VIG=.55")]
    [InlineData("PACE=0.24")] // out of range
    [InlineData("PACE=32.01")]
    [InlineData("VIG=-0.10")]
    public void ValueThatIsNotCanonicalIsRefused(string value) =>
        Assert.Throws<FormatException>(() => TestGenetics.FounderWith(value));

    [Theory]
    [InlineData("PACE=0.25")]
    [InlineData("PACE=32.00")]
    public void RangeLimitsAreAccepted(string value) => Assert.NotNull(TestGenetics.FounderWith(value));

    public static TheoryData<string> BadTexts
    {
        get
        {
            var text = TestGenetics.Founder.CanonicalText;
            return
            [
                "",
                text.TrimEnd('\n'),
                text + "\n",
                text.Replace("\n", "\r\n", StringComparison.Ordinal),
                text.Replace("VA1", "VA2", StringComparison.Ordinal),
                text.Replace("C1\n", "C2\n", StringComparison.Ordinal),
                text.Replace("GF=a ", "", StringComparison.Ordinal),
                text.Replace("GF=a ", "GF=a  ", StringComparison.Ordinal),
                text.Replace("PACE=1.00 GF=a", "GF=a PACE=1.00", StringComparison.Ordinal),
                text.Replace("GF=a", "NEW=a", StringComparison.Ordinal),
                text.Replace("RBL2=B\n", "RBL2=B \n", StringComparison.Ordinal),
            ];
        }
    }

    [Theory]
    [MemberData(nameof(BadTexts))]
    public void TextThatIsNotCanonicalIsRefused(string text) =>
        Assert.Throws<FormatException>(() => Genome.Parse(text, TestGenetics.Catalogue));
}
