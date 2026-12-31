using VirtualArboretum.Environment.World;
using VirtualArboretum.Environment.World.Tests;
using VirtualArboretum.Tests.Shared;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>The seed shelf and the drawer (docs/spec/phase-2.md, R25 to R30, D8).</summary>
public sealed class SeedStoreTests(TestDatabase database)
{
    private const string Sydney = "84be0e3ffffffff";
    private static readonly DateTimeOffset NewYear = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly string File = System.IO.File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "seed-shelf.json"));

    internal static SeedShelf Shelf => SeedShelf.Parse(File);

    private readonly TestClock _clock = new(NewYear);

    [Fact]
    public async Task TheShelfFitsTheDatabase()
    {
        await Store().CheckDatabaseAsync(Token);
        var seeds = await Store().ListAsync(await database.AddGardenerAsync(), Token);
        Assert.Equal(9, seeds.Count);
        Assert.Equal(["annual-01", "annual-02", "annual-03", "shrub-01", "goldenbough-01"], seeds.Where(seed => seed.Season is null).Select(seed => seed.Code));
        Assert.Equal(9, seeds.Select(seed => seed.LatinName).Distinct().Count());

        var other = new SeedStore(database.ConnectionString, TestDatabase.World, SeedShelf.Parse(File.Replace("annual-07", "annual-77")), _clock);
        Assert.Contains("annual-77", (await Assert.ThrowsAsync<InvalidOperationException>(() => other.CheckDatabaseAsync(Token))).Message);
    }

    // F30: the seeds of the shrub and the tree are always there, and a sapling in the gardener's own spring or autumn (ADR 0043, 10A).
    [Theory]
    [InlineData("shrub-01", 3, 5, 31)]
    [InlineData("goldenbough-01", 9, 11, 30)]
    public async Task ThereIsASaplingInItsSeason(string founder, int comes, int leaves, int last)
    {
        var gardener = await database.AddGardenerAsync();
        await AssertSaplingAsync(false, new SaplingOffer(new DateOnly(2027, comes, 1), null));
        _clock.Now = new DateTimeOffset(2027, comes + 1, 1, 12, 0, 0, TimeSpan.Zero);
        await AssertSaplingAsync(true, new SaplingOffer(null, new DateOnly(2027, leaves, last)));
        _clock.Now = new DateTimeOffset(2027, leaves + 1, 2, 12, 0, 0, TimeSpan.Zero);
        await AssertSaplingAsync(false, new SaplingOffer(new DateOnly(2028, comes, 1), null));
        Assert.False(await Store().HasSaplingAsync(gardener, "annual-01", Token));

        async Task AssertSaplingAsync(bool isThere, SaplingOffer offer)
        {
            var seeds = await Store().ListAsync(gardener, Token);
            Assert.Equal((true, offer), seeds.Where(seed => seed.Code == founder).Select(seed => (seed.IsOnShelf, seed.Sapling!)).Single());
            Assert.Equal(isThere, await Store().HasSaplingAsync(gardener, founder, Token));
        }
    }

    [Theory]
    [InlineData("annual-02", "annual-01")] // twice
    [InlineData("summer", "spring")] // no summer
    [InlineData("latin_name", "latin")]
    public void AShelfThatMakesNoSenseIsRefused(string right, string wrong) =>
        Assert.ThrowsAny<Exception>(() => SeedShelf.Parse(File.Replace(right, wrong)));

    // D8: over three years each seasonal seed is taken once a year, and comes back on the same day.
    [Theory]
    [InlineData("north")]
    [InlineData("south")]
    [InlineData("tropics")]
    public async Task EverySeasonalSeedComesBackEveryYear(string where)
    {
        var gardener = await database.AddGardenerAsync();
        var (place, climate) = where switch
        {
            "south" => (Hexagon.Parse(Sydney), Places.Seattle.Climate),
            "tropics" => Places.Singapore,
            _ => Places.Seattle,
        };
        await new PlaceStore(database.ConnectionString).AddClimateAsync(place, climate, Token);
        await new PlantStore(database.ConnectionString, TestDatabase.World, _clock).SetPlaceAsync(gardener, place, Token);

        var first = new Dictionary<string, DateOnly>();
        for (var day = 0; day < 3 * 365; day += 5)
        {
            _clock.Now = NewYear.AddDays(day);
            var seasonal = (await Store().ListAsync(gardener, Token)).Where(seed => seed.Season is not null).ToList();
            var there = Assert.Single(seasonal, seed => seed.IsOnShelf);
            Assert.All(seasonal.Where(seed => seed != there), seed => Assert.InRange(seed.ComesOn!.Value.DayNumber, Today + 1, Today + 280));
            foreach (var seed in seasonal.Where(seed => seed.ComesOn is not null))
            {
                var usual = first.TryAdd(seed.Code, seed.ComesOn!.Value) ? seed.ComesOn.Value : first[seed.Code];
                Assert.Equal((usual.Month, usual.Day), (seed.ComesOn.Value.Month, seed.ComesOn.Value.Day));
            }

            foreach (var seed in seasonal)
            {
                Assert.Equal(seed == there ? TakingOutcome.Taken : TakingOutcome.OutOfSeason, await Store().TakeAsync(gardener, seed.Code, Token));
            }
        }

        var drawer = (await Store().ListAsync(gardener, Token)).Where(seed => seed.Season is not null).Select(seed => seed.InDrawer).ToList();
        Assert.All(drawer, count => Assert.InRange(count, 3, 4)); // the season that was on at the start is on at the end too
        Assert.Equal(13, drawer.Sum());
    }

    [Fact]
    public async Task ASeedIsTakenAndPlantedOnlyOnce()
    {
        var gardener = await database.AddGardenerAsync();
        await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Store().TakeAsync(gardener, "annual-07", Token)));
        Assert.Equal(1, await InDrawerAsync());

        var plants = new PlantStore(database.ConnectionString, TestDatabase.World, _clock);
        Assert.Equal(PlantingOutcome.NotInDrawer, (await plants.PlantFounderAsync(gardener, "annual-04", 1, isFromDrawer: true, cancellationToken: Token)).Outcome);
        Assert.Equal(0, await database.ScalarAsync("SELECT COUNT(*) FROM dbo.plant WHERE gardener_id = @gardener;", ("@gardener", gardener)));

        // Outdoors without a place is refused, and the seed stays.
        var refused = await plants.PlantFounderAsync(gardener, "annual-07", 1, spot: Spot.Outdoors, isFromDrawer: true, cancellationToken: Token);
        Assert.Equal((PlantingOutcome.NoPlace, 1), (refused.Outcome, await InDrawerAsync()));

        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(seed =>
            plants.PlantFounderAsync(gardener, "annual-07", seed, isFromDrawer: true, cancellationToken: Token)));
        Assert.Single(results, result => result.Outcome == PlantingOutcome.Planted);
        Assert.Equal(0, await InDrawerAsync());
        Assert.True((await Store().ListAsync(gardener, Token)).Single(seed => seed.Code == "annual-07").IsTaken); // not another one this season

        async Task<int> InDrawerAsync() => (await Store().ListAsync(gardener, Token)).Sum(seed => seed.InDrawer);
    }

    [Fact]
    public async Task ANewSeasonIsToldOnceAndNeverOnADevice()
    {
        var gardener = await database.AddGardenerAsync();
        await Store().TellNewSeedAsync(gardener, Token);
        await Store().TellNewSeedAsync(gardener, Token);
        _clock.Now = new DateTimeOffset(2027, 3, 2, 0, 0, 0, TimeSpan.Zero);
        await Store().TakeAsync(gardener, "annual-04", Token);
        await Store().TellNewSeedAsync(gardener, Token); // taken already, so no news
        _clock.Now = new DateTimeOffset(2027, 6, 1, 0, 0, 0, TimeSpan.Zero);
        await Store().TellNewSeedAsync(gardener, Token);

        var told = await database.RowsAsync(
            "SELECT title, body, occurred_at, (SELECT COUNT(*) FROM dbo.notice_delivery AS d WHERE d.notice_id = n.notice_id) FROM dbo.notice AS n WHERE gardener_id = @gardener ORDER BY notice_id;",
            ("@gardener", gardener));
        Assert.Equal(["Winter candle is on the seed shelf", "Summer ember is on the seed shelf"], told.Select(row => row[0]));
        Assert.Equal("You can take a seed until August 31 and plant it whenever you like. It comes back every year.", told[1][1]);
        Assert.Equal(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero), told[0][2]);
        Assert.All(told, row => Assert.Equal(0, row[3]));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private int Today => DateOnly.FromDateTime(_clock.Now.UtcDateTime).DayNumber;

    private SeedStore Store() => new(database.ConnectionString, TestDatabase.World, Shelf, _clock);
}
