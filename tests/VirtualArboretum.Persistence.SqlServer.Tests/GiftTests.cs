using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Tests.Shared;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>Seeds given from one drawer to another (docs/spec/phase-4.md, M23 to M27 and M29b; ADR 0048), with a real SQL Server.</summary>
public class GiftTests(TestDatabase database)
{
    private const int Bred = 3;
    private const string LookOfWhite = """{"flower_colour":"white","petal_form":"single","leaf_form":"flat","has_glands":false,"traits":[]}""";
    private readonly TestClock _clock = new(new DateTimeOffset(2027, 5, 10, 8, 20, 0, TimeSpan.Zero));

    // Z6, and M23 to M25: what comes along, what doesn't, and what is known of it at the third gardener and back home.
    [Fact]
    public async Task ACrossTravelsWithItsLabelAndItsName()
    {
        var (ada, ben, cleo) = (await JoinAsync("Ada"), await JoinAsync("Ben"), await JoinAsync("Cleo"));
        var (pod, white, amber) = await BreedAsync(ada);
        var cross = (await Seeds.ListBredAsync(ada.GardenerId, Token))[0].Origin.Kind.Cross!;
        Assert.Equal((false, null), (cross.IsGiven, cross.NamedBy));
        Assert.Equal(NamingOutcome.Named, await Crosses.RenameAsync(ada.GardenerId, cross.Id, "Harbour Light", Token));

        // Sent twice, it is given once.
        var request = Guid.NewGuid();
        Assert.Equal(GivingOutcome.Given, await Gifts.GiveAsync(ada, ben.PublicId, new SeedSource(Pod: pod), 2, request, Token));
        Assert.Equal(GivingOutcome.Given, await Gifts.GiveAsync(ada, ben.PublicId, new SeedSource(Pod: pod), 2, request, Token));
        Assert.Equal(1, (await Seeds.ListBredAsync(ada.GardenerId, Token)).Single().InDrawer);
        Assert.Equal(GivingOutcome.NotInDrawer, await Gifts.GiveAsync(ada, ben.PublicId, new SeedSource(Pod: pod), 2, Guid.NewGuid(), Token));
        Assert.Equal([1, 2], (await Garden.ListPodsAsync(ada.GardenerId, white, Token))[white].Single(each => each.Id == pod).Given);

        var gift = Assert.Single(await Gifts.ListAsync(ben.GardenerId, Token));
        Assert.Equal((2, ada.Name, ada.Name, GiftSource.Bred, _clock.Now, false), (gift.InDrawer, gift.From, gift.By, gift.Source, gift.GivenAt, gift.IsPollenUnknown));
        Assert.Equal(("Harbour Light", true, ada.Name, 1), (gift.Kind.Name, gift.Kind.Cross!.IsGiven, gift.Kind.Cross.NamedBy, gift.Kind.Generation));
        Assert.Equal((white, "Old White"), (gift.SeedParent!.Id, gift.SeedParent.Name));
        Assert.Equal((amber, null), (gift.PollenParent!.Id, gift.PollenParent.Name));
        Assert.True(gift.SeedParent.Looks!.Value.GetProperty("flowers").GetProperty("opened").GetDouble() > 0);
        Assert.Contains(await database.RowsAsync("SELECT title FROM dbo.notice WHERE gardener_id = @id AND kind_code = 'seed_given';", ("@id", ben.GardenerId)), row => ((string)row[0]).Contains(ada.Name!));

        // What changes at home later changes nothing in the other garden.
        await Crosses.RenameAsync(ada.GardenerId, cross.Id, "Something Else", Token);
        await database.RowsAsync("UPDATE dbo.plant SET name = N'New name' WHERE public_id = @id;", ("@id", white));
        gift = Assert.Single(await Gifts.ListAsync(ben.GardenerId, Token));
        Assert.Equal(("Harbour Light", "Old White"), (gift.Kind.Name, gift.SeedParent!.Name));

        // Sown, it has its name and its parents, and only its own gardener can sow it.
        Assert.Equal(PlantingOutcome.NotInDrawer, (await Store.PlantGivenAsync(cleo.GardenerId, gift.Id, 1, cancellationToken: Token)).Outcome);
        var plant = (await Store.PlantGivenAsync(ben.GardenerId, gift.Id, 1, cancellationToken: Token)).PublicId!.Value;
        var summary = (await Garden.FindPlantAsync(ben.GardenerId, plant, Token))!;
        Assert.Equal((gift.Id, gift.Kind, false), (summary.Gift!.Value, summary.Kind, summary.IsFromShelf));
        var tree = (await Families.ReadAsync(ben.GardenerId, plant, Token))!;
        Assert.Equal((plant, null), (Assert.Single(tree.Plants).Plant.PublicId, tree.Plants[0].Parents));
        Assert.Equal(NamingOutcome.CameWithAGift, await Crosses.RenameAsync(ben.GardenerId, gift.Kind.Cross!.Id, "Mine", Token));
        Assert.Contains(GuessKind.FlowerColour, await new GuessStore(database.ConnectionString, Store, TestDatabase.World, _clock).ListQuestionsAsync(ben.GardenerId, plant, Token));

        // Given on, it says who bred it and who gave it. Back home it is what it was.
        Assert.Equal(GivingOutcome.Given, await GiveAsync(ben, cleo, new SeedSource(Gift: gift.Id)));
        Assert.Equal(0, (await Gifts.ListAsync(ben.GardenerId, Token)).Single().InDrawer);
        var second = Assert.Single(await Gifts.ListAsync(cleo.GardenerId, Token));
        Assert.Equal((ben.Name, ada.Name, "Harbour Light", ada.Name, "Old White"), (second.From, second.By, second.Kind.Name, second.Kind.Cross!.NamedBy, second.SeedParent!.Name));
        Assert.Equal(GivingOutcome.Given, await GiveAsync(cleo, ada, new SeedSource(Gift: second.Id)));
        var home = Assert.Single(await Gifts.ListAsync(ada.GardenerId, Token));
        Assert.Equal((cross.Id, "Something Else", false), (home.Kind.Cross!.Id, home.Kind.Name, home.Kind.Cross.IsGiven));

        // What is bred from a given plant is one's own to name, a generation later. Two of the same gift make the same cross as it.
        var own = await PollinateAsync(ben, plant);
        Assert.Equal((2, gift.Kind.Cross.Id), (own.Kind.Generation, own.Kind.Cross!.Id));

        // Who leaves takes their name along. The gift stays, and can be given on.
        await RemoveAsync(ada);
        Assert.Equal(0, await database.ScalarAsync("SELECT COUNT(*) FROM dbo.notice WHERE CHARINDEX(@name, CONCAT(title, body)) > 0;", ("@name", ada.Name!)));
        gift = Assert.Single(await Gifts.ListAsync(ben.GardenerId, Token));
        Assert.Equal((null, null, "Harbour Light", null), (gift.From, gift.By, gift.Kind.Name, gift.Kind.Cross!.NamedBy));
        Assert.Equal((null, null, white), (gift.SeedParent!.Name, gift.PollenParent!.Name, gift.SeedParent.Id));
        Assert.Equal((ben.Name, null, null), (Assert.Single(await Gifts.ListAsync(cleo.GardenerId, Token)) is var last ? (last.From, last.By, last.SeedParent!.Name) : default));
        Assert.NotNull(await Store.CatchUpAsync(plant, Token));
    }

    // 2A: no more than the giver knew.
    [Fact]
    public async Task AnUnknownParentStaysUnknownAndAVarietyKeepsItsName()
    {
        var (ada, ben) = (await JoinAsync("Ada"), await JoinAsync("Ben"));
        var (pod, white, _) = await BreedAsync(ada);
        await database.RowsAsync("UPDATE dbo.bred_cross SET identified_at = NULL WHERE gardener_id = @id;", ("@id", ada.GardenerId));
        Assert.Equal(GivingOutcome.Given, await GiveAsync(ada, ben, new SeedSource(Pod: pod)));
        var gift = Assert.Single(await Gifts.ListAsync(ben.GardenerId, Token));
        Assert.Equal((white, null, true, false), (gift.SeedParent!.Id, gift.PollenParent, gift.IsPollenUnknown, gift.Kind.Cross!.IsIdentified));
        Assert.Null(gift.Kind.Cross.PollenParent);

        // Once the giver has identified it, the next ones come with that, and the label of the first stays as it was.
        await database.RowsAsync("UPDATE dbo.bred_cross SET identified_at = @now WHERE gardener_id = @id;", ("@id", ada.GardenerId), ("@now", _clock.Now));
        Assert.Equal(GivingOutcome.Given, await GiveAsync(ada, ben, new SeedSource(Pod: pod)));
        var gifts = await Gifts.ListAsync(ben.GardenerId, Token);
        Assert.Equal([false, true], gifts.Select(each => each.IsPollenUnknown));
        Assert.Equal(gifts[0].Kind, gifts[1].Kind);

        // G6: somebody else gets one that nobody has identified, and can do so once it flowers. Nobody else learns of it.
        var cleo = await JoinAsync("Cleo");
        await database.RowsAsync("UPDATE dbo.bred_cross SET identified_at = NULL WHERE gardener_id = @id;", ("@id", ada.GardenerId));
        Assert.Equal(GivingOutcome.Given, await GiveAsync(ada, cleo, new SeedSource(Pod: pod)));
        var sown = (await Store.PlantGivenAsync(cleo.GardenerId, Assert.Single(await Gifts.ListAsync(cleo.GardenerId, Token)).Id, 1, cancellationToken: Token)).PublicId!.Value;
        await LiveUntilAsync(cleo.GardenerId, LifeStage.Flowering, sown);
        var known = (await Crosses.IdentifyAsync(cleo.GardenerId, sown, _clock.Now, Token)).Cross!;
        Assert.Equal((true, gifts[0].Kind.Cross!.PollenParent), (known.IsIdentified, known.PollenParent));
        Assert.True(Assert.Single(await Gifts.ListAsync(cleo.GardenerId, Token)).IsPollenUnknown);
        Assert.Equal(1, await database.ScalarAsync("SELECT COUNT(*) FROM dbo.bred_cross WHERE gardener_id = @id AND identified_at IS NULL;", ("@id", ada.GardenerId)));

        // A line that was named.
        var another = (await Store.PlantFounderAsync(ada.GardenerId, "annual-02", 1, cancellationToken: Token)).PublicId!.Value;
        await database.RowsAsync("""
            INSERT dbo.variety (gardener_id, name, looks, named_at) VALUES (@id, N'Lantern', @looks, @now);
            UPDATE dbo.plant SET variety_id = SCOPE_IDENTITY() WHERE public_id = @plant;
            """, ("@id", ada.GardenerId), ("@now", _clock.Now), ("@looks", LookOfWhite), ("@plant", another));
        var line = await PollinateAsync(ada, another);
        Assert.Equal("Lantern", line.Kind.Variety!.Name);
        Assert.Equal(GivingOutcome.Given, await GiveAsync(ada, ben, new SeedSource(Pod: line.Pod)));
        var named = (await Gifts.ListAsync(ben.GardenerId, Token))[0];
        Assert.Equal(("Lantern", true, ada.Name), (named.Kind.Variety!.Name, named.Kind.Variety.IsGiven, named.Kind.Variety.NamedBy));
        Assert.Equal(VarietyOutcome.CameWithAGift, await Families.RenameAsync(ben.GardenerId, named.Kind.Variety.Id, "Mine", Token));
        var plant = (await Store.PlantGivenAsync(ben.GardenerId, named.Id, 1, cancellationToken: Token)).PublicId!.Value;
        Assert.Equal(named.Kind, (await Garden.FindPlantAsync(ben.GardenerId, plant, Token))!.Kind);
        await database.RowsAsync( // so that no hidden gene gets in the way
            "UPDATE dbo.plant SET genome_id = (SELECT genome_id FROM dbo.founder WHERE code = 'annual-02') WHERE public_id = @plant;", ("@plant", plant));
        Assert.Equal("Lantern", (await PollinateAsync(ben, plant)).Kind.Variety!.Name);
    }

    // M24: whatever is in the drawer. And M29b.
    [Fact]
    public async Task FindsAndSeasonalSeedsCanBeGivenAndAnyCanBeLetGo()
    {
        var (ada, ben) = (await JoinAsync("Ada"), await JoinAsync("Ben"));
        var find = await FindAsync(ada);
        await TakeAsync(ada, 2);
        Assert.Equal(GivingOutcome.Given, await GiveAsync(ada, ben, new SeedSource(Find: find)));
        Assert.Equal(GivingOutcome.Given, await GiveAsync(ada, ben, new SeedSource(Founder: "annual-02")));
        Assert.Equal(GivingOutcome.NotInDrawer, await GiveAsync(ada, ben, new SeedSource(Find: find)));
        Assert.Equal(GivingOutcome.NotInDrawer, await GiveAsync(ada, ben, new SeedSource(Founder: "annual-03")));

        var gifts = await Gifts.ListAsync(ben.GardenerId, Token);
        Assert.Equal([(GiftSource.Shelf, null, null), (GiftSource.Found, ada.Name, new FoundAt("Somewhere", "A park", _clock.Now, "Eugene"))], gifts.Select(gift => (gift.Source, gift.By, gift.Found)));
        Assert.All(gifts, gift => Assert.Equal((0, null, null), (gift.Kind.Generation, gift.SeedParent, gift.PollinatedAt)));
        foreach (var gift in gifts)
        {
            var plant = (await Store.PlantGivenAsync(ben.GardenerId, gift.Id, 1, cancellationToken: Token)).PublicId!.Value;
            var summary = (await Garden.FindPlantAsync(ben.GardenerId, plant, Token))!;
            Assert.Equal((gift.Kind, gift.Found, gift.Id), (summary.Kind, summary.Found, summary.Gift));
        }

        // Letting go counts what stays, so that it can be sent again. What is gone can't be sown, given or let go.
        await TakeAsync(ada, 3);
        var seeds = new SeedSource(Founder: "annual-02");
        for (var i = 0; i < 2; i++)
        {
            Assert.True(await Gifts.LetGoAsync(ada.GardenerId, seeds, 2, Token));
            Assert.Equal(2, await InDrawerAsync(ada));
        }

        Assert.True(await Gifts.LetGoAsync(ada.GardenerId, seeds, 0, Token));
        Assert.Equal(0, await InDrawerAsync(ada));
        Assert.Equal(GivingOutcome.NotInDrawer, await GiveAsync(ada, ben, seeds));
        Assert.True(await Gifts.LetGoAsync(ada.GardenerId, new SeedSource(Find: find), 0, Token));
        Assert.False(await Gifts.LetGoAsync(ben.GardenerId, new SeedSource(Find: find), 0, Token));
        Assert.Equal(1, await database.ScalarAsync("SELECT COUNT(*) FROM dbo.wild_find WHERE public_id = @id AND was_given = 1;", ("@id", find)));
    }

    // 4C and G11.
    [Fact]
    public async Task OnlyWhoTakesSeedsCanBeGivenAny()
    {
        var (ada, ben) = (await JoinAsync("Ada"), await JoinAsync("Ben", takes: null));
        await TakeAsync(ada, 1);
        Assert.Null(await Gifts.TakesGiftsAsync(ben.GardenerId, Token));
        await RefuseAsync();
        await Gifts.SetTakesGiftsAsync(ben.GardenerId, false, Token);
        Assert.False(await Gifts.TakesGiftsAsync(ben.GardenerId, Token));
        await RefuseAsync();
        await Gifts.SetTakesGiftsAsync(ben.GardenerId, true, Token);
        Assert.Contains(await Gifts.ListTakersAsync(ada.GardenerId, Token), taker => taker == new SeedTaker(ben.GardenerId, ben.PublicId, ben.Name!));
        Assert.DoesNotContain(await Gifts.ListTakersAsync(ada.GardenerId, Token), taker => taker.Id == ada.PublicId);
        foreach (var ends in new[] { "access_ended_at = @now", "access_ended_at = NULL, leaving_since = @now" })
        {
            await database.RowsAsync($"UPDATE dbo.account SET {ends} WHERE gardener_id = @id;", ("@id", ben.GardenerId), ("@now", _clock.Now));
            await RefuseAsync();
        }

        Assert.Equal(GivingOutcome.NobodyThere, await GiveAsync(ada, ada, new SeedSource(Founder: "annual-02")));

        async Task RefuseAsync()
        {
            Assert.DoesNotContain(await Gifts.ListTakersAsync(ada.GardenerId, Token), taker => taker.Id == ben.PublicId);
            Assert.Equal(GivingOutcome.NobodyThere, await GiveAsync(ada, ben, new SeedSource(Founder: "annual-02")));
            Assert.Equal(1, await InDrawerAsync(ada));
        }
    }

    // Z7: whatever happens at the same moment, each seed is in one drawer, in the ground or gone.
    [Fact]
    public async Task ASeedIsInOneDrawerWhateverHappensAtOnce()
    {
        var people = new[] { await JoinAsync("Ada"), await JoinAsync("Ben"), await JoinAsync("Cleo") };
        foreach (var each in people)
        {
            await TakeAsync(each, 4);
        }

        var outcomes = await Task.WhenAll(Enumerable.Range(0, 36).Select(i => Task.Run(async () =>
        {
            var giver = people[i % 3];
            var to = people[(i + 1 + (i / 3 % 2)) % 3];
            var request = new Guid(i / 2 % 6, 0, 0, new byte[8]); // some come twice
            return (i % 9) switch
            {
                7 => (await Store.PlantFounderAsync(giver.GardenerId, "annual-02", i, isFromDrawer: true, cancellationToken: Token)).Outcome == PlantingOutcome.Planted ? 0 : 1,
                8 => await Gifts.LetGoAsync(giver.GardenerId, new SeedSource(Founder: "annual-02"), 1, Token) ? 0 : 1,
                _ => await Gifts.GiveAsync(giver, to.PublicId, new SeedSource(Founder: "annual-02"), 1, request, Token) == GivingOutcome.Given ? 0 : 1,
            };
        })));
        Assert.Contains(0, outcomes);

        // Of the twelve, each is somewhere once.
        var ids = string.Join(", ", people.Select(each => each.GardenerId));
        var counts = (await database.RowsAsync($"""
            SELECT
                (SELECT COUNT(*) FROM dbo.taken_seed WHERE gardener_id IN ({ids}) AND plant_id IS NULL AND gone_at IS NULL),
                (SELECT COUNT(*) FROM dbo.taken_seed WHERE gardener_id IN ({ids}) AND plant_id IS NOT NULL),
                (SELECT COUNT(*) FROM dbo.taken_seed WHERE gardener_id IN ({ids}) AND was_given = 1),
                (SELECT COUNT(*) FROM dbo.taken_seed WHERE gardener_id IN ({ids}) AND was_given = 0 AND gone_at IS NOT NULL),
                (SELECT COUNT(*) FROM dbo.given_seed AS s JOIN dbo.seed_gift AS g ON g.seed_gift_id = s.seed_gift_id WHERE g.gardener_id IN ({ids})),
                (SELECT COUNT(*) FROM dbo.notice WHERE gardener_id IN ({ids}) AND kind_code = 'seed_given');
            """))[0].Cast<int>().ToArray();
        Assert.Equal(12, counts[0] + counts[1] + counts[2] + counts[3]);
        Assert.Equal((counts[2], counts[2]), (counts[4], counts[5]));
        Assert.True(counts[2] > 2);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private GardenStore Garden => new(database.ConnectionString);

    private PlantStore Store => new(database.ConnectionString, TestDatabase.World, _clock);

    private SeedStore Seeds => new(database.ConnectionString, TestDatabase.World, SeedStoreTests.Shelf, _clock);

    private CrossStore Crosses => new(database.ConnectionString);

    private Herbarium Herbarium => new(database.ConnectionString, Garden, Store, TestDatabase.World);

    private Families Families => new(database.ConnectionString, Garden, Herbarium, TestDatabase.World, _clock);

    private GiftStore Gifts => new(database.ConnectionString, Garden, Herbarium, _clock);

    private Task<GivingOutcome> GiveAsync(Account giver, Account to, SeedSource seeds) => Gifts.GiveAsync(giver, to.PublicId, seeds, 1, Guid.NewGuid(), Token);

    private async Task<Account> JoinAsync(string name, bool? takes = true)
    {
        var id = await database.AddGardenerAsync();
        await database.RowsAsync(
            "INSERT dbo.account (gardener_id, name, password_hash, joined_at) VALUES (@id, @name, 'x', @now);", ("@id", id), ("@name", $"{name} {id}"), ("@now", _clock.Now));
        if (takes is { } choice)
        {
            await Gifts.SetTakesGiftsAsync(id, choice, Token);
        }

        return (await new AccountStore(database.ConnectionString, _clock).FindAsync(id, Token))!;
    }

    private async Task<int> InDrawerAsync(Account gardener) =>
        (int)(await database.ScalarAsync("SELECT COUNT(*) FROM dbo.taken_seed WHERE gardener_id = @id AND plant_id IS NULL AND gone_at IS NULL;", ("@id", gardener.GardenerId)))!;

    // Seeds of a season, without waiting for it. Each is of another year.
    private async Task TakeAsync(Account gardener, int count) => await database.RowsAsync("""
        INSERT dbo.taken_seed (gardener_id, founder_code, season_start, taken_at)
        SELECT @id, 'annual-02', DATEADD(YEAR, value + (SELECT COUNT(*) FROM dbo.taken_seed WHERE gardener_id = @id), '2000-03-20'), @now FROM GENERATE_SERIES(1, @count);
        """, ("@id", gardener.GardenerId), ("@now", _clock.Now), ("@count", count));

    private async Task<Guid> FindAsync(Account gardener) => (Guid)(await database.ScalarAsync("""
        INSERT dbo.genome (hash, format_version, sequence, catalogue_version) SELECT CRYPT_GEN_RANDOM(32), format_version, sequence, catalogue_version FROM dbo.genome
        WHERE genome_id = (SELECT genome_id FROM dbo.founder WHERE code = 'annual-03');
        INSERT dbo.wild_find (gardener_id, week_start, region_code, region_name, park_id, park_name, plant_number, kind_code, genome_id, found_at, brought_from) OUTPUT inserted.public_id
        VALUES (@id, '2027-05-10', '8328d5fffffffff', N'Somewhere', 'Q1', N'A park', 1, 'annual-03', SCOPE_IDENTITY(), @now, N'Eugene');
        """, ("@id", gardener.GardenerId), ("@now", _clock.Now)))!;

    // White with amber's pollen, and all three seeds of the pod in the drawer.
    private async Task<(Guid Pod, Guid White, Guid Amber)> BreedAsync(Account gardener)
    {
        var id = gardener.GardenerId;
        var amber = (await Store.PlantFounderAsync(id, "annual-03", 1, cancellationToken: Token)).PublicId!.Value;
        await LiveUntilAsync(id, LifeStage.Vegetative, amber);
        var white = (await Store.PlantFounderAsync(id, "annual-02", 1, name: "Old White", cancellationToken: Token)).PublicId!.Value;
        await LiveUntilAsync(id, LifeStage.Flowering, white, amber);
        Assert.Equal(PollinationOutcome.Pollinated, await Store.PollinateAsync(id, new FlowerChoice(white), new FlowerChoice(amber), Guid.NewGuid(), Token));
        return (await KeepAsync(id, white, pod => pod.Pollen?.Id == amber), white, amber);
    }

    // A plant with its own pollen. What its seeds are.
    private async Task<(Guid Pod, PlantKind Kind)> PollinateAsync(Account gardener, Guid plant)
    {
        var id = gardener.GardenerId;
        await LiveUntilAsync(id, LifeStage.Flowering, plant);
        await Store.PollinateAsync(id, new FlowerChoice(plant), new FlowerChoice(plant), Guid.NewGuid(), Token); // or it has done so by itself
        var pod = await KeepAsync(id, plant, pod => pod.Pollen?.Id == plant);
        return (pod, (await Seeds.ListBredAsync(id, Token)).Single(seeds => seeds.Origin.Pod == pod).Origin.Kind);
    }

    private async Task<Guid> KeepAsync(long gardener, Guid plant, Func<PlantPod, bool> which)
    {
        await LiveUntilAsync(gardener, LifeStage.Seeding, plant);
        var pod = (await Garden.ListPodsAsync(gardener, plant, Token))[plant].First(each => each.Kept.Count == 0 && which(each)).Id;
        Assert.Equal(KeepingOutcome.Kept, await Store.KeepSeedsAsync(gardener, plant, pod, [.. Enumerable.Range(1, Bred)], Token));
        return pod;
    }

    private async Task RemoveAsync(Account gardener)
    {
        var accounts = new AccountStore(database.ConnectionString, _clock);
        await accounts.LeaveAsync(gardener.GardenerId, Token);
        _clock.Now += AccountStore.LeavingTakes;
        await accounts.DeleteAsync(gardener.PublicId, Token);
        Assert.Null(await accounts.FindAsync(gardener.GardenerId, Token));
    }

    private async Task LiveUntilAsync(long gardener, LifeStage stage, params Guid[] plants)
    {
        for (var step = 0; step < 90; step++)
        {
            await Store.CareForAllAsync(gardener, CareAction.Water, Guid.NewGuid(), Token);
            await Store.CareForAllAsync(gardener, CareAction.Feed, Guid.NewGuid(), Token);
            var isThere = true;
            foreach (var plant in plants)
            {
                isThere &= (await Store.CatchUpAsync(plant, Token))!.Plant.Stage >= stage;
            }

            if (isThere)
            {
                return;
            }

            _clock.Now += TimeSpan.FromHours(12);
        }

        Assert.Fail($"They didn't get to {stage}.");
    }
}
