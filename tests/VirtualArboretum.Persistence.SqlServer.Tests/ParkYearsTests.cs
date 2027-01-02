using VirtualArboretum.Environment.World;
using VirtualArboretum.Tests.Shared;
using Climates = VirtualArboretum.Environment.World.Tests.Places;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>A living park through a year of real weather, with nobody there (ADR 0050, Decision 2).</summary>
public class ParkYearsTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("Seattle", "seattle")]
    [InlineData("Los Angeles", "losangeles")]
    public async Task AParkLeftAloneForAYearLivesOn(string name, string city)
    {
        // Years before the other tests, whose gardens would take the park along to theirs.
        await using var database = new TestDatabase();
        await database.InitializeAsync();
        var start = new DateTimeOffset(2018, 4, 2, 9, 20, 0, TimeSpan.Zero);
        var clock = new TestClock(start);
        var region = WildFloraTests.Regions.Single(region => region.Name == name);
        var middle = PlantStore.MiddleOf(region.Region);
        await new PlaceStore(database.ConnectionString).AddClimateAsync(middle, (city == "seattle" ? Climates.Seattle : Climates.LosAngeles).Climate, Token);

        // The weather comes as the program gets it, and so each hour is kept once it is lived.
        var world = TestDatabase.CreateWorld(TestDatabase.GardenRules, new WildWorld(WildFloraTests.Populations, new OpenRegions(WildFloraTests.Regions)));
        var hours = GardenTrial.ReadWeather(city).Where(hour => hour.Key >= start.AddDays(-20) && hour.Key < start.AddDays(380)).ToDictionary();
        world.Forecasts.Put(middle, new Forecast(start.AddDays(380), hours.Keys.Min(), new PlaceWeather(hours, new Dictionary<DateTimeOffset, SkyHour>())));
        var store = new PlantStore(database.ConnectionString, world, clock);
        await store.BeginParkAsync(region, 1, Token);
        var park = (await store.ListParksAsync(Token)).Single(park => park.Region == region.Region);

        clock.Now = start.AddDays(365);
        await store.TendParkAsync(park, Token); // all at once, in parts of two weeks
        var lives = (await database.RowsAsync("""
            SELECT (SELECT MIN(e.occurred_at) FROM dbo.plant_event AS e WHERE e.plant_id = p.plant_id AND e.kind = 'stage_changed'),
                   (SELECT MIN(e.occurred_at) FROM dbo.plant_event AS e WHERE e.plant_id = p.plant_id AND e.kind = 'died'), p.start_code
            FROM dbo.plant AS p WHERE p.gardener_id = @park;
            """, ("@park", park.GardenerId)))
            .Select(row => (From: (string)row[2] == "sapling" ? start : row[0] as DateTimeOffset? ?? DateTimeOffset.MaxValue, To: row[1] as DateTimeOffset? ?? DateTimeOffset.MaxValue)).ToList();
        var living = Enumerable.Range(1, 365).Select(day => start.AddDays(day)).Select(day => lives.Count(life => life.From <= day && life.To > day)).ToList();
        Assert.True(living.Count(count => count >= 3) >= 350, string.Join(" ", living));
    }
}
