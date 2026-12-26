using Microsoft.Extensions.Logging;
using VirtualArboretum.Tests.Shared;

namespace VirtualArboretum.Api.Tests;

public sealed class DailyLogFilesTests
{
    [Fact]
    public void EachDayHasAFileAndFourteenAreKept()
    {
        var folder = Directory.CreateTempSubdirectory("arboretum-logs");
        try
        {
            File.WriteAllText(Path.Combine(folder.FullName, "notes.log"), "not ours");
            var clock = new TestClock(new(2027, 3, 14, 23, 59, 0, TimeSpan.Zero));
            using (var files = new DailyLogFiles(folder.FullName, clock))
            {
                var log = files.CreateLogger("Test");
                for (var day = 0; day < 20; day++)
                {
                    log.LogError(new InvalidOperationException("why"), "Day {Day}", day);
                    clock.Now += TimeSpan.FromDays(1);
                }
            }

            var kept = folder.GetFiles("arboretum-*.log").Select(file => file.Name).Order().ToList();
            Assert.Equal(14, kept.Count);
            Assert.Equal(("arboretum-2027-03-20.log", "arboretum-2027-04-02.log"), (kept[0], kept[^1]));
            var text = File.ReadAllText(Path.Combine(folder.FullName, kept[^1]));
            Assert.StartsWith("2027-04-02T23:59:00.000Z Error Test: Day 19", text);
            Assert.Contains("why", text);
            Assert.True(File.Exists(Path.Combine(folder.FullName, "notes.log")));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
