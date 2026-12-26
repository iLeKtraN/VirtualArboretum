using System.Threading.Channels;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Tests.Shared;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>What is queued for a gardener's devices, and what becomes of it (ADR 0016, Decision 5).</summary>
public class PushTests(TestDatabase database)
{
    private static readonly DateTimeOffset Morning = new(2027, 3, 14, 8, 20, 0, TimeSpan.Zero);

    private readonly TestClock _clock = new(Morning);
    private readonly Channel<long> _announced = Channel.CreateUnbounded<long>();

    [Fact]
    public async Task NewsFoundLateIsOnlySentIfItStillHolds()
    {
        var (gardener, plant) = await PlantAsync();
        await AddDeviceAsync(gardener);
        await AddDeviceAsync(gardener);
        _clock.Now += TimeSpan.FromDays(20);
        await Store().CatchUpAsync(plant, Token);

        // It needed water, wilted and was dying before it died. The list tells all of it, the two devices only the end.
        Assert.Equal(["died", "died"], await KindsAsync(gardener, "pending"));
        Assert.True((await new NoticeStore(database.ConnectionString).ListAsync(gardener, 100, Token)).Notices.Count > 5);
        Assert.Equal(await Push().FindDueAsync(Token), await Push().FindDueAsync(Token));
        Assert.Equal(2, _announced.Reader.Count);
    }

    [Fact]
    public async Task CareCallsOffWhatItAnswers()
    {
        var (gardener, plant) = await PlantAsync();
        await AddDeviceAsync(gardener);
        await UntilAsync(plant, PlantEventKinds.NeedsWater);
        Assert.Equal(["needs_water"], await KindsAsync(gardener, "pending"));

        await Store().RecordCareAsync(plant, CareAction.Water, Guid.NewGuid(), Token);
        Assert.Empty(await KindsAsync(gardener, "pending"));
        Assert.Equal(["needs_water"], await KindsAsync(gardener, "cancelled"));
        Assert.Null(await Push().TakeAsync(await _announced.Reader.ReadAsync(Token), Token));
    }

    [Fact]
    public async Task EachChannelHasItsOwnRules()
    {
        var (gardener, plant) = await PlantAsync();
        var notices = new NoticeStore(database.ConnectionString, hasPush: true);
        await notices.SaveRulesAsync(gardener, [new NoticeRule("in_app", null, null, "info", false), new NoticeRule("web_push", null, "stage_changed", "info", true)], Token);

        // Without a device there is nobody to tell.
        await UntilAsync(plant, PlantEventKinds.StageChanged);
        Assert.Equal(0, await database.ScalarAsync("SELECT COUNT(*) FROM dbo.notice WHERE gardener_id = @gardener;", ("@gardener", gardener)));

        await AddDeviceAsync(gardener);
        await UntilAsync(plant, PlantEventKinds.StageChanged);
        Assert.Contains("stage_changed", await KindsAsync(gardener, "pending"));
        Assert.Empty((await notices.ListAsync(gardener, 100, Token)).Notices);
    }

    [Fact]
    public async Task ADeliveryIsTakenOnceAndPutOffFurtherEachTime()
    {
        var delivery = await QueueAsync();
        var taken = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Push().TakeAsync(delivery, Token)));
        Assert.Equal(1, Assert.Single(taken, item => item is not null)!.Attempt);

        foreach (var (wait, attempt) in new[] { (1, 2), (5, 3), (30, 4), (120, 5) })
        {
            _clock.Now += TimeSpan.FromMinutes(wait) - TimeSpan.FromSeconds(1);
            Assert.Null(await Push().TakeAsync(delivery, Token));
            _clock.Now += TimeSpan.FromSeconds(1);
            Assert.Equal(attempt, (await Push().TakeAsync(delivery, Token))!.Attempt);
        }
    }

    [Theory]
    [InlineData("UPDATE dbo.notice SET read_at = TODATETIMEOFFSET(SYSUTCDATETIME(), 0) WHERE gardener_id = @gardener;")]
    [InlineData("UPDATE dbo.notice SET dismissed_at = TODATETIMEOFFSET(SYSUTCDATETIME(), 0) WHERE gardener_id = @gardener;")]
    [InlineData("UPDATE dbo.push_subscription SET revoked_at = TODATETIMEOFFSET(SYSUTCDATETIME(), 0) WHERE gardener_id = @gardener;")]
    [InlineData(null)] // only time passes
    public async Task WhatHasBecomePointlessIsCalledOff(string? change)
    {
        var delivery = await QueueAsync();
        var gardener = (long)(await database.ScalarAsync(
            "SELECT n.gardener_id FROM dbo.notice AS n JOIN dbo.notice_delivery AS d ON d.notice_id = n.notice_id WHERE d.notice_delivery_id = @id;", ("@id", delivery)))!;
        Assert.Contains(delivery, await Push().FindDueAsync(Token));

        if (change is null)
        {
            _clock.Now += TimeSpan.FromDays(1.1);
        }
        else
        {
            await database.RowsAsync(change, ("@gardener", gardener));
            Assert.Null(await Push().TakeAsync(delivery, Token));
        }

        Assert.DoesNotContain(delivery, await Push().FindDueAsync(Token));
        Assert.Single(await KindsAsync(gardener, "cancelled"));
    }

    // C3. The last one is unnamed, so it goes by its kind.
    [Fact]
    public async Task TheSameNewsOfSeveralPlantsIsOneMessage()
    {
        var gardener = await database.AddGardenerAsync();
        await AddDeviceAsync(gardener);
        await AddDeviceAsync(gardener);
        var plants = new List<Guid>();
        foreach (var name in new[] { "Fern", "Who is it", "Moss", null })
        {
            plants.Add((await Store().PlantFounderAsync(gardener, "annual-01", 0, name, cancellationToken: Token)).PublicId!.Value);
        }

        _clock.Now += TimeSpan.FromDays(3);
        await Task.WhenAll(plants.Select(plant => Store().CatchUpAsync(plant, Token)));

        var messages = new List<PushDelivery>();
        while (_announced.Reader.TryRead(out var delivery))
        {
            if (await Push().TakeAsync(delivery, Token) is { } message)
            {
                messages.Add(message);
                await Push().MarkSentAsync(message, Token);
            }
        }

        // Each device hears it once. The list names each plant, and also says that it has sprouted and grows.
        Assert.Equal(["4 plants need water", "4 plants need water"], messages.Select(message => message.Title));
        Assert.All(messages, message => Assert.Equal(4, message.Ids.Count));
        Assert.All(messages, message => Assert.EndsWith(" and 1 more.", message.Body, StringComparison.Ordinal));
        Assert.All(messages, message => Assert.InRange(new[] { "Fern", "Who is it", "Moss" }.Count(message.Body.Contains), 2, 3)); // whoever was first
        Assert.Empty(await KindsAsync(gardener, "pending"));
        Assert.Equal(12, (await new NoticeStore(database.ConnectionString).ListAsync(gardener, 100, Token)).Notices.Count);
    }

    [Fact]
    public async Task ADeviceIsKnownByItsEndpoint()
    {
        var gardener = await database.AddGardenerAsync();
        var address = new PushAddress($"https://push.example/{Guid.NewGuid()}", "key", "secret");
        var ids = await Task.WhenAll(Enumerable.Range(0, 5).Select(i => Push().SaveDeviceAsync(gardener, address, $"Phone {i}", Token)));
        var id = Assert.Single(ids.Distinct());
        Assert.Equal(id, Assert.Single(await Push().ListDevicesAsync(gardener, Token)).Id);

        Assert.False(await Push().RemoveDeviceAsync(await database.AddGardenerAsync(), id, Token)); // someone else's
        Assert.True(await Push().RemoveDeviceAsync(gardener, id, Token));
        Assert.Empty(await Push().ListDevicesAsync(gardener, Token));
        Assert.Equal(id, await Push().SaveDeviceAsync(gardener, address, null, Token));
        Assert.Null(Assert.Single(await Push().ListDevicesAsync(gardener, Token)).Label);
    }

    [Fact]
    public async Task ManyPlantsAndTheSenderDoNotGetInEachOthersWay()
    {
        await Task.WhenAll(Enumerable.Range(0, 6).Select(async _ =>
        {
            var (gardener, plant) = await PlantAsync();
            await AddDeviceAsync(gardener);
            var clock = new TestClock(Morning);
            var store = new PlantStore(database.ConnectionString, TestDatabase.World, clock, _announced.Writer);
            for (var i = 0; i < 12; i++)
            {
                clock.Now += TimeSpan.FromDays(2.5);
                await store.RecordCareAsync(plant, CareAction.Water, Guid.NewGuid(), Token);
                foreach (var delivery in await new PushStore(database.ConnectionString, clock).FindDueAsync(Token))
                {
                    await new PushStore(database.ConnectionString, clock).TakeAsync(delivery, Token);
                }
            }
        }));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private PlantStore Store() => new(database.ConnectionString, TestDatabase.World, _clock, _announced.Writer);

    private PushStore Push() => new(database.ConnectionString, _clock);

    private async Task<(long Gardener, Guid Plant)> PlantAsync()
    {
        var gardener = await database.AddGardenerAsync();
        return (gardener, (await Store().PlantFounderAsync(gardener, "annual-01", 0, cancellationToken: Token)).PublicId!.Value);
    }

    private Task<long> AddDeviceAsync(long gardener) =>
        Push().SaveDeviceAsync(gardener, new PushAddress($"https://push.example/{Guid.NewGuid()}", "key", "secret"), "Phone", Token);

    // One notice waiting for one device.
    private async Task<long> QueueAsync()
    {
        var (gardener, plant) = await PlantAsync();
        await AddDeviceAsync(gardener);
        await UntilAsync(plant, PlantEventKinds.NeedsWater);
        return await _announced.Reader.ReadAsync(Token);
    }

    private async Task UntilAsync(Guid plant, string kind)
    {
        do
        {
            _clock.Now += TimeSpan.FromHours(1);
        }
        while ((await Store().CatchUpAsync(plant, Token))!.NewEvents.All(item => item.Kind != kind));
    }

    private async Task<List<string>> KindsAsync(long gardener, string status) => (await database.RowsAsync("""
        SELECT n.kind_code FROM dbo.notice_delivery AS d JOIN dbo.notice AS n ON n.notice_id = d.notice_id
        WHERE n.gardener_id = @gardener AND d.status_code = @status ORDER BY d.notice_delivery_id;
        """, ("@gardener", gardener), ("@status", status))).ConvertAll(row => (string)row[0]);
}
