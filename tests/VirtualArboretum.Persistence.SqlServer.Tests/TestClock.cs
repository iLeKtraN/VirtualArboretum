namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>World time set by the test. It can also move on by a fixed amount each time it is read.</summary>
internal sealed class TestClock(DateTimeOffset start, TimeSpan perReading = default) : TimeProvider
{
    private long _ticks = start.UtcTicks;

    public DateTimeOffset Now
    {
        get => new(Interlocked.Read(ref _ticks), TimeSpan.Zero);
        set => Interlocked.Exchange(ref _ticks, value.UtcTicks);
    }

    public override DateTimeOffset GetUtcNow() => new(Interlocked.Add(ref _ticks, perReading.Ticks), TimeSpan.Zero);
}
