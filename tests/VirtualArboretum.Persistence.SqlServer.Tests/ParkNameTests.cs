using VirtualArboretum.Environment.World;
using VirtualArboretum.Tests.Shared;
using Climates = VirtualArboretum.Environment.World.Tests.Places;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>What the crosses of a zone's living parks are called (docs/spec/phase-4.md, M40 and M41; ADR 0053), with a real SQL Server.</summary>
public class ParkNameTests(TestDatabase database)
{
    private static readonly WildWorld Wild = new(WildFloraTests.Populations, new OpenRegions(WildFloraTests.Regions));

    private readonly TestClock _clock = new(new DateTimeOffset(2027, 4, 2, 9, 20, 0, TimeSpan.Zero));
    private readonly PlantWorld _world = TestDatabase.CreateWorld(TestDatabase.GardenRules, Wild);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private ZoneCrosses Names => new(database.ConnectionString, _clock);

    private PlantStore Store => new(database.ConnectionString, _world, _clock);

    // 1B, 3B, 5B, K1 to K3, K6.
    [Fact]
    public async Task AZoneKnowsACrossByOneNameAndItReachesWhoHasItsSeed()
    {
        var zone = Wild.Regions.InZoneOf(WildFloraTests.Regions.Single(region => region.Name == "Los Angeles").Region);
        var (here, there) = (await BeginAsync(zone[0]), await BeginAsync(zone[1]));
        var (ada, ben, cleo) = (await LiveInAsync(zone[0]), await LiveInAsync(zone[1]), await LiveInAsync(WildFloraTests.Regions.Single(region => region.Name == "Bend")));

        // The same cross in both parks, each with a name made up there, and one that came of it.
        var first = await AddCrossAsync(here, "'annual-01', NULL, 'annual-02', NULL", "Here One");
        var second = await AddCrossAsync(there, "'annual-02', NULL, 'annual-01', NULL", "There One");
        var child = await AddCrossAsync(there, $"NULL, {second}, 'annual-03', NULL", "There Two");
        var sameChild = await AddCrossAsync(here, $"'annual-03', NULL, NULL, {first}", "Here Two");
        var clash = await AddCrossAsync(there, "'annual-01', NULL, 'annual-04', NULL", "Here One"); // another one, called as the first is here
        var seed = await GiveAsync(second, ben); // before the zone knows it
        await Names.EnterAsync(here, Token);
        await Names.EnterAsync(there, Token);
        Assert.Equal(("Here One", "Here One", "Here Two", "Here Two"), (await NameAsync(first), await NameAsync(second), await NameAsync(child), await NameAsync(sameChild)));
        Assert.NotEqual("Here One", await NameAsync(clash));
        Assert.Equal("Here One", await NameAsync(seed));
        Assert.Equal((await ZoneCrossAsync(first), await ZoneCrossAsync(child)), (await ZoneCrossAsync(second), await ZoneCrossAsync(sameChild)));

        // Everybody has some seed of one of the two. Cleo lives in another zone, and Ada has bred the same at home.
        var (adas, bens, cleos) = (await GiveAsync(child, ada), await GiveAsync(child, ben), await GiveAsync(child, cleo));
        var bred = (long)(await database.ScalarAsync("""
            INSERT dbo.bred_cross (gardener_id, seed_kind_code, pollen_kind_code, made_up_name, name) VALUES (@id, 'annual-01', 'annual-02', N'Own', N'Own');
            SELECT CAST(SCOPE_IDENTITY() AS bigint);
            """, ("@id", ada)))!;

        // Identified in one park, it is so in all. Whoever comes second finds nothing to identify.
        var (plant, other) = (await MakePlantAsync(there, second), await MakePlantAsync(here, sameChild));
        Assert.Equal((null, true), await Names.IdentifyAsync(there, plant, ada, Token));
        foreach (var gardener in new[] { ada, ben })
        {
            await new CrossStore(database.ConnectionString).SeeKindsAsync(gardener, ["annual-01", "annual-02", "annual-03"], Token);
        }

        var (found, _) = await Names.IdentifyAsync(there, plant, ada, Token);
        Assert.Equal(("Here One", ada, null), (found!.Name, found.FinderId, found.FinderName));
        Assert.Equal((null, false), await Names.IdentifyAsync(there, plant, ben, Token));
        Assert.Equal(4, await database.ScalarAsync("SELECT COUNT(*) FROM dbo.bred_cross WHERE bred_cross_id IN (@a, @b, @c, @d) AND (identified_at IS NOT NULL OR bred_cross_id = @d AND identified_at IS NULL);",
            ("@a", first), ("@b", second), ("@c", seed), ("@d", bred)));
        var (offspring, _) = await Names.IdentifyAsync(here, other, ben, Token);

        // Only its finder names it, and nothing else in the zone may be called that.
        Assert.Equal(NamingOutcome.NoSuchCross, await Names.RenameAsync(ben, found.Id, "Mine", Token));
        Assert.Equal(NamingOutcome.NameIsTaken, await Names.RenameAsync(ada, found.Id, "here two", Token));
        Assert.Equal(NamingOutcome.Named, await Names.RenameAsync(ada, found.Id, "Own", Token)); // what it is called at home doesn't count
        Assert.Equal(NamingOutcome.Named, await Names.RenameAsync(ada, found.Id, "OWN", Token));
        Assert.Equal(NamingOutcome.Named, await Names.RenameAsync(ben, offspring!.Id, "Late Guest", Token));
        foreach (var id in new[] { first, second, seed })
        {
            Assert.Equal("OWN", await NameAsync(id));
        }

        Assert.Equal(("Late Guest", "Late Guest", "Here Two", "Own"), (await NameAsync(adas), await NameAsync(bens), await NameAsync(cleos), await NameAsync(bred)));
        Assert.Equal(("OWN", "Here One"), (await SeedParentAsync(adas), await SeedParentAsync(cleos)));

        // The journal, and the name that the keeper takes off.
        var life = new ParkLife(database.ConnectionString, Wild.Regions, _clock);
        var line = Assert.Single(await life.ReadJournalAsync(there, tellsNames: true, Token), entry => entry.What == ParkEntryKind.Identified);
        Assert.Equal(("OWN", 0, 1), (line.Cross, line.Names.Count, line.Others));
        Assert.True(await Names.TakeNameOffAsync(found.Id, Token));
        Assert.True(await Names.TakeNameOffAsync(found.Id, Token)); // sent again
        Assert.False(await Names.TakeNameOffAsync(Guid.NewGuid(), Token));
        Assert.Equal(("Here One", "Here One", "Here One"), (await NameAsync(first), await NameAsync(seed), await SeedParentAsync(adas)));
        Assert.Equal(NamingOutcome.WasTakenOff, await Names.RenameAsync(ada, found.Id, "Again", Token));
        var inPark = (Guid)(await database.ScalarAsync("SELECT public_id FROM dbo.bred_cross WHERE bred_cross_id = @id;", ("@id", first)))!;
        Assert.Equal((true, ada), (await Names.ListAsync(here, Token))[inPark] is var known ? (known.WasNameTakenOff, known.FinderId!.Value) : default);
    }

    private async Task<LivingPark> BeginAsync(RegionParks region)
    {
        await new PlaceStore(database.ConnectionString).AddClimateAsync(PlantStore.MiddleOf(region.Region), Climates.Seattle.Climate, Token);
        await Store.BeginParkAsync(region, 1, Token);
        return (await Store.ListParksAsync(Token)).Single(park => park.Region == region.Region);
    }

    private async Task<long> LiveInAsync(RegionParks region)
    {
        var place = Region.HexagonAt(region.Region.Middle.Latitude + 0.2, region.Region.Middle.Longitude);
        var gardener = await database.AddGardenerAsync();
        await new PlaceStore(database.ConnectionString).AddClimateAsync(place, Climates.Seattle.Climate, Token);
        await Store.SetPlaceAsync(gardener, place, Token);
        return gardener;
    }

    private async Task<long> AddCrossAsync(LivingPark park, string parents, string name) => (long)(await database.ScalarAsync($"""
        INSERT dbo.bred_cross (gardener_id, seed_kind_code, seed_cross_id, pollen_kind_code, pollen_cross_id, made_up_name, name) VALUES (@park, {parents}, @name, @name);
        SELECT CAST(SCOPE_IDENTITY() AS bigint);
        """, ("@park", park.GardenerId), ("@name", name)))!;

    private async Task<long> GiveAsync(long cross, long to)
    {
        await using var work = await Work.StartAsync(database.ConnectionString, Token);
        var given = await Crosses.GiveAsync(work, cross, to, Token);
        await work.CommitAsync(Token);
        return given;
    }

    // One of the park's plants becomes one of that cross.
    private async Task<Guid> MakePlantAsync(LivingPark park, long cross) => (Guid)(await database.ScalarAsync("""
        DECLARE @plant bigint = (SELECT TOP (1) p.plant_id FROM dbo.plant AS p JOIN dbo.wild_find AS w ON w.wild_find_id = p.wild_find_id
            WHERE p.gardener_id = @park AND p.place_code IS NOT NULL AND w.kind_code IS NOT NULL AND p.genome_id NOT IN (SELECT genome_id FROM dbo.founder) ORDER BY p.plant_id);
        UPDATE w SET kind_code = NULL, bred_cross_id = @cross FROM dbo.wild_find AS w JOIN dbo.plant AS p ON p.wild_find_id = w.wild_find_id WHERE p.plant_id = @plant;
        SELECT public_id FROM dbo.plant WHERE plant_id = @plant;
        """, ("@park", park.GardenerId), ("@cross", cross)))!;

    private async Task<string> NameAsync(long cross) => (string)(await database.ScalarAsync("SELECT name FROM dbo.bred_cross WHERE bred_cross_id = @id;", ("@id", cross)))!;

    private async Task<string> SeedParentAsync(long cross) => (string)(await database.ScalarAsync("SELECT seed_parent_name FROM dbo.bred_cross WHERE bred_cross_id = @id;", ("@id", cross)))!;

    private async Task<long> ZoneCrossAsync(long cross) => (long)(await database.ScalarAsync("SELECT zone_cross_id FROM dbo.bred_cross WHERE bred_cross_id = @id;", ("@id", cross)))!;
}
