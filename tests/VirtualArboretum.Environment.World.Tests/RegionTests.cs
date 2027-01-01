using VirtualArboretum.Tools.Regions;

namespace VirtualArboretum.Environment.World.Tests;

/// <summary>Regions and their parks (docs/spec/phase-4.md, M1 to M3; ADR 0046).</summary>
public class RegionTests
{
    private static readonly Region Seattle = Region.At(47.61, -122.33);

    public static TheoryData<string> Files =>
        [.. Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "TestData", "regions"), "*.json").Select(path => Path.GetFileName(path)!)];

    [Fact]
    public void ARegionHoldsTheHexagonsInIt()
    {
        Assert.Equal("8328d5fffffffff", Seattle.Code);
        Assert.Equal(Seattle, Region.Of(Places.Seattle.Place));
        Assert.Equal(Seattle, Region.At(Seattle.Middle.Latitude, Seattle.Middle.Longitude));
        Assert.NotEqual(Seattle, Region.At(45.52, -122.68));
        Assert.Equal(Places.Seattle.Place, Region.HexagonAt(47.61, -122.33));
    }

    [Theory]
    [InlineData("8328d5fffffffff", true)]
    [InlineData("8328D5FFFFFFFFF", false)]
    [InlineData("8428d55ffffffff", false)] // a gardener's own hexagon
    [InlineData("47.6,-122.3", false)]
    [InlineData(null, false)]
    public void OnlyTheNumberOfARegionIsRead(string? code, bool isRegion) => Assert.Equal(isRegion, Region.TryParse(code, out _));

    // Every region that is open can be read, and its file is named after it.
    [Theory]
    [MemberData(nameof(Files))]
    public void TheFilesOfOpenRegionsAreRight(string name)
    {
        var region = Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "regions", name)));
        Assert.Equal(name, $"{region.Region}.json");
        Assert.InRange(region.In(new DateOnly(2027, 1, 4)).Count, RegionParks.Fewest, RegionParks.Most);
    }

    [Fact]
    public void NoTwoRegionsHaveTheSameName()
    {
        var names = Files.Select(file => Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "regions", file))).Name).ToList();
        Assert.Equal(names.Count, names.Distinct().Count());
    }

    [Fact]
    public void TooFewParksAreFilledUpWithGlades()
    {
        // Everywhere, also near a pole and across the date line.
        foreach (var (latitude, longitude) in new[] { (47.61, -122.33), (0.0, 0.0), (88.0, 10.0), (-17.0, 179.9), (70.0, -179.0) })
        {
            var region = Region.At(latitude, longitude);
            var parks = Read(RegionParks.Write(region, "Somewhere", "Etc/UTC", 3, 4.5, [])).In(new DateOnly(2027, 1, 4));
            Assert.Equal(RegionParks.Fewest, parks.Count);
            Assert.Equal(RegionParks.Fewest, parks.DistinctBy(park => park.Name).Count());
            Assert.All(parks, park => Assert.Equal((ParkType.Glade, true), (park.Type, region.Contains(park.Latitude, park.Longitude))));
            Assert.Equal(parks, Read(RegionParks.Write(region, "Somewhere", "Etc/UTC", 3, 4.5, [])).In(new DateOnly(2028, 1, 3))); // always the same ones
        }
    }

    [Fact]
    public void AParkComesAndGoesOnAMonday()
    {
        var monday = new DateOnly(2027, 3, 15);
        var region = Read(Write(Park(1), Park(2), Park(3) with { Until = monday }, Park(4) with { From = monday }));
        Assert.Equal(["P1", "P2", "P3"], region.In(monday.AddDays(-7)).Select(park => park.Id));
        Assert.Equal(["P1", "P2", "P4"], region.In(monday).Select(park => park.Id));
        Assert.Throws<FormatException>(() => Read(Write(Park(1) with { From = monday.AddDays(1) })));
    }

    // A region that is added later sends no pollen back in time (docs/spec/phase-4.md, Z8).
    [Fact]
    public void ALaterRegionIsOpenToInsectsFromAMondayOn()
    {
        var monday = new DateOnly(2027, 3, 15);
        var region = Read(RegionParks.Write(Seattle, "Seattle", "America/Los_Angeles", 3, 4.5, [], monday));
        Assert.Equal((false, true), (region.IsOpenIn(monday.AddDays(-7)), region.IsOpenIn(monday)));
        Assert.True(Read(Write()).IsOpenIn(monday.AddYears(-20)));
        Assert.Throws<FormatException>(() => Read(RegionParks.Write(Seattle, "Seattle", "America/Los_Angeles", 3, 4.5, [], monday.AddDays(1))));
    }

    [Fact]
    public void AWrongFileIsRefused()
    {
        Assert.Throws<FormatException>(() => Read(Write(Park(1), Park(1))));
        Assert.Throws<FormatException>(() => Read(Write(Park(1) with { Name = " " })));
        Assert.Throws<FormatException>(() => Read(Write(Park(1) with { Latitude = 45.52 })));
        Assert.Throws<FormatException>(() => Read(Write([.. Enumerable.Range(1, RegionParks.Most + 1).Select(Park)])));
        Assert.Throws<FormatException>(() => Read(Write(Park(1)).Replace("8328d5fffffffff", "8428d55ffffffff", StringComparison.Ordinal)));
    }

    // X1, also over a change of the clocks (14 March 2027).
    [Fact]
    public void AWeekBeginsOnMondayAtMidnightInTheRegion()
    {
        var seattle = Read(Write());
        var start = new DateTimeOffset(2027, 3, 15, 7, 0, 0, TimeSpan.Zero);
        Assert.Equal(start, seattle.StartOf(new DateOnly(2027, 3, 15)));
        Assert.Equal(new DateOnly(2027, 3, 15), seattle.WeekAt(start));
        Assert.Equal(new DateOnly(2027, 3, 8), seattle.WeekAt(start.AddSeconds(-1)));
        Assert.Equal(new DateTimeOffset(2027, 3, 8, 8, 0, 0, TimeSpan.Zero), seattle.StartOf(new DateOnly(2027, 3, 8)));
    }

    [Fact]
    public void TheBestKnownParksAreChosenSpreadOut()
    {
        Candidate[] places =
        [
            new(Place("Q1", 47.60, -122.30, ParkType.Park), 50),
            new(Place("Q2", 47.61, -122.31, ParkType.Park), 40), // beside the first
            new(Place("Q3", 47.40, -122.30, ParkType.Zoo), 30),
            new(Place("Q4", 47.80, -122.30, ParkType.Zoo), 20), // a second zoo
            .. Enumerable.Range(0, 8).Select(number => new Candidate(Place($"Q1{number}", 47.3 + (0.08 * number), -122.7, ParkType.Reserve), 10 - number)),
            new(Place("Q953021", 47.6, -122.0, ParkType.Park), 99), // struck out by hand
        ];
        var chosen = ParkChooser.Choose(places);
        Assert.Equal(["Q1", "Q3"], chosen.Take(2).Select(park => park.Id));
        Assert.Equal(ParkChooser.Wanted, chosen.Count);
        Assert.DoesNotContain(chosen, park => park.Id is "Q2" or "Q953021");
        Assert.Equal(chosen, ParkChooser.Choose(places.Reverse())); // the order of the answer doesn't matter

        // Different types and distances come first, then whatever there is.
        Assert.Equal(["Q1", "Q3", "Q10", "Q12", "Q14"], chosen.Take(5).Select(park => park.Id));
    }

    private static RegionParks Read(string json) => RegionParks.Parse(json);

    private static string Write(params Park[] parks) => RegionParks.Write(Seattle, "Seattle", "America/Los_Angeles", 3, 4.5, parks);

    private static Park Park(int number) => Place($"P{number}", 47.4 + (0.03 * number), -122.3, ParkType.Park);

    private static Park Place(string id, double latitude, double longitude, ParkType type) => new(id, $"Place {id}", type, latitude, longitude);
}
