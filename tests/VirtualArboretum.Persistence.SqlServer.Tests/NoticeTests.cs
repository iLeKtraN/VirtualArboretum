using System.Reflection;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Tests.Genetics;
using VirtualArboretum.Tests.Shared;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>Which events become notices, for whom and in what words (ADR 0016).</summary>
public class NoticeTests(TestDatabase database)
{
    private static readonly DateTimeOffset Morning = new(2027, 3, 14, 8, 20, 0, TimeSpan.Zero);

    private readonly TestClock _clock = new(Morning);

    [Fact]
    public async Task EveryEventButAMilestoneIsToldOnce()
    {
        var (gardener, plant) = await PlantAsync();
        for (var i = 0; i < 20; i++)
        {
            _clock.Now += TimeSpan.FromDays(1);
            await Task.WhenAll(Store().CatchUpAsync(plant, Token), Store().CatchUpAsync(plant, Token));
        }

        var events = await database.RowsAsync("""
            SELECT e.plant_event_id, IIF(e.kind = 'wilted', 'wilting', e.kind), e.occurred_at
            FROM dbo.plant_event AS e JOIN dbo.plant AS p ON p.plant_id = e.plant_id
            WHERE p.public_id = @id AND e.kind <> 'milestone' ORDER BY e.plant_event_id;
            """, ("@id", plant));
        var notices = await database.RowsAsync("""
            SELECT n.plant_event_id, n.kind_code, n.occurred_at
            FROM dbo.notice AS n JOIN dbo.notice_kind AS k ON k.code = n.kind_code AND k.level_code = n.level_code
            WHERE n.gardener_id = @gardener ORDER BY n.notice_id;
            """, ("@gardener", gardener));
        Assert.Equal("died", events[^1][1]);
        Assert.Equal(events, notices);
    }

    // Rules read channel, plant's own or not, category, kind, lowest level, on or off. The plant dies of neglect.
    [Theory]
    [InlineData("needs_water wilting dying died", "all important on")]
    [InlineData("dying", "all urgent on")]
    [InlineData("", "all info off")]
    [InlineData("stage_changed", "all info off", "growth info on")]
    [InlineData("died", "growth info off", "care info off", "died info on")]
    [InlineData("needs_water stressed wilting died", "all info off", "care info on", "growth info off", "dying info off", "needs_food info off")]
    [InlineData("", "died info on", "this-plant info off")]
    [InlineData("died", "all info off", "this-plant urgent on", "this-plant:died info on", "this-plant:dying info off")]
    public async Task TheMostSpecificRuleDecides(string expected, params string[] rules)
    {
        var (gardener, plant) = await PlantAsync();
        foreach (var rule in rules)
        {
            await AddRuleAsync(gardener, plant, rule);
        }

        _clock.Now += TimeSpan.FromDays(20);
        await Store().CatchUpAsync(plant, Token);

        var told = (await database.RowsAsync("SELECT DISTINCT kind_code FROM dbo.notice WHERE gardener_id = @gardener;", ("@gardener", gardener)))
            .Select(row => (string)row[0]);
        Assert.Equal(expected.Split(' ', StringSplitOptions.RemoveEmptyEntries).Order(), told.Order());
    }

    [Fact]
    public async Task OnlyAPlantWhoseMomentHasComeIsDue()
    {
        var (_, plant) = await PlantAsync();
        var due = (DateTimeOffset)(await database.ScalarAsync("SELECT next_event_at FROM dbo.plant WHERE public_id = @id;", ("@id", plant)))!;

        _clock.Now = due.AddMilliseconds(-1);
        Assert.DoesNotContain(plant, await Store().FindDuePlantsAsync(Token));
        _clock.Now = due;
        Assert.Contains(plant, await Store().FindDuePlantsAsync(Token));
        await Store().CatchUpAsync(plant, Token);
        Assert.DoesNotContain(plant, await Store().FindDuePlantsAsync(Token));

        _clock.Now += TimeSpan.FromDays(20);
        await Store().CatchUpAsync(plant, Token);
        _clock.Now += TimeSpan.FromDays(20);
        Assert.DoesNotContain(plant, await Store().FindDuePlantsAsync(Token)); // dead
    }

    [Fact]
    public async Task TheUnreadCountIncludesWhatTheListLeavesOut()
    {
        var (gardener, plant) = await PlantAsync();
        _clock.Now += TimeSpan.FromDays(20);
        await Store().CatchUpAsync(plant, Token);

        var notices = new NoticeStore(database.ConnectionString);
        var all = await notices.ListAsync(gardener, 100, Token);
        var newest = await notices.ListAsync(gardener, 2, Token);
        Assert.Equal(all.Notices.Count, newest.Unread);
        Assert.Equal(all.Notices.Take(2), newest.Notices);
        Assert.Equal((plant, "died"), (newest.Notices[0].PlantId, newest.Notices[0].Kind));
    }

    [Fact]
    public void EveryEventHasWordsOfItsOwn()
    {
        string[] stages = ["seedling", "vegetative", "flowering", "seeding", "senescent"];
        PlantEvent[] events =
        [
            .. typeof(PlantEventKinds).GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => (string)field.GetRawConstantValue()!)
                .Where(kind => kind != PlantEventKinds.StageChanged)
                .Select(kind => new PlantEvent(Morning, kind, """{"from":"dying","to":"stressed","cause":"neglect","trait":"TCH","ceiling_cm":180}""")),
            .. stages.Select(stage => new PlantEvent(Morning, PlantEventKinds.StageChanged, $$"""{"from":"seed","to":"{{stage}}"}""")),
            new PlantEvent(Morning, PlantEventKinds.StageChanged, """{"from":"seeding","to":"vegetative"}"""),
            new PlantEvent(Morning, PlantEventKinds.Dormant, """{"reason":"winter"}"""),
            new PlantEvent(Morning, PlantEventKinds.Revived, """{"reason":"winter"}"""),
        ];

        var texts = events.Select(item => NoticeText.Create(item, "Rosa", code => $"Trait {code}")).ToList();
        Assert.Equal(PlantEventKinds.Milestone, Assert.Single(events.Zip(texts), pair => pair.Second is null).First.Kind);
        var told = texts.OfType<NoticeText>().ToList();
        Assert.Equal(NoticeText.Kinds.Where(kind => kind is not (NoticeText.BackupFailed or NoticeText.FrostComing or NoticeText.NewSeed or NoticeText.Sighting or NoticeText.GardenVisited or NoticeText.SeedGiven
            or NoticeText.GardenFollowed or NoticeText.GardenNews or NoticeText.FlowerShown or NoticeText.ParkDry)).Order(), told.Select(text => text.Kind).Distinct().Order());
        Assert.All(told, text => Assert.StartsWith("Rosa ", text.Title));
        Assert.Equal(told.Count, told.Select(text => text.Title).Distinct().Count());
        Assert.Contains(told, text => text.Body == "Trait TCH.");
        Assert.Contains(told, text => text.Body.StartsWith("There is room until it is 1.8 m tall.", StringComparison.Ordinal));
        Assert.All(told, text =>
        {
            var both = NoticeText.Together(text.Kind, [text.Title, text.Title.Replace("Rosa", "What it is", StringComparison.Ordinal)], text.Body);
            Assert.Matches("^2 plants (need|are|have) [a-z ]+$", both.Title);
            Assert.Equal("Rosa and What it is.", both.Body);
        });
        var sprouted = new PlantEvent(Morning, PlantEventKinds.StageChanged, """{"from":"seed","to":"seedling"}""");
        Assert.Equal(
            new NoticeText("stage_changed", "Rosa has come up by itself", "It grew from a seed that fell in your garden."),
            NoticeText.Create(sprouted, "Rosa", code => code, isSelfSown: true));
        Assert.Equal("A seedling has come up by itself", NoticeText.Create(sprouted, null, code => code, isSelfSown: true)!.Title);
        Assert.Equal("Your plant needs water", NoticeText.Create(new PlantEvent(Morning, PlantEventKinds.NeedsWater), null, code => code)!.Title);
        Assert.Equal(
            new NoticeText("frost_coming", "Frost is coming for Rosa", "It is expected from Monday at 3 AM. The greenhouse is safe."),
            NoticeText.Frost("Rosa", new DateTimeOffset(2027, 3, 15, 3, 0, 0, TimeSpan.FromHours(-7))));
        Assert.Equal(
            new NoticeText("frost_coming", "Frost is coming for 5 plants", "A, B, C and 2 more. It is expected."),
            NoticeText.Together("frost_coming", [.. "ABCDE".Select(name => $"Frost is coming for {name}")], "It is expected."));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private PlantStore Store() => new(database.ConnectionString, TestDatabase.World, _clock);

    private async Task<(long Gardener, Guid Plant)> PlantAsync()
    {
        var gardener = await database.AddGardenerAsync();
        return (gardener, (await Store().PlantFounderAsync(gardener, "annual-01", 0, cancellationToken: Token)).PublicId!.Value);
    }

    // "all", a category, a kind, "this-plant" or "this-plant:kind", then the lowest level and on or off.
    private async Task AddRuleAsync(long gardener, Guid plant, string rule)
    {
        var parts = rule.Split(' ');
        var isForPlant = parts[0].StartsWith("this-plant", StringComparison.Ordinal);
        var target = isForPlant ? parts[0].Split(':').ElementAtOrDefault(1) ?? "all" : parts[0];
        await database.RowsAsync("""
            INSERT dbo.notice_subscription (gardener_id, channel_code, scope_code, plant_id, category_code, kind_code, min_level_code, is_enabled)
            VALUES (@gardener, 'in_app', IIF(@is_for_plant = 1, 'plant', 'own_plants'),
                    IIF(@is_for_plant = 1, (SELECT plant_id FROM dbo.plant WHERE public_id = @plant), NULL),
                    (SELECT code FROM dbo.notice_category WHERE code = @target), (SELECT code FROM dbo.notice_kind WHERE code = @target), @level, @is_enabled);
            """, ("@gardener", gardener), ("@plant", plant), ("@is_for_plant", isForPlant), ("@target", target), ("@level", parts[1]), ("@is_enabled", parts[2] == "on"));
    }
}
