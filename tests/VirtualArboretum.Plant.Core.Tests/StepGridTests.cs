namespace VirtualArboretum.Plant.Core.Tests;

public class StepGridTests
{
    private static readonly DateTimeOffset Boundary = new(2027, 3, 14, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public void OnlyWholeUtcHoursAreOnTheGrid()
    {
        Assert.True(StepGrid.IsOnGrid(Boundary));
        Assert.False(StepGrid.IsOnGrid(Boundary.AddMilliseconds(1)));
        Assert.False(StepGrid.IsOnGrid(Boundary.AddMinutes(30)));
        Assert.False(StepGrid.IsOnGrid(Boundary.ToOffset(TimeSpan.FromHours(-8))));
    }

    [Theory]
    [InlineData("2027-03-14T14:00:00Z", "2027-03-14T14:00:00Z", "2027-03-14T14:00:00Z")]
    [InlineData("2027-03-14T14:00:00.001Z", "2027-03-14T14:00:00Z", "2027-03-14T15:00:00Z")]
    [InlineData("2027-03-14T23:59:59.999Z", "2027-03-14T23:00:00Z", "2027-03-15T00:00:00Z")]
    public void FindsTheBoundariesAroundATime(string time, string before, string after)
    {
        Assert.Equal(DateTimeOffset.Parse(before), StepGrid.AtOrBefore(DateTimeOffset.Parse(time)));
        Assert.Equal(DateTimeOffset.Parse(after), StepGrid.AtOrAfter(DateTimeOffset.Parse(time)));
    }

    [Fact]
    public void RefusesATimeThatIsNotUtc() =>
        Assert.Throws<ArgumentException>(() => StepGrid.AtOrBefore(new DateTimeOffset(2027, 3, 14, 14, 0, 0, TimeSpan.FromHours(1))));
}
