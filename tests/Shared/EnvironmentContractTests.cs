using VirtualArboretum.Plant.Core;

namespace VirtualArboretum.Tests.Shared;

/// <summary>
/// The promises every environment adapter makes (SPEC §5, ADR 0019 P8). Link this file into the adapter's
/// test project and derive a class that creates the adapter. Value ranges are enforced by
/// <see cref="EnvironmentSnapshot"/>, so sampling a whole year covers them.
/// </summary>
public abstract class EnvironmentContractTests
{
    private static readonly DateTimeOffset Start = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset[] HoursOfAYear =
        [.. Enumerable.Range(0, 365 * 24).Select(hour => Start.AddHours(hour))];

    /// <summary>The adapter, able to answer for all of 2027 and the two weeks after.</summary>
    protected abstract IEnvironment CreateEnvironment();

    [Fact]
    public void SameInstantGivesTheSameAnswerInAnyOrder()
    {
        var environment = CreateEnvironment();
        var inOrder = HoursOfAYear.ToDictionary(time => time, environment.Sample);

        var shuffled = HoursOfAYear.ToArray();
        new Random(1).Shuffle(shuffled);

        Assert.All(shuffled, time => Assert.Equal(inOrder[time], environment.Sample(time)));
    }

    [Fact]
    public void SeparateInstancesAgree()
    {
        var first = CreateEnvironment();
        var second = CreateEnvironment();

        Assert.All(HoursOfAYear, time => Assert.Equal(first.Sample(time), second.Sample(time)));
    }

    [Fact]
    public void FractionsAreRounded()
    {
        var environment = CreateEnvironment();

        Assert.All(HoursOfAYear, time =>
        {
            var snapshot = environment.Sample(time.AddMinutes(17));
            AssertRounded(snapshot.SunAzimuthDegrees ?? 0);
            AssertRounded(snapshot.MoonPhase);
            AssertRounded(snapshot.Evaporation);
            AssertRounded(snapshot.SoilNutrients);
            AssertRounded(snapshot.TenDayTemperature ?? 0);
        });
    }

    [Fact]
    public void TheWholePredictionHorizonIsAnswered()
    {
        var environment = CreateEnvironment();
        var now = HoursOfAYear[^1];

        for (var time = now; time <= now + EnvironmentPort.Horizon; time = time.AddHours(1))
        {
            Assert.NotNull(environment.Sample(time));
        }
    }

    [Fact]
    public void OnlyUtcIsAccepted()
    {
        var environment = CreateEnvironment();

        Assert.Throws<ArgumentException>("worldTime", () => environment.Sample(Start.ToOffset(TimeSpan.FromHours(-8))));
    }

    private static void AssertRounded(double value) =>
        Assert.Equal(Math.Round(value, EnvironmentPort.Decimals), value);
}
