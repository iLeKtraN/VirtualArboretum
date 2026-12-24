namespace VirtualArboretum.Api.Tests;

public class PasswordToolTests
{
    [Fact]
    public void PrintsOnlyTheHash()
    {
        var output = new StringWriter();
        Assert.Equal(0, PasswordTool.Run(new StringReader("correct horse battery\n"), output, TextWriter.Null));
        Assert.DoesNotContain("horse", output.ToString());
        Assert.True(output.ToString().Trim().Length > 60);
    }

    [Fact]
    public void RefusesAShortPassword() =>
        Assert.Equal(1, PasswordTool.Run(new StringReader("short\n"), TextWriter.Null, TextWriter.Null));
}
