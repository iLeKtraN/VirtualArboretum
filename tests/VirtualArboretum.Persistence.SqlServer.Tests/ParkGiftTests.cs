using System.Globalization;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Tests.Shared;
using Climates = VirtualArboretum.Environment.World.Tests.Places;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>What a living park gives back (docs/spec/phase-4.md, M37 to M42; ADR 0051), with a real SQL Server.</summary>
public class ParkGiftTests(TestDatabase database)
{
    private static readonly DateTimeOffset Start = new(2027, 4, 2, 9, 20, 0, TimeSpan.Zero);
    private static readonly WildWorld Wild = new(WildFloraTests.Populations, new OpenRegions(WildFloraTests.Regions));

    // An insect comes in every hour that suits them, and only from outside.
    private static readonly InsectRules FromOutside = TestDatabase.GardenRules.Insects with { VisitsPerHour = 1, OwnPollenShare = 0, GardenShare = 0 };

    private readonly TestClock _clock = new(Start);
    private PlantWorld _world = TestDatabase.CreateWorld(TestDatabase.GardenRules, Wild);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    // J1, J6: a garden and the wild around it come out the same whoever looks first, and however seldom.
    [Fact]
    public async Task GardensAndTheWildDontMindWhoLooksAtThePark()
    {
        _world = TestDatabase.CreateWorld(TestDatabase.GardenRules with { Insects = FromOutside }, Wild);
        await using var second = new TestDatabase();
        await second.InitializeAsync();
        var watched = await BeginAsync(database, "Tumwater", 4);
        await BeginAsync(second, "Tumwater", 4);
        var (first, late) = (await LiveInAsync(database, "Tumwater"), await LiveInAsync(second, "Tumwater"));
        var plants = new List<(Guid Here, Guid There)>();
        foreach (var day in new[] { 0, 12, 24, 36 })
        {
            _clock.Now = Start.AddDays(day);
            var founder = day % 24 == 0 ? "annual-01" : "annual-02";
            plants.Add((await PlantAsync(database, first, founder, day), await PlantAsync(second, late, founder, day)));
            while (_clock.Now < Start.AddDays(day + 12))
            {
                await CareAsync(database, first);
                await CareAsync(second, late);

                // Only in one of the two does anybody look.
                _clock.Now += TimeSpan.FromHours(5);
                await Store(database).TendParkAsync(watched, Token);
                await FindsOf(database).LookAroundAsync(first, Token);
                await Store(database).CatchUpAsync(plants[^1].Here, Token);
                _clock.Now += TimeSpan.FromHours(67);
            }
        }

        _clock.Now = Start.AddDays(70);
        foreach (var (here, there) in plants)
        {
            await Store(database).CatchUpAsync(here, Token);
            await Store(second).CatchUpAsync(there, Token);
        }

        var pods = await PodsAsync(database, first);
        Assert.Equal(pods, await PodsAsync(second, late));
        Assert.Contains(pods, pod => pod.Contains("park", StringComparison.Ordinal));
        Assert.Contains(pods, pod => pod.Contains("wild", StringComparison.Ordinal));
        Assert.True((await Store(database).ReplayAsync(plants[0].Here, Token))!.IsExact);

        var (wild, same) = ((await FindsOf(database).LookAroundAsync(first, Token))!, (await FindsOf(second).LookAroundAsync(late, Token))!);
        Assert.Equal(wild.Plants.Select(Describe), same.Plants.Select(Describe));
        var children = await ChildrenAsync(database);
        Assert.NotEmpty(children);
        Assert.Equal(children, await ChildrenAsync(second));

        // J1: none in the week in which the park began.
        Assert.Equal(new DateOnly(2027, 4, 5), (DateOnly)DateOnly.FromDateTime((DateTime)(await database.ScalarAsync("SELECT children_from FROM dbo.park WHERE gardener_id = @park;", ("@park", watched.GardenerId)))!));

        static string Describe(SeenWild plant) => $"{plant.Number} {plant.Park?.Id} {plant.Kind?.Code ?? "cross"} {plant.State} {plant.IsFromPark} {plant.Looks}";

        static async Task<List<string>> ChildrenAsync(TestDatabase where) => [.. (await where.RowsAsync("""
            SELECT CONCAT_WS(' ', week_start, child_number, ISNULL(kind_code, kind_codes), season_kind_code, genome) FROM dbo.wild_child
            WHERE region_code = @region ORDER BY week_start, child_number;
            """, ("@region", Find("Tumwater").Region.Code))).Select(row => (string)row[0])];

        async Task CareAsync(TestDatabase where, long gardener)
        {
            await Store(where).CareForAllAsync(gardener, CareAction.Water, Guid.NewGuid(), Token);
            await Store(where).CareForAllAsync(gardener, CareAction.Feed, Guid.NewGuid(), Token);
        }

        static async Task<List<string>> PodsAsync(TestDatabase where, long gardener) => [.. (await where.RowsAsync("""
            SELECT CONCAT_WS(' ', p.place_code, o.pollinated_at, o.pod_number, o.head_number, o.random_seed, IIF(x.plant_number IS NULL, 'park', 'wild'), x.plant_number, ISNULL(x.kind_code, x.kind_codes), x.genome)
            FROM dbo.pollination AS o JOIN dbo.plant AS p ON p.plant_id = o.plant_id LEFT JOIN dbo.outside_pollen AS x ON x.pollination_id = o.pollination_id
            WHERE p.gardener_id = @id AND o.pod_number IS NOT NULL ORDER BY o.pollinated_at, p.place_code;
            """, ("@id", gardener))).Select(row => (string)row[0])];
    }

    // J3, J4 and 1B: each from a pod that got ripe there in time, at most two crosses, and no seed is missing there.
    [Fact]
    public async Task TheParksChildrenComeFromItsRipePods()
    {
        var park = await BeginAsync(database, "Cottage Grove", 11);
        _clock.Now = Start.AddDays(100);
        await Store(database).TendParkAsync(park, Token);
        var weeks = await database.RowsAsync("""
            SELECT w.week_start, COUNT(c.child_number), COUNT(c.bred_cross_id) FROM dbo.park_week AS w
            LEFT JOIN dbo.wild_child AS c ON c.region_code = w.region_code AND c.week_start = w.week_start
            WHERE w.region_code = @region GROUP BY w.week_start ORDER BY w.week_start;
            """, ("@region", park.Region.Code));
        Assert.Equal(Enumerable.Range(0, weeks.Count).Select(week => new DateOnly(2027, 4, 5).AddDays(7 * week)), weeks.Select(row => DateOnly.FromDateTime((DateTime)row[0])));
        Assert.True(weeks.Count >= 14);
        Assert.Equal(0, (int)weeks[0][1]); // nothing was ripe yet
        Assert.Contains(weeks, row => (int)row[1] == 4);
        Assert.All(weeks, row => Assert.InRange((int)row[2], 0, 2));
        Assert.Equal(0, (int)(await database.ScalarAsync("""
            SELECT COUNT(*) FROM dbo.bred_seed AS b JOIN dbo.pollination AS o ON o.pollination_id = b.pollination_id JOIN dbo.plant AS p ON p.plant_id = o.plant_id
            WHERE p.gardener_id = @park AND b.plant_id IS NULL;
            """, ("@park", park.GardenerId)))!);

        // The same number of plants as without them, and nothing that says which were uncommon.
        var region = Find("Cottage Grove");
        var week = region.WeekAt(_clock.Now);
        await using var work = await Work.StartAsync(database.ConnectionString, Token);
        var children = await WildChildren.ReadAsync(work, _world, region.Region.Code, week, Token);
        var flora = new WildFlora(_world, WildFloraTests.Populations, WildFloraTests.Founders);
        var (with, without) = (flora.List(region, week, children), flora.List(region, week, []));
        Assert.Equal(without.Select(plant => (plant.Number, plant.Park, plant.Seed, plant.IsUncommon)), with.Select(plant => (plant.Number, plant.Park, plant.Seed, plant.IsUncommon)));
        Assert.Equal(children.Count, with.Count(plant => plant.Child is not null));
        Assert.DoesNotContain(with, plant => plant is { Child: not null, IsUncommon: true });
        Assert.Equal(without.Where(plant => with[plant.Number - 1].Child is null).Select(plant => plant.Genome.CanonicalText), with.Where(plant => plant.Child is null).Select(plant => plant.Genome.CanonicalText));

        // What blew back into the park can be one of them, and lives there as what it is.
        Assert.Equal(0, (int)(await database.ScalarAsync("""
            SELECT COUNT(*) FROM dbo.wild_find AS w JOIN dbo.bred_cross AS c ON c.bred_cross_id = w.bred_cross_id WHERE w.gardener_id = @park AND c.gardener_id <> @park;
            """, ("@park", park.GardenerId)))!);
    }

    // A wild plant that is a cross: seen, taken, sown, identified and given on. And its pollen in a garden.
    [Fact]
    public async Task ACrossInTheWildIsMetEverywhere()
    {
        _world = TestDatabase.CreateWorld(TestDatabase.GardenRules with { Insects = FromOutside with { ParkShare = 0 } }, Wild);
        var park = await BeginAsync(database, "Bend", 3);
        var gardener = await LiveInAsync(database, "Bend");
        var region = Find("Bend");

        // The same cross four times each week, of two kinds that flower in spring.
        var genome = Inheritance.Cross(WildFloraTests.Founders["annual-01"], WildFloraTests.Founders["annual-02"], _world.NewestCatalogue, 5);
        var cross = (long)(await database.ScalarAsync("""
            INSERT dbo.bred_cross (gardener_id, seed_kind_code, pollen_kind_code, made_up_name, name) VALUES (@park, 'annual-01', 'annual-02', N'Quiet Harbour', N'Quiet Harbour');
            SELECT CAST(SCOPE_IDENTITY() AS bigint);
            """, ("@park", park.GardenerId)))!;
        for (var week = region.WeekAt(Start); week < new DateOnly(2027, 7, 1); week = week.AddDays(7))
        {
            await using var work = await Work.StartAsync(database.ConnectionString, Token);
            await WildChildren.SettleAsync(
                work, region.Region.Code, week, [.. Enumerable.Repeat(new WildChild(null, cross, null, ["annual-01", "annual-02"], "annual-02", genome), 4)], Start, Token);
            await work.CommitAsync(Token);
        }

        await database.RowsAsync("UPDATE dbo.park SET children_from = '2027-03-29' WHERE gardener_id = @park;", ("@park", park.GardenerId));
        var wild = (await FindsOf(database).LookAroundAsync(gardener, Token))!;
        var seen = wild.Plants.Where(plant => plant.IsFromPark).ToList();
        Assert.Equal(4, seen.Count);
        Assert.All(seen, plant => Assert.Equal((null, "Quiet Harbour"), (plant.Kind, plant.Cross)));
        Assert.Equal(FindingOutcome.Taken, await FindsOf(database).TakeAsync(gardener, wild.Week, seen[0].Number, Token));
        Assert.Equal(FindingOutcome.Taken, await FindsOf(database).TakeAsync(gardener, wild.Week, seen[1].Number, Token));
        var finds = await FindsOf(database).ListInDrawerAsync(gardener, Token);
        Assert.Equal([(null, "Quiet Harbour", "Bend"), (null, "Quiet Harbour", "Bend")], finds.Select(find => (find.Kind, find.Cross, find.Found.Region)));

        // One is given away, and the other one grows. Both are the same cross.
        var (ada, ben) = (await NameAsync("Ada", gardener), await NameAsync("Ben", await database.AddGardenerAsync()));
        Assert.Equal(GivingOutcome.Given, await Gifts.GiveAsync(ada, ben.PublicId, new SeedSource(Find: finds[1].Id), 1, Guid.NewGuid(), Token));
        var label = Assert.Single(await Gifts.ListAsync(ben.GardenerId, Token));
        Assert.Equal(("Quiet Harbour", false, GiftSource.Found, "Bend", 0), (label.Kind.Cross!.Name, label.Kind.Cross.IsIdentified, label.Source, label.Found!.Region, label.Kind.Generation));
        var own = (await Store(database).PlantFoundAsync(gardener, finds[0].Id, 1, cancellationToken: Token)).PublicId!.Value;
        var bearer = await PlantAsync(database, gardener, "annual-03", 1);
        Assert.Equal(("Quiet Harbour", null, 0), ((await Garden.FindPlantAsync(gardener, own, Token))!.Kind is var kind ? (kind.Cross!.Name, kind.Cross.PollenParent, kind.Generation) : default));
        await LiveUntilAsync(gardener, [own, bearer], visit => visit.Plant.Stage >= LifeStage.Flowering);
        Assert.True((await Crossings.IdentifyAsync(gardener, own, _clock.Now, Token)).Cross is { IsIdentified: true, PollenParent: not null, IsGiven: true });

        // Its pollen: known only once both its kinds are, and the cross of the seeds names it.
        await LiveUntilAsync(gardener, [bearer], visit => visit.Plant.Stage >= LifeStage.Seeding);
        var rows = await database.RowsAsync("""
            SELECT o.public_id FROM dbo.outside_pollen AS x JOIN dbo.pollination AS o ON o.pollination_id = x.pollination_id JOIN dbo.plant AS p ON p.plant_id = o.plant_id
            WHERE p.public_id = @plant AND x.bred_cross_id IS NOT NULL;
            """, ("@plant", bearer));
        Assert.NotEmpty(rows);
        var pod = (Guid)rows[0][0];
        Assert.Equal(KeepingOutcome.Kept, await Store(database).KeepSeedsAsync(gardener, bearer, pod, [1, 2], Token));
        var child = (await Store(database).PlantBredAsync(gardener, pod, 2, cancellationToken: Token)).PublicId!.Value;
        await LiveUntilAsync(gardener, [child], visit => visit.HasOpenFlower);
        await Crossings.SeeKindsAsync(gardener, ["annual-02"], Token);
        Assert.Equal((null, true), await Crossings.IdentifyAsync(gardener, child, _clock.Now, Token));
        Assert.Equal(new OutsidePollen(null, null), (await Garden.FindOriginAsync(child, Token))!.Outside);
        await Crossings.SeeKindsAsync(gardener, ["annual-01"], Token);
        var (identified, _) = await Crossings.IdentifyAsync(gardener, child, _clock.Now, Token);
        Assert.Equal("Quiet Harbour", identified!.PollenParent);
        Assert.Equal(new OutsidePollen(null, "Bend", "Quiet Harbour"), (await Garden.FindOriginAsync(child, Token))!.Outside);
        Assert.Contains((await Garden.ReadHistoryAsync(gardener, bearer, Token))!, entry => entry.Event?.Detail?.Contains("\"other\":\"Quiet Harbour\",\"region\":\"Bend\"", StringComparison.Ordinal) == true);
        var family = (await new Families(database.ConnectionString, Garden, Herbarium, _world, _clock).ReadAsync(gardener, child, Token))!;
        Assert.Equal("Quiet Harbour", family.Plants.Single(relative => relative.Plant.PublicId == child).Parents!.Outside!.Cross);

        // J8: a label says that it is from a living park, and not from which.
        await database.RowsAsync("UPDATE x SET plant_number = NULL FROM dbo.outside_pollen AS x JOIN dbo.pollination AS o ON o.pollination_id = x.pollination_id WHERE o.public_id = @pod;", ("@pod", pod));
        Assert.True((await Garden.FindOriginAsync(child, Token))!.Outside!.IsFromPark);
        Assert.Equal(GivingOutcome.Given, await Gifts.GiveAsync(ada, ben.PublicId, new SeedSource(Pod: pod), 1, Guid.NewGuid(), Token));
        var bred = (await Gifts.ListAsync(ben.GardenerId, Token)).Single(gift => gift.Source == GiftSource.Bred);
        Assert.Equal(("Quiet Harbour", true, false), (bred.PollenParent!.Kind, bred.PollenParent.IsFromPark, bred.PollenParent.IsWild));
        Assert.Equal(0, await database.ScalarAsync("SELECT COUNT(*) FROM dbo.seed_gift WHERE gardener_id = @ben AND CHARINDEX('Bend', pollen_parent) > 0;", ("@ben", ben.GardenerId)));
        Assert.True((await Store(database).ReplayAsync(bearer, Token))!.IsExact);
    }

    // 2B, 3D, J10 to J12.
    [Fact]
    public async Task AZoneCaresForItsParksAndTheJournalNamesWhoWantsIt()
    {
        var park = await BeginAsync(database, "Salem", 5);
        var life = new ParkLife(database.ConnectionString, Wild.Regions, _clock);
        var (home, zone) = (Find("Salem").Region, Wild.Regions.InZoneOf(Find("Salem").Region));
        var next = zone.First(region => region.Region != home).Region;
        var (ada, ben, cleo) = (await database.AddGardenerAsync(), await database.AddGardenerAsync(), await database.AddGardenerAsync());
        foreach (var (gardener, name) in new[] { (ada, "ada"), (ben, "Ben"), (cleo, "Cleo") })
        {
            await database.RowsAsync(
                "INSERT dbo.account (gardener_id, name, password_hash, joined_at) VALUES (@id, @name, 'x', @now);", ("@id", gardener), ("@name", $"{name} {gardener}"), ("@now", _clock.Now));
        }

        // "I'm here" counts until midnight there, for one region of the zone at a time.
        Assert.False(await life.StayAsync(ada, home, Find("Los Angeles").Region, Token));
        Assert.Null(await life.FindStayAsync(ada, home, Token));
        Assert.True(await life.StayAsync(ada, home, next, Token));
        Assert.Equal((next, new DateTimeOffset(2027, 4, 3, 7, 0, 0, TimeSpan.Zero)), await life.FindStayAsync(ada, home, Token));
        Assert.Null(await life.FindStayAsync(ada, Find("Los Angeles").Region, Token)); // moved to another zone since
        Assert.True(await life.StayAsync(ada, home, home, Token));
        Assert.Null(await life.FindStayAsync(ada, home, Token));
        Assert.True(await life.StayAsync(ada, home, next, Token));
        _clock.Now = new DateTimeOffset(2027, 4, 3, 7, 0, 0, TimeSpan.Zero);
        Assert.Null(await life.FindStayAsync(ada, home, Token));
        await life.ForgetAsync(Token);
        Assert.Equal(0, await database.ScalarAsync("SELECT COUNT(*) FROM dbo.park_stay WHERE gardener_id = @ada;", ("@ada", ada)));

        // Three care in a week, one of them twice. Nothing says who watered which bed.
        while (!await Store(database).WaterBedAsync(park, 3, ada, Guid.NewGuid(), Token))
        {
            Assert.True(_clock.Now < Start.AddDays(60));
            _clock.Now += TimeSpan.FromDays(1);
        }

        Assert.Equal(1, await database.ScalarAsync("SELECT COUNT(*) FROM dbo.park_care WHERE gardener_id = @ada;", ("@ada", ada)));
        Assert.Equal(0, await database.ScalarAsync("SELECT COUNT(*) FROM dbo.park_watering WHERE region_code = @region AND gardener_id IS NOT NULL;", ("@region", home.Code)));
        var region = Find("Salem");
        var week = region.WeekAt(_clock.Now);
        await using (var work = await Work.StartAsync(database.ConnectionString, Token))
        {
            foreach (var gardener in new[] { cleo, ada, ben, ada })
            {
                await ParkLife.AddCareAsync(work, region, gardener, _clock.Now, Token);
            }

            await work.CommitAsync(Token);
        }

        Assert.DoesNotContain(await life.ReadJournalAsync(park, tellsNames: true, Token), entry => entry.What == ParkEntryKind.Care); // the week isn't over
        Assert.Null(await life.ShowsNameAsync(ada, Token));
        _clock.Now = region.StartOf(week.AddDays(7));
        Assert.Equal(" + 3", await CareAsync(tellsNames: true));
        await life.ShowNameAsync(ben, true, Token);
        await life.ShowNameAsync(ada, true, Token);
        Assert.True(await life.ShowsNameAsync(ada, Token));
        Assert.Equal($"ada {ada}, Ben {ben} + 1", await CareAsync(tellsNames: true));
        Assert.Equal(" + 3", await CareAsync(tellsNames: false));
        await life.ShowNameAsync(ben, false, Token);
        Assert.Equal($"ada {ada} + 2", await CareAsync(tellsNames: true));
        await database.RowsAsync("UPDATE dbo.account SET leaving_since = @now WHERE gardener_id = @ada;", ("@now", _clock.Now), ("@ada", ada));
        Assert.Equal(" + 3", await CareAsync(tellsNames: true));

        // The rest of it, and no deaths.
        _clock.Now = Start.AddDays(60);
        await Store(database).TendParkAsync(park, Token);
        var journal = await life.ReadJournalAsync(park, tellsNames: true, Token);
        Assert.Equal((ParkEntryKind.Sown, park.BegunAt), (journal[^1].What, journal[^1].At));
        Assert.Equal(journal.OrderByDescending(entry => entry.At).Select(entry => entry.At), journal.Select(entry => entry.At));
        var flowers = journal.Where(entry => entry.What == ParkEntryKind.FirstFlower).ToList();
        Assert.NotEmpty(flowers);
        Assert.Equal(flowers.Count, flowers.DistinctBy(entry => (entry.Kind, entry.Cross)).Count());

        // After a year nobody knows who it was.
        _clock.Now += TimeSpan.FromDays(370);
        await life.ForgetAsync(Token);
        Assert.Equal(0, await database.ScalarAsync("SELECT COUNT(*) FROM dbo.park_care WHERE region_zone_code = @zone;", ("@zone", home.ZoneCode)));

        async Task<string> CareAsync(bool tellsNames)
        {
            var entry = Assert.Single(await life.ReadJournalAsync(park, tellsNames, Token), entry => entry.What == ParkEntryKind.Care);
            Assert.Equal(week, entry.Week);
            return $"{string.Join(", ", entry.Names)} + {entry.Others}";
        }
    }

    // J7, and M30: a source with nothing in flower leaves its share to the others. What was drawn before there was a park stays so.
    [Theory]
    [InlineData(true, 0.5, 0.25, 0.1, 0.15)]
    [InlineData(false, 0.667, 0.0, 0.133, 0.2)]
    public void TheParkHasItsShareOfTheInsects(bool hasOthers, double own, double garden, double wild, double park)
    {
        var insects = new Insects(gardenSeed: 7, TestDatabase.GardenRules.Insects with { VisitsPerHour = 1 });
        OpenPlant[] open = [new(1, true, false), .. hasOthers ? new OpenPlant[] { new(2, true, false) } : []];
        var visits = Enumerable.Range(0, 20_000).Select(hour => insects.VisitTo(Start.AddHours(hour), open[0], open, wild: 5, park: 3)!).ToList();
        foreach (var (share, isSo) in new (double, Func<InsectVisit, bool>)[]
        {
            (own, visit => visit.From?.Number == 1), (garden, visit => visit.From?.Number == 2), (wild, visit => visit.From is null && visit.Outside < 5),
            (park, visit => visit.From is null && visit.Outside is >= 5 and < 8),
        })
        {
            Assert.InRange(visits.Count(isSo) / (double)visits.Count, share - 0.015, share + 0.015);
        }
    }

    private static RegionParks Find(string name) => WildFloraTests.Regions.Single(region => region.Name == name);

    private PlantStore Store(TestDatabase where) => new(where.ConnectionString, _world, _clock);

    private FindStore FindsOf(TestDatabase where) => new(where.ConnectionString, _world, WildFloraTests.Populations, Wild.Regions, _clock, Store(where));

    private GardenStore Garden => new(database.ConnectionString);

    private Herbarium Herbarium => new(database.ConnectionString, Garden, Store(database), _world);

    private GiftStore Gifts => new(database.ConnectionString, Garden, Herbarium, _clock);

    private CrossStore Crossings => new(database.ConnectionString);

    private async Task<LivingPark> BeginAsync(TestDatabase where, string name, long number)
    {
        var region = Find(name);
        await new PlaceStore(where.ConnectionString).AddClimateAsync(PlantStore.MiddleOf(region.Region), Climates.Seattle.Climate, Token);
        await Store(where).BeginParkAsync(region, number, Token);
        return (await Store(where).ListParksAsync(Token)).Single(park => park.Region == region.Region);
    }

    // With the same hidden number for everybody.
    private async Task<long> LiveInAsync(TestDatabase where, string name)
    {
        var (latitude, longitude) = Find(name).Region.Middle;
        var place = Region.HexagonAt(latitude + 0.2, longitude);
        var gardener = await where.AddGardenerAsync();
        await new PlaceStore(where.ConnectionString).AddClimateAsync(place, Climates.Seattle.Climate, Token);
        await Store(where).SetPlaceAsync(gardener, place, Token);
        Assert.NotEmpty(await Store(where).FindSoilAsync(gardener, Token));
        await where.RowsAsync("UPDATE dbo.garden SET random_seed = 77 WHERE gardener_id = @id;", ("@id", gardener));
        return gardener;
    }

    private async Task<Guid> PlantAsync(TestDatabase where, long gardener, string founder, long randomSeed) =>
        (await Store(where).PlantFounderAsync(gardener, founder, randomSeed, spot: Spot.Outdoors, cancellationToken: Token)).PublicId!.Value;

    private async Task<Account> NameAsync(string name, long gardener)
    {
        await database.RowsAsync(
            "INSERT dbo.account (gardener_id, name, password_hash, joined_at) VALUES (@id, @name, 'x', @now);", ("@id", gardener),
            ("@name", string.Create(CultureInfo.InvariantCulture, $"{name} {gardener}")), ("@now", _clock.Now));
        await Gifts.SetTakesGiftsAsync(gardener, true, Token);
        return (await new AccountStore(database.ConnectionString, _clock).FindAsync(gardener, Token))!;
    }

    // Well kept, until all of them are that far.
    private async Task LiveUntilAsync(long gardener, Guid[] plants, Func<PlantVisit, bool> isThere)
    {
        for (var step = 0; step < 150; step++)
        {
            await Store(database).CareForAllAsync(gardener, CareAction.Water, Guid.NewGuid(), Token);
            await Store(database).CareForAllAsync(gardener, CareAction.Feed, Guid.NewGuid(), Token);
            var areThere = true;
            foreach (var plant in plants)
            {
                areThere &= isThere((await Store(database).CatchUpAsync(plant, Token))!);
            }

            if (areThere)
            {
                return;
            }

            _clock.Now += TimeSpan.FromHours(8);
        }

        Assert.Fail("They didn't get there.");
    }
}
