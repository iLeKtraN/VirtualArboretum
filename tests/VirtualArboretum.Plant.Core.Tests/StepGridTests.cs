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
}
