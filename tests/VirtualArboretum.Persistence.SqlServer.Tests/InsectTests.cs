using VirtualArboretum.Environment.Fixed;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Tests.Genetics;
using VirtualArboretum.Tests.Shared;
using Climates = VirtualArboretum.Environment.World.Tests.Places;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>Insects, and the crosses they make (docs/spec/phase-3.md, F15 and F24), with a real SQL Server.</summary>
public class InsectTests(TestDatabase database)
{
    private static readonly DateTimeOffset Start = new(2027, 5, 10, 8, 20, 0, TimeSpan.Zero);
    private static readonly (Hexagon Place, Climate Climate) Where = Climates.Seattle;

    // One comes to every open flower in every hour that suits them, and always from another plant if there is one.
    private static readonly PlantWorld Busy = TestDatabase.CreateWorld(
        TestDatabase.GardenRules with { Insects = TestDatabase.GardenRules.Insects with { VisitsPerHour = 1, OwnPollenShare = 0 } });

    private static readonly WildWorld Wild = new(WildFloraTests.Populations, new OpenRegions(WildFloraTests.Regions));

    private readonly TestClock _clock = new(Start);
    private PlantWorld _world = TestDatabase.World;

    // C5: looked at all the time or hardly ever, insects did the same.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task InsectsDontMindWhoIsLooking(int number)
    {
        // Two of them with wild pollen too (docs/spec/phase-4.md, Z8).
        _world = number == 1 ? _world : TestDatabase.CreateWorld(TestDatabase.GardenRules, Wild);
        var random = new Random(number);
        var (watched, other) = (await PlantGardenAsync(number), await PlantGardenAsync(number));
        var (care, moveAt, clearAt) = (Start, Start.AddDays(random.Next(5, 20)), Start.AddDays(random.Next(20, 30)));
        var cutAt = Start.AddDays(17);
        while (_clock.Now < Start.AddDays(60))
        {
            // Both get the same, and the other one nothing else.
            var isCare = _clock.Now >= care && _clock.Now < Start.AddDays(25);
            foreach (var (gardener, plants) in new[] { watched, other })
            {
                if (isCare)
                {
                    await Store.CareForAllAsync(gardener, CareAction.Water, Guid.NewGuid(), Token);
                }

                // Cutting depends on which flowers bear a pod, and insects on which are cut.
                if (_clock.Now >= cutAt)
                {
                    await Store.RecordCareAsync(plants[2], CareAction.PruneSpentFlowers, Guid.NewGuid(), Token);
                    await Store.RecordCareAsync(plants[3], CareAction.PruneSpentFlowers, Guid.NewGuid(), Token);
                }

                if (_clock.Now >= moveAt)
                {
                    await Store.MoveAsync(plants[0], Spot.Greenhouse, cancellationToken: Token);
                }

                if (_clock.Now >= clearAt)
                {
                    await Store.ClearAsync(plants[1], Token);
                }
            }

            cutAt = _clock.Now >= cutAt ? _clock.Now.AddHours(random.Next(20, 60)) : cutAt;
            care = isCare ? _clock.Now.AddHours(random.Next(36, 60)) : care;
            moveAt = _clock.Now >= moveAt ? DateTimeOffset.MaxValue : moveAt;
            clearAt = _clock.Now >= clearAt ? DateTimeOffset.MaxValue : clearAt;
            await Store.CatchUpAsync(watched.Plants[random.Next(2, 4)], Token);
            _clock.Now += TimeSpan.FromMinutes(random.Next(10, 600));
        }

        await Store.CatchUpAsync(watched.Plants[3], Token);
        await Store.CatchUpAsync(other.Plants[3], Token);
        var visits = await PollinationsAsync(watched.Gardener);
        Assert.Contains(visits, visit => visit.StartsWith("by_insects", StringComparison.Ordinal));
        Assert.Equal(visits, await PollinationsAsync(other.Gardener));
        Assert.Equal(number > 1, visits.Any(visit => visit.Contains("Seattle", StringComparison.Ordinal)));
        Assert.All(watched.Plants[2..], plant => Assert.True(Store.ReplayAsync(plant, Token).Result!.IsExact));

        async Task<(long Gardener, List<Guid> Plants)> PlantGardenAsync(int seed)
        {
            var gardener = await AddGardenerAsync();
            var plants = new List<Guid>();
            foreach (var founder in new[] { "annual-01", "annual-02", "annual-03", "annual-01" })
            {
                plants.Add(await PlantAsync(gardener, founder, randomSeed: plants.Count == 3 ? PlantStoreTests.SeedsWithSport.Value[0] : seed));
            }

            await database.RowsAsync("UPDATE dbo.garden SET random_seed = @seed WHERE gardener_id = @gardener;", ("@seed", (long)seed), ("@gardener", gardener));
            return (gardener, plants);
        }

        async Task<List<string>> PollinationsAsync(long gardener) => [.. (await database.RowsAsync("""
            SELECT CONCAT_WS(' ', o.way_code, o.pollinated_at, o.pod_number, o.random_seed, o.branch_key, o.flowering, o.head_number, 'from', o.pollen_branch_key, o.kind_code, IIF(c.bred_cross_id IS NULL, '', 'a cross'), -- whose name is made up by chance
                (SELECT CONCAT_WS(' ', x.kind_code, x.week_start, x.plant_number, x.region_name) FROM dbo.outside_pollen AS x WHERE x.pollination_id = o.pollination_id),
                (SELECT COUNT(*) FROM dbo.plant WHERE gardener_id = p.gardener_id AND plant_id <= p.plant_id),
                (SELECT COUNT(*) FROM dbo.plant WHERE gardener_id = p.gardener_id AND plant_id <= o.pollen_plant_id))
            FROM dbo.pollination AS o JOIN dbo.plant AS p ON p.plant_id = o.plant_id LEFT JOIN dbo.bred_cross AS c ON c.bred_cross_id = o.bred_cross_id
            WHERE p.gardener_id = @gardener ORDER BY o.pollinated_at, p.plant_id, o.pollination_id;
            """, ("@gardener", gardener))).Select(row => (string)row[0])];
    }

    [Fact]
    public async Task InsectsComeOnlyOutdoorsByDayWhenItIsWarmAndDry()
    {
        _world = Busy;
        var gardener = await AddGardenerAsync();
        var plants = new[] { await PlantAsync(gardener, "annual-01"), await PlantAsync(gardener, "annual-01"), await PlantAsync(gardener, "annual-01", Spot.Greenhouse) };
        await LiveUntilAsync(gardener, plants, visit => visit.Plant.Stage >= LifeStage.Seeding);

        var visits = await database.RowsAsync("""
            SELECT DATEADD(HOUR, -1, o.pollinated_at), w.temperature, w.rain_mm FROM dbo.pollination AS o JOIN dbo.plant AS p ON p.plant_id = o.plant_id
            LEFT JOIN dbo.weather_hour AS w ON w.zone_code = @zone AND w.starts_at = DATEADD(HOUR, -1, o.pollinated_at)
            WHERE p.gardener_id = @gardener AND o.way_code = 'by_insects';
            """, ("@gardener", gardener), ("@zone", Where.Place.Code));
        Assert.Equal(8, visits.Count); // four pods each, and no more
        Assert.All(visits, visit =>
        {
            Assert.True((decimal)visit[1] >= 10);
            Assert.Equal(0m, visit[2]);
            Assert.True(new OutdoorEnvironment(Where.Place, Where.Climate, TestDatabase.Rules.Outdoors!, new Dictionary<DateTimeOffset, WeatherHour>()).Sample((DateTimeOffset)visit[0]).IsDaylight);
        });
        Assert.Equal(PollinationWay.ByItself, Assert.Single((await Garden.ListPodsAsync(gardener, plants[2], Token))[plants[2]]).Way);
    }

    // B28: flowers that open for the full moon only take and give pollen while they are open, by insects and by hand.
    [Fact]
    public async Task MoonFlowersArePollinatedOnlyWhileTheyAreOpen()
    {
        var rules = TestDatabase.GardenRules.Insects with { VisitsPerHour = 0.06, OwnPollenShare = 0 };
        _world = new PlantWorld([TestGenetics.Catalogue, TestGenetics.BreedingCatalogue, TestShrub.Catalogue, TestTree.Catalogue], [TestDatabase.Rules], compressionFactor: 9, new FixedEnvironment(), TestDatabase.GardenRules with { Insects = rules });
        _clock.Now = new DateTimeOffset(2027, 5, 8, 8, 20, 0, TimeSpan.Zero); // the moon is full on May 21, and they flower from about May 22
        await database.AddFounderAsync("moon", TestGenetics.FounderWith("MNB=M"));

        // The same two gardens, but for the moon flowers.
        var (moon, ordinary) = (await GardenOfAsync("moon"), await GardenOfAsync("annual-01"));
        var (asked, refused, given) = (false, false, false);
        for (var step = 0; step < 150 && (await Store.CatchUpAsync(moon.Plants[0], Token))!.Plant.Stage <= LifeStage.Flowering; step++)
        {
            foreach (var (gardener, plants) in new[] { moon, ordinary })
            {
                await Store.CareForAllAsync(gardener, CareAction.Water, Guid.NewGuid(), Token);
                await Store.CareForAllAsync(gardener, CareAction.Feed, Guid.NewGuid(), Token);
            }

            var visit = (await Store.CatchUpAsync(moon.Plants[0], Token))!;
            if (visit.Seen.Stage == LifeStage.Flowering && !visit.HasOpenFlower)
            {
                asked = true;
                Assert.Equal(PollinationOutcome.NoOpenFlower, await ByHandAsync(moon.Plants[0], moon.Plants[1]));
                if ((await Store.CatchUpAsync(moon.Plants[2], Token))!.HasOpenFlower)
                {
                    refused = true;
                    Assert.Equal(PollinationOutcome.NoPollen, await ByHandAsync(moon.Plants[2], moon.Plants[1]));
                }
            }
            else if (visit.HasOpenFlower && !given)
            {
                given = true;
                Assert.Equal(PollinationOutcome.Pollinated, await ByHandAsync(moon.Plants[0], moon.Plants[1]));
            }

            _clock.Now += TimeSpan.FromHours(8);
        }

        Assert.Equal((true, true, true), (asked, refused, given));
        var closed = (await Store.ReplayAsync(moon.Plants[0], Token))!.Moments
            .Where(moment => moment is { Stage: LifeStage.Flowering, Looks.Plant.MoonBloom.IsOpen: false }).Select(moment => moment.At).ToHashSet();
        Assert.NotEmpty(closed);
        Assert.DoesNotContain(await VisitsAsync(moon), closed.Contains);
        Assert.Contains(await VisitsAsync(ordinary), closed.Contains);

        async Task<(long Gardener, List<Guid> Plants)> GardenOfAsync(string founder)
        {
            var gardener = await AddGardenerAsync();
            List<Guid> plants = [await PlantAsync(gardener, founder), await PlantAsync(gardener, founder), await PlantAsync(gardener, "annual-01", Spot.Greenhouse)];
            await database.RowsAsync("UPDATE dbo.garden SET random_seed = 3 OUTPUT inserted.gardener_id WHERE gardener_id = @gardener;", ("@gardener", gardener));
            return (gardener, plants);
        }

        Task<PollinationOutcome> ByHandAsync(Guid to, Guid from) => Store.PollinateAsync(moon.Gardener, new FlowerChoice(to), new FlowerChoice(from), Guid.NewGuid(), Token);

        async Task<List<DateTimeOffset>> VisitsAsync((long Gardener, List<Guid> Plants) garden) => [.. (await database.RowsAsync("""
            SELECT DATEADD(HOUR, -1, o.pollinated_at) FROM dbo.pollination AS o JOIN dbo.plant AS p ON p.plant_id = o.plant_id
            WHERE p.gardener_id = @gardener AND o.way_code = 'by_insects';
            """, ("@gardener", garden.Gardener))).Select(row => (DateTimeOffset)row[0])];
    }

    // F24: only the gardener names a cross, and only once they know of it.
    [Fact]
    public async Task ACrossByInsectsWaitsToBeIdentified()
    {
        _world = Busy;
        var gardener = await AddGardenerAsync();
        var amber = await PlantAsync(gardener, "annual-03");
        await LiveUntilAsync(gardener, [amber], visit => visit.Plant.Stage >= LifeStage.Vegetative);
        var white = await PlantAsync(gardener, "annual-02");
        await LiveUntilAsync(gardener, [white], visit => visit.Plant.Stage >= LifeStage.Seeding);
        await LiveUntilAsync(gardener, [amber], visit => visit.Plant.Stage >= LifeStage.Seeding);

        var bearer = (await Garden.ListPodsAsync(gardener, null, Token)).First(pods => pods.Any(pod => pod.Seeds.Cross is not null));
        var pod = bearer.First(pod => pod.Seeds.Cross is not null);
        var cross = pod.Seeds.Cross!;
        Assert.Equal((PollinationWay.ByInsects, false), (pod.Way, cross.IsIdentified));
        Assert.Equal(NamingOutcome.NoSuchCross, await Crossings.RenameAsync(gardener, cross.Id, "Too Soon", Token));

        Assert.Equal(KeepingOutcome.Kept, await Store.KeepSeedsAsync(gardener, bearer.Key, pod.Id, [1], Token));
        var child = (await Store.PlantBredAsync(gardener, pod.Id, 1, cancellationToken: Token)).PublicId!.Value;
        Assert.Null((await Crossings.IdentifyAsync(await database.AddGardenerAsync(), child, _clock.Now, Token)).Cross);
        Assert.Null((await Crossings.IdentifyAsync(gardener, white, _clock.Now, Token)).Cross);

        // Until then only the plant that bears the pod is known, and the other one's journal says nothing (B19).
        var giver = bearer.Key == white ? amber : white;
        Assert.Null(pod.Pollen);
        Assert.Null(cross.PollenParent);
        Assert.Null((await Garden.FindOriginAsync(child, Token))!.PollenParent);
        Assert.Contains("\"side\":\"unknown\"", await JournalAsync(bearer.Key));
        Assert.DoesNotContain("\"other\"", await JournalAsync(bearer.Key));
        Assert.DoesNotContain("\"gave\"", await JournalAsync(giver));
        var identified = (await Crossings.IdentifyAsync(gardener, child, _clock.Now, Token)).Cross!;
        Assert.Equal(cross with { IsIdentified = true, PollenParent = identified.PollenParent }, identified);
        Assert.Equal(["Tall amber", "White button"], new[] { identified.SeedParent, identified.PollenParent }.Order());
        Assert.Equal(giver, (await Garden.FindOriginAsync(child, Token))!.PollenParent!.Id);
        Assert.Contains("\"side\":\"gave\"", await JournalAsync(giver));
        Assert.Equal((null, false), await Crossings.IdentifyAsync(gardener, child, _clock.Now, Token));
        Assert.Equal(NamingOutcome.Named, await Crossings.RenameAsync(gardener, cross.Id, "Bee's Choice", Token));
        Assert.Equal("Bee's Choice", (await Garden.FindPlantAsync(gardener, child, Token))!.Kind.Name);

        async Task<string> JournalAsync(Guid plant) => string.Join('\n', (await Garden.ReadHistoryAsync(gardener, plant, Token))!
            .Where(entry => entry.Event?.Kind == HistoryEntry.Pollinated).Select(entry => entry.Event!.Detail));
    }

    // M33: where wild pollen came from is known once the cross is identified, and for that one has to know the kind.
    [Fact]
    public async Task AWildParentStaysUnknownUntilItsKindIsKnown()
    {
        _world = TestDatabase.CreateWorld(TestDatabase.GardenRules with { Insects = TestDatabase.GardenRules.Insects with { VisitsPerHour = 1, OwnPollenShare = 0 } }, Wild);
        var gardener = await AddGardenerAsync();
        var first = await PlantAsync(gardener, "annual-01");
        await database.RowsAsync("UPDATE dbo.garden SET wild_from = @later WHERE gardener_id = @gardener;", ("@later", Start.AddYears(1)), ("@gardener", gardener));
        await LiveUntilAsync(gardener, [first], visit => visit.Plant.Stage >= LifeStage.Seeding);
        Assert.All((await Garden.ListPodsAsync(gardener, null, Token))[first], pod => Assert.Equal((first, null), (pod.Pollen!.Id, pod.Outside))); // M35

        await database.RowsAsync("UPDATE dbo.garden SET wild_from = @now WHERE gardener_id = @gardener;", ("@now", _clock.Now), ("@gardener", gardener));
        await Store.ClearAsync(first, Token);
        var plants = new[] { await PlantAsync(gardener, "annual-01"), await PlantAsync(gardener, "annual-01", randomSeed: 5) };
        await LiveUntilAsync(gardener, plants, visit => visit.Plant.Stage >= LifeStage.Seeding);
        var pods = (await Garden.ListPodsAsync(gardener, null, Token)).SelectMany(each => each.Select(pod => (Plant: each.Key, Pod: pod))).Where(each => each.Pod.Outside is not null).ToList();
        Assert.NotEmpty(pods);
        Assert.All(pods, each =>
        {
            // Of the same kind there is no cross, and so nothing to find out (P4).
            Assert.Equal((null, PollinationWay.ByInsects, 1), (each.Pod.Pollen, each.Pod.Way, each.Pod.Seeds.Generation));
            Assert.Equal(each.Pod.Seeds.Cross is null ? new OutsidePollen(each.Pod.Seeds.Pure, "Seattle") : new OutsidePollen(null, null), each.Pod.Outside);
        });

        var (bearer, pod) = pods.First(each => each.Pod.Seeds.Cross is not null);
        Assert.Equal(KeepingOutcome.Kept, await Store.KeepSeedsAsync(gardener, bearer, pod.Id, [1, 2], Token));
        var child = (await Store.PlantBredAsync(gardener, pod.Id, 1, cancellationToken: Token)).PublicId!.Value;
        await LiveUntilAsync(gardener, [child], visit => visit.HasOpenFlower);
        Assert.Equal((null, true), await Crossings.IdentifyAsync(gardener, child, _clock.Now, Token));
        Assert.Equal(new OutsidePollen(null, null), (await Garden.FindOriginAsync(child, Token))!.Outside);
        var (parents, line) = await FamilyAsync();
        Assert.Equal((bearer, null, true, new OutsidePollen(null, null)), (parents.Seed.Id, parents.Pollen, parents.IsPollenUnknown, parents.Outside));
        Assert.Null(line);
        Assert.Contains("\"side\":\"outside\"", await JournalAsync());
        Assert.DoesNotContain("\"other\"", await JournalAsync());
        Assert.DoesNotContain("Seattle", await JournalAsync());

        // Looked at on a walk. What isn't a kind is passed over, and looking twice is the same.
        var kind = (string)(await database.RowsAsync(
            "SELECT x.kind_code FROM dbo.outside_pollen AS x JOIN dbo.pollination AS o ON o.pollination_id = x.pollination_id WHERE o.public_id = @pod;", ("@pod", pod.Id)))[0][0];
        await Crossings.SeeKindsAsync(gardener, [kind, "no-such-kind"], Token);
        await Crossings.SeeKindsAsync(gardener, [kind], Token);
        var (cross, isKindUnknown) = await Crossings.IdentifyAsync(gardener, child, _clock.Now, Token);
        Assert.Equal((true, false), (cross!.IsIdentified, isKindUnknown));
        var origin = (await Garden.FindOriginAsync(child, Token))!;
        Assert.Equal((kind, cross.PollenParent, "Seattle", null), (origin.Outside!.Kind!.Code, origin.Outside.Kind.Name, origin.Outside.Region, origin.PollenParent));
        Assert.Equal((null, false, origin.Outside), ((await FamilyAsync()).Parents is var known ? (known.Pollen, known.IsPollenUnknown, known.Outside) : default));
        Assert.Contains($"\"other\":\"{cross.PollenParent}\"", await JournalAsync());
        Assert.True((await Store.ReplayAsync(bearer, Token))!.IsExact);

        // P6: a gift names the kind, and not the region, which is the giver's.
        var (ada, ben) = (await NameAsync("Ada", gardener), await NameAsync("Ben", await database.AddGardenerAsync()));
        var herbarium = new Herbarium(database.ConnectionString, Garden, Store, _world);
        var gifts = new GiftStore(database.ConnectionString, Garden, herbarium, _clock);
        Assert.Equal(GivingOutcome.Given, await gifts.GiveAsync(ada, ben.PublicId, new SeedSource(Pod: pod.Id), 1, Guid.NewGuid(), Token));
        var label = Assert.Single(await gifts.ListAsync(ben.GardenerId, Token));
        Assert.Equal((null, cross.PollenParent, true, false), (label.PollenParent!.Name, label.PollenParent.Kind, label.PollenParent.IsWild, label.IsPollenUnknown));
        Assert.Equal(0, await database.ScalarAsync("SELECT COUNT(*) FROM dbo.seed_gift WHERE gardener_id = @ben AND (CHARINDEX('Seattle', pollen_parent) > 0 OR region_name IS NOT NULL);", ("@ben", ben.GardenerId)));

        async Task<(Parents Parents, LineProgress? Line)> FamilyAsync()
        {
            var families = new Families(database.ConnectionString, Garden, new Herbarium(database.ConnectionString, Garden, Store, _world), _world, _clock);
            var family = (await families.ReadAsync(gardener, child, Token))!;
            return (family.Plants.Single(relative => relative.Plant.PublicId == child).Parents!, family.Line);
        }

        // Without pollen of the same kind, which has nothing to hide.
        async Task<string> JournalAsync() => string.Join('\n', (await Garden.ReadHistoryAsync(gardener, bearer, Token))!
            .Where(entry => entry.Event?.Kind == HistoryEntry.Pollinated).Select(entry => entry.Event!.Detail!).Where(detail => detail.Contains("outside", StringComparison.Ordinal) && !detail.Contains("First annual", StringComparison.Ordinal)));
    }

    // M30, Z10: a source with nothing in flower leaves its share to the others, in proportion.
    [Theory]
    [InlineData(true, true, 0.588, 0.294)]
    [InlineData(true, false, 0.667, 0.333)]
    [InlineData(false, true, 0.833, 0)]
    [InlineData(false, false, 1, 0)]
    public void PollenComesFromEachSourceByItsShare(bool hasOthers, bool hasWild, double own, double garden)
    {
        var insects = new Insects(gardenSeed: 7, TestDatabase.GardenRules.Insects with { VisitsPerHour = 1 });
        OpenPlant[] open = [new(1, true, false), .. hasOthers ? new OpenPlant[] { new(2, true, false), new(3, true, false) } : []];
        var visits = Enumerable.Range(0, 20_000).Select(hour => insects.VisitTo(Start.AddHours(hour), open[0], open, hasWild ? 5 : 0)!).ToList();
        Assert.InRange(ShareOf(visit => visit.From?.Number == 1), own - 0.015, own + 0.015);
        Assert.InRange(ShareOf(visit => visit.From?.Number > 1), garden - 0.015, garden + 0.015);
        Assert.InRange(ShareOf(visit => visit.From is null), 1 - own - garden - 0.015, 1 - own - garden + 0.015);
        Assert.Equal(hasWild ? 5 : 0, visits.Where(visit => visit.From is null).Select(visit => visit.Outside).Distinct().Count());

        double ShareOf(Func<InsectVisit, bool> isSo) => visits.Count(isSo) / (double)visits.Count;
    }

    // Making it by hand is another way to get to know it.
    [Fact]
    public async Task ACrossByInsectsIsNewWhenItIsMadeByHand()
    {
        var gardener = await database.AddGardenerAsync();
        var amber = await PlantAsync(gardener, "annual-03", Spot.Greenhouse);
        await LiveUntilAsync(gardener, [amber], visit => visit.Plant.Stage >= LifeStage.Vegetative);
        var white = await PlantAsync(gardener, "annual-02", Spot.Greenhouse);
        await LiveUntilAsync(gardener, [amber, white], visit => visit.HasOpenFlower);
        var (first, second, third) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await PollinateAsync(first);
        await database.RowsAsync("UPDATE dbo.bred_cross SET identified_at = NULL WHERE gardener_id = @gardener;", ("@gardener", gardener));

        _clock.Now += TimeSpan.FromMinutes(5);
        await PollinateAsync(second);
        _clock.Now += TimeSpan.FromMinutes(5);
        await PollinateAsync(third);
        Assert.True((await Crossings.FindNewAsync(white, second, Token))!.IsIdentified);
        Assert.Null(await Crossings.FindNewAsync(white, third, Token));

        // Each time on another flower. Cutting the withered ones brings new ones.
        async Task PollinateAsync(Guid request)
        {
            var pods = (await Garden.ListPodsAsync(gardener, white, Token))[white].Select(pod => pod.Site).ToList();
            if ((await Store.CatchUpAsync(white, Token))!.FlowersForPollen(onBranch: false, pods).Count == 0)
            {
                await Store.RecordCareAsync(white, CareAction.PruneSpentFlowers, Guid.NewGuid(), Token);
                await LiveUntilAsync(gardener, [white], visit => visit.FlowersForPollen(onBranch: false, pods).Count > 0);
            }

            Assert.Equal(PollinationOutcome.Pollinated, await Store.PollinateAsync(gardener, new FlowerChoice(white), new FlowerChoice(amber), request, Token));
        }
    }

    private async Task<Account> NameAsync(string name, long gardener)
    {
        await database.RowsAsync(
            "INSERT dbo.account (gardener_id, name, password_hash, joined_at) VALUES (@id, @name, 'x', @now);", ("@id", gardener), ("@name", $"{name} {gardener}"), ("@now", _clock.Now));
        await new GiftStore(database.ConnectionString, Garden, new Herbarium(database.ConnectionString, Garden, Store, _world), _clock).SetTakesGiftsAsync(gardener, true, Token);
        return (await new AccountStore(database.ConnectionString, _clock).FindAsync(gardener, Token))!;
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private PlantStore Store => new(database.ConnectionString, _world, _clock);

    private GardenStore Garden => new(database.ConnectionString);

    private CrossStore Crossings => new(database.ConnectionString);

    private async Task<long> AddGardenerAsync()
    {
        var gardener = await database.AddGardenerAsync();
        await new PlaceStore(database.ConnectionString).AddClimateAsync(Where.Place, Where.Climate, Token);
        await Store.SetPlaceAsync(gardener, Where.Place, Token);
        return gardener;
    }

    private async Task<Guid> PlantAsync(long gardener, string founder, Spot spot = Spot.Outdoors, long randomSeed = 0) =>
        (await Store.PlantFounderAsync(gardener, founder, randomSeed, spot: spot, cancellationToken: Token)).PublicId!.Value;

    // Well kept, until all of them are that far.
    private async Task LiveUntilAsync(long gardener, Guid[] plants, Func<PlantVisit, bool> isThere)
    {
        for (var step = 0; step < 150; step++)
        {
            await Store.CareForAllAsync(gardener, CareAction.Water, Guid.NewGuid(), Token);
            await Store.CareForAllAsync(gardener, CareAction.Feed, Guid.NewGuid(), Token);
            var areThere = true;
            foreach (var plant in plants)
            {
                areThere &= isThere((await Store.CatchUpAsync(plant, Token))!);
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
