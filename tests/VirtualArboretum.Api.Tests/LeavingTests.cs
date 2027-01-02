using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Environment.World.Tests;
using VirtualArboretum.Persistence.SqlServer;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Api.Tests;

/// <summary>Leaving, and what is left of somebody afterwards: nothing (docs/spec/phase-4.md, M20 and Z11; ADR 0047, 6B, Y13 and Y14).</summary>
public sealed partial class ApiTests
{
    // Y13.
    [Fact]
    public async Task WhoLeavesHasSevenDaysToComeBack()
    {
        await ClearGuestsAsync();
        var name = await AddGuestAsync();
        var (guest, phone) = (OpenFrom("10.2.0.1"), OpenFrom("10.2.0.2"));
        await SignInAsync(guest, Password, name);
        await SignInAsync(phone, Password, name);
        await guest.PutAsJsonAsync("/api/garden/open", new { isOpen = true }, Token);
        await SignInAsync(_page, Password);
        var id = (Guid)(await GetAsync("/api/guests"))["guests"]![0]!["id"]!;

        // It asks for the password, and not of the keeper.
        Assert.Equal(HttpStatusCode.Conflict, (await ConfirmAsync("/api/account/leave")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await guest.PostAsJsonAsync("/api/account/leave", new { password = "wrong" }, Token)).StatusCode);
        var goodbye = await ReadAsync(await guest.PostAsJsonAsync("/api/account/leave", new { password = Password }, Token));
        Assert.Equal(_clock.Now.AddDays(7), (DateTimeOffset)goodbye["removedAt"]!);

        // Closed at once, and signed out everywhere.
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync("/api/garden", Token)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await phone.GetAsync("/api/garden", Token)).StatusCode);
        Assert.DoesNotContain($"{id}", (await GetAsync("/api/gardens")).ToJsonString());
        var leaving = (await GetAsync("/api/guests"))["guests"]![0]!;
        Assert.Equal((_clock.Now.AddDays(7), true, true), ((DateTimeOffset)leaving["removedAt"]!, (bool)leaving["hasLeft"]!, (bool)leaving["hasAccess"]!));
        Assert.Equal(HttpStatusCode.Conflict, (await ConfirmAsync($"/api/guests/{id}/keep")).StatusCode); // it isn't the keeper's to undo

        // A wrong password changes nothing. The right one does, on the last day too.
        _clock.Now += TimeSpan.FromDays(7) - TimeSpan.FromMinutes(1);
        await CheckLeavingAsync(_program);
        await SignInAsync(guest, "wrong", name);
        Assert.NotNull((await GetAsync("/api/guests"))["guests"]![0]!["removedAt"]);
        Assert.Equal(HttpStatusCode.NoContent, (await SignInAsync(guest, Password, name)).StatusCode);
        Assert.Null((await GetAsync("/api/guests"))["guests"]![0]!["removedAt"]);
        Assert.False((bool)(await ReadAsync(await guest.GetAsync("/api/garden/open", Token)))["isOpen"]!);

        // Ending their access doesn't stop it, nor does giving it back.
        await guest.PostAsJsonAsync("/api/account/leave", new { password = Password }, Token);
        _clock.Now += TimeSpan.FromHours(1);
        await ConfirmAsync($"/api/guests/{id}/end-access");
        Assert.True((bool)(await GetAsync("/api/guests"))["guests"]![0]!["hasLeft"]!);
        await ConfirmAsync($"/api/guests/{id}/give-access");
        Assert.NotNull((await GetAsync("/api/guests"))["guests"]![0]!["removedAt"]);

        // Too late, even if it hasn't happened yet.
        _clock.Now += TimeSpan.FromDays(7);
        Assert.Equal(HttpStatusCode.Forbidden, (await SignInAsync(guest, Password, name)).StatusCode);
        await CheckLeavingAsync(_program);
        Assert.Empty((await GetAsync("/api/guests"))["guests"]!.AsArray());
        Assert.Null(await _program.Services.GetRequiredService<AccountStore>().FindByNameAsync(name, Token));
    }

    // Y14.
    [Fact]
    public async Task TheKeeperCanRemoveAGuestWhoseAccessHasEnded()
    {
        await ClearGuestsAsync();
        var name = await AddGuestAsync();
        await SignInAsync(_page, Password);
        await _page.PutAsJsonAsync("/api/account/name", new { name = $"Ada {_gardener}" }, Token);
        var id = (Guid)(await GetAsync("/api/guests"))["guests"]![0]!["id"]!;
        var accounts = _program.Services.GetRequiredService<AccountStore>();
        Assert.Equal(HttpStatusCode.Conflict, (await ConfirmAsync($"/api/guests/{id}/remove")).StatusCode);
        await accounts.EndAccessAsync(id, Token);
        var removal = await PostAsync($"/api/guests/{id}/remove", new { password = Password });
        Assert.Equal(_clock.Now.AddDays(7), (DateTimeOffset)removal["removedAt"]!);
        ContractSamples.Check("leaving",
            ("removal", "Removal", "What leaving, and removing a guest, answer.", removal),
            ("guests", "Guests", "A guest whom the keeper removes.", JsonNode.Parse((await GetAsync("/api/guests")).ToJsonString().Replace(name, "Zoë", StringComparison.Ordinal))!));

        // Asking again doesn't start anew. It can be undone, with and without giving access back.
        _clock.Now += TimeSpan.FromDays(1);
        Assert.Equal((RemovalOutcome.Done, _clock.Now.AddDays(6)), await accounts.RemoveAsync(id, Token));
        Assert.Equal(HttpStatusCode.NoContent, (await _page.PostAsync($"/api/guests/{id}/keep", null, Token)).StatusCode);
        Assert.Equal((null, false), await StateAsync());
        await accounts.RemoveAsync(id, Token);
        Assert.Equal(ReturnOutcome.HasAccess, await accounts.GiveAccessBackAsync(id, Token));
        Assert.Equal((null, true), await StateAsync());

        // Nothing is undone once it is due.
        await accounts.EndAccessAsync(id, Token);
        await accounts.RemoveAsync(id, Token);
        _clock.Now += TimeSpan.FromDays(7);
        Assert.Equal(RemovalOutcome.NoSuchGuest, await accounts.KeepAsync(id, Token));
        Assert.Equal(ReturnOutcome.NoSuchGuest, await accounts.GiveAccessBackAsync(id, Token));
        await CheckLeavingAsync(_program);
        Assert.Null(await accounts.FindByNameAsync(name, Token));

        // The keeper's own garden can't be removed in any way.
        var keeper = await PublicIdAsync(_gardener);
        Assert.Equal(HttpStatusCode.NotFound, (await ConfirmAsync($"/api/guests/{keeper}/remove")).StatusCode);
        Assert.Null(await accounts.LeaveAsync(_gardener, Token));
        Assert.Equal(51071, await FailAsync("EXEC dbo.remove_gardener @id, @now;", ("@id", keeper), ("@now", _clock.Now)));
        Assert.Equal(547, await FailAsync("UPDATE dbo.account SET leaving_since = @now WHERE public_id = @id;", ("@id", keeper), ("@now", _clock.Now)));

        async Task<(DateTimeOffset? RemovedAt, bool HasAccess)> StateAsync()
        {
            var account = (await accounts.FindByNameAsync(name, Token))!;
            return (account.RemovedAt, account.HasAccess);
        }
    }

    // Z11. The whole database is as if they had never been there. A new table has to be filled here, or this fails.
    [Fact]
    public async Task NothingIsLeftOfWhoLeaves()
    {
        await ClearGuestsAsync();
        var place = (Hexagon.Parse("8428d53ffffffff"), Places.Seattle.Climate); // where nobody else lives
        var keeper = await OpenSomeGardenAsync();
        await SetPlaceAsync(_page, NearSeattle);
        await PlantAsync("annual-01", 1, Spot.Outdoors);
        await PlantAsync("annual-01", 1, Spot.Greenhouse);
        for (var day = 0; day < 4; day++)
        {
            _clock.Now += TimeSpan.FromDays(1);
            await PostAsync("/api/garden/care", new { action = "water", requestId = Guid.NewGuid() });
        }

        await _program.Services.GetRequiredService<PlantStore>().TurnDaysAsync(_gardener, Token);

        // A living park stays when its last gardener leaves, and that somebody watered it, without who it was.
        await database.RowsAsync("""
            INSERT dbo.gardener (display_name) VALUES (N'A park');
            INSERT dbo.park (region_code, region_name, gardener_id, begun_at) VALUES ('8312d2fffffffff', N'x', SCOPE_IDENTITY(), @now);
            """, ("@now", _clock.Now));
        var nobody = await ReadAllAsync();

        // Two guests in one place. Ada has one of everything.
        var (neighbour, neighbourId) = await VisitorAsync();
        await SetPlaceAsync(neighbour, place);
        var theirs = (string)(await ReadAsync(await neighbour.PostAsJsonAsync("/api/garden", new { seed = "annual-01", name = "Neighbour's", spot = "outdoors" }, Token)))["plant"]!["id"]!;
        var (ada, adaId) = await VisitorAsync();
        await SetPlaceAsync(ada, place);
        var gardener = (long)(await database.ScalarAsync("SELECT gardener_id FROM dbo.account WHERE public_id = @id;", ("@id", adaId)))!;
        await VisitAsync(ada, keeper);
        await VisitAsync(neighbour, keeper);
        await FillAsync(ada, gardener);
        await neighbour.GetAsync("/api/garden", Token);
        var full = await ReadAllAsync();
        var reference = (await database.RowsAsync("SELECT OBJECT_NAME(object_id) FROM sys.columns WHERE name = 'sort_order' OR OBJECT_NAME(object_id) LIKE 'catalogue_%' OR OBJECT_NAME(object_id) = 'schema_version';"))
            .Select(row => (string)row[0]).ToHashSet();
        Assert.DoesNotContain(full.Keys, table => !table.StartsWith("park", StringComparison.Ordinal) && table != "wild_child" && !reference.Contains(table) && full[table] == nobody[table]);
        var neighbours = await LookAsync();

        // Only what belongs to somebody who leaves can go, and only this way.
        await database.RowsAsync("UPDATE dbo.garden_door SET opened_at = NULL WHERE gardener_id = @id;", ("@id", gardener));
        Assert.Equal(51072, await FailAsync("EXEC dbo.remove_gardener @id, @now;", ("@id", adaId), ("@now", _clock.Now)));
        foreach (var table in new[] { "genome", "plant_sport", "care_event", "plant_event", "plant_guess", "pollination", "plant_day", "zone_climate", "weather_hour", "plant_spot" })
        {
            Assert.InRange(await FailAsync($"EXEC sp_set_session_context 'removed_gardener', @id; DELETE dbo.[{table}];", ("@id", gardener)), 51000, 51063);
        }

        await _program.Services.GetRequiredService<AccountStore>().LeaveAsync(gardener, Token);
        foreach (var table in new[] { "care_event", "plant_event", "plant_day", "zone_climate", "weather_hour", "plant_spot" }) // others have some too
        {
            Assert.True(await RefusesAsync(table), table);
        }

        Assert.Equal(51003, await FailAsync("EXEC sp_set_session_context 'removed_gardener', @id; UPDATE e SET detail = NULL FROM dbo.plant_event AS e JOIN dbo.plant AS p ON p.plant_id = e.plant_id WHERE p.gardener_id = @id;", ("@id", gardener)));

        // The login that the API has on its host may do it (deploy/login.sh).
        await database.RowsAsync("""
            CREATE USER api_like WITHOUT LOGIN;
            ALTER ROLE db_datareader ADD MEMBER api_like;
            ALTER ROLE db_datawriter ADD MEMBER api_like;
            GRANT EXECUTE ON dbo.remove_gardener TO api_like;
            """);
        await database.RowsAsync("EXECUTE AS USER = 'api_like'; EXEC dbo.remove_gardener @id, @now; REVERT;", ("@id", adaId), ("@now", _clock.Now.AddDays(7)));

        // The neighbour has everything still, and the weather of the place.
        Assert.Equal(neighbours, await LookAsync());
        var after = await ReadAllAsync();
        Assert.Equal(full["weather_hour"], after["weather_hour"]);
        Assert.Equal(full["zone_climate"], after["zone_climate"]);
        Assert.Equal(0, (int)(await database.ScalarAsync("SELECT COUNT(*) FROM dbo.notice WHERE dedupe_key LIKE CONCAT('%', @id, '%') OR title LIKE CONCAT('%Guest ', @gardener, ' %');", ("@id", adaId), ("@gardener", gardener)))!);
        Assert.Equal(1, (int)(await database.ScalarAsync("SELECT COUNT(*) FROM dbo.notice WHERE gardener_id = @id AND kind_code = 'garden_visited';", ("@id", _gardener)))!);

        // And once they have left too, it is as before both.
        var second = (long)(await database.ScalarAsync("SELECT gardener_id FROM dbo.account WHERE public_id = @id;", ("@id", neighbourId)))!;
        await _program.Services.GetRequiredService<AccountStore>().LeaveAsync(second, Token);
        _clock.Now += TimeSpan.FromDays(7);
        await CheckLeavingAsync(_program);
        Assert.Equal(1, (int)(await database.ScalarAsync("DELETE dbo.park_watering WHERE region_code = '8312d2fffffffff' AND gardener_id IS NULL; SELECT @@ROWCOUNT;"))!);
        Assert.Equal(1, (int)(await database.ScalarAsync("DELETE dbo.park_care WHERE region_zone_code = '8212d7fffffffff' AND gardener_id IS NULL; SELECT @@ROWCOUNT;"))!);
        Assert.Equal(1, (int)(await database.ScalarAsync("DELETE dbo.zone_cross WHERE found_in = '8312d2fffffffff' AND finder_id IS NULL AND name = N'Hers'; SELECT @@ROWCOUNT;"))!);
        Assert.Equal(nobody, await ReadAllAsync());

        async Task<bool> RefusesAsync(string table) =>
            (await Record.ExceptionAsync(() => database.RowsAsync($"EXEC sp_set_session_context 'removed_gardener', @id; DELETE dbo.[{table}];", ("@id", gardener)))) is SqlException { Number: >= 51000 and <= 51063 };

        async Task<string> LookAsync()
        {
            var text = new List<string>();
            foreach (var path in new[] { "garden", $"plants/{theirs}", $"plants/{theirs}/replay", "herbarium", "seeds", "notices", "place" })
            {
                text.Add((await ReadAsync(await neighbour.GetAsync($"/api/{path}", Token))).ToJsonString());
            }

            return string.Join('\n', text);
        }
    }

    // 6B: a restored backup brings a removed garden back, and it goes again before anybody is served.
    [Fact]
    public async Task ARemovedGardenDoesNotComeBackWithABackup()
    {
        await ClearGuestsAsync();
        var folder = Directory.CreateTempSubdirectory("arboretum-removed");
        try
        {
            await using var host = StartWith(folder.FullName);
            var accounts = host.Services.GetRequiredService<AccountStore>();
            var (ben, cleo) = (await PublicIdAsync(await JoinAsync("Ben")), await PublicIdAsync(await JoinAsync("Cleo")));
            await accounts.LeaveAsync((await accounts.FindByNameAsync($"Ben {_gardener}", Token))!.GardenerId, Token);
            _clock.Now += TimeSpan.FromDays(7);

            // Nothing is removed that can't be remembered.
            var file = Path.Combine(folder.FullName, "removed-gardens.txt");
            Directory.CreateDirectory(file);
            await CheckLeavingAsync(host);
            Assert.Equal(1, await CountAsync(ben));
            Directory.Delete(file);
            await CheckLeavingAsync(host);
            Assert.Equal(0, await CountAsync(ben));
            Assert.Equal([$"{ben}"], (await File.ReadAllLinesAsync(file, Token)).Where(line => line.Length > 0));

            // As after a restore. Somebody else who now has the same number in the database isn't meant.
            await database.RowsAsync("UPDATE dbo.account SET public_id = @ben WHERE gardener_id = @id;", ("@ben", ben), ("@id", await JoinAsync("Ben")));
            await using var restarted = StartWith(folder.FullName);
            _ = restarted.Services;
            Assert.Equal((0, 1), (await CountAsync(ben), await CountAsync(cleo)));
        }
        finally
        {
            folder.Delete(recursive: true);
        }

        WebApplicationFactory<Program> StartWith(string path) => Start(PasswordHash).WithWebHostBuilder(host => host.UseSetting("Host:RemovedFolder", path));

        async Task<long> JoinAsync(string name)
        {
            var gardener = long.Parse((await AddGuestAsync()).Split(' ')[1], System.Globalization.CultureInfo.InvariantCulture);
            await database.RowsAsync("UPDATE dbo.account SET name = @name WHERE gardener_id = @id;", ("@name", $"{name} {_gardener}"), ("@id", gardener));
            return gardener;
        }

        async Task<int> CountAsync(Guid id) => (int)(await database.ScalarAsync("SELECT COUNT(*) FROM dbo.account WHERE public_id = @id;", ("@id", id)))!;
    }

    private static Task CheckLeavingAsync(WebApplicationFactory<Program> program) => program.Services.GetRequiredService<LeavingWatch>().CheckAsync(Token);

    private async Task<int> FailAsync(string sql, params (string Name, object Value)[] parameters) =>
        (await Assert.ThrowsAsync<SqlException>(() => database.RowsAsync(sql, parameters))).Number;

    // One of everything that a gardener can have.
    private async Task FillAsync(HttpClient page, long gardener)
    {
        var (plants, seeds) = (_program.Services.GetRequiredService<PlantStore>(), _program.Services.GetRequiredService<SeedStore>());
        await page.PostAsJsonAsync("/api/push/devices", new { subscription = _pushService.Subscription }, Token);
        object[] rules = [new { channel = "web_push", category = (string?)null, kind = (string?)null, minLevel = "info", isEnabled = true }];
        Assert.Equal(HttpStatusCode.NoContent, (await page.PutAsJsonAsync("/api/notices/settings", new { rules }, Token)).StatusCode);
        await page.PutAsJsonAsync("/api/garden/open", new { isOpen = true }, Token);
        await seeds.TakeAsync(gardener, (await seeds.ListAsync(gardener, Token)).First(seed => seed is { Season: not null, IsOnShelf: true }).Code, Token);
        var outdoors = (await plants.PlantFounderAsync(gardener, "annual-01", 3, spot: Spot.Outdoors, cancellationToken: Token)).PublicId!.Value;
        await page.PutAsJsonAsync($"/api/plants/{outdoors}/notes/{Guid.NewGuid()}", new { text = "A note" }, Token);
        await page.PostAsJsonAsync($"/api/plants/{outdoors}/guesses", new { kind = "days_lived", number = 24 }, Token);
        await plants.PlantFounderAsync(gardener, "annual-01", BranchedSeed, cancellationToken: Token);
        var amber = (await plants.PlantFounderAsync(gardener, "annual-03", 1, cancellationToken: Token)).PublicId!.Value;
        await LiveUntilAsync(garden => (string)Find(garden, amber)["stage"]! == "vegetative");
        var white = (await plants.PlantFounderAsync(gardener, "annual-02", 101, cancellationToken: Token)).PublicId!.Value;
        await LiveUntilAsync(garden => new[] { white, amber }.All(id => (bool)Find(garden, id)["openFlowers"]!["plant"]!));
        var pollinated = await ReadAsync(await page.PostAsJsonAsync($"/api/garden/{white}/pollen", new { from = amber, requestId = Guid.NewGuid() }, Token));
        var pod = (string)pollinated["plant"]!["pods"]!.AsArray()[^1]!["id"]!;
        await LiveUntilAsync(garden => (bool)Find(garden, white)["pods"]!.AsArray().Single(each => (string)each!["id"]! == pod)!["isRipe"]!);
        Assert.Equal(HttpStatusCode.OK, (await page.PostAsJsonAsync($"/api/garden/{white}/pods/{pod}/seeds", new { seeds = new[] { 1, 2 } }, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await page.PostAsJsonAsync("/api/garden", new { pod, name = "Child" }, Token)).StatusCode);

        // What takes too long to come about by itself.
        await database.RowsAsync("""
            INSERT dbo.ground_seed (pollination_id, seed_number, gardener_id, fell_at) SELECT pollination_id, 3, @id, @now FROM dbo.pollination WHERE public_id = @pod;
            INSERT dbo.variety (gardener_id, name, looks, named_at) VALUES (@id, N'A line', '{}', @now);
            UPDATE dbo.plant SET variety_id = SCOPE_IDENTITY() WHERE public_id = @white;
            INSERT dbo.sighting_note (gardener_id, region_code, week_start, sighting_code, name, region_name, park_name, body, noted_at)
            VALUES (@id, '8328d5fffffffff', '2027-03-01', 'meadow', N'x', N'x', N'x', N'Seen', @now);
            INSERT dbo.gardener_email (gardener_id, address) VALUES (@id, N'ada@example.com');
            INSERT dbo.invitation (secret_hash, gardener_id, created_at, expires_at) VALUES (CRYPT_GEN_RANDOM(32), @id, @now, DATEADD(DAY, 7, @now));
            INSERT dbo.genome (hash, format_version, sequence, catalogue_version) SELECT CRYPT_GEN_RANDOM(32), format_version, sequence, catalogue_version FROM dbo.genome AS g
            WHERE g.genome_id = (SELECT genome_id FROM dbo.founder WHERE code = 'annual-01');
            INSERT dbo.wild_find (gardener_id, week_start, region_code, region_name, plant_number, kind_code, genome_id, found_at)
            VALUES (@id, '2027-03-01', '8328d5fffffffff', N'x', 1, 'annual-01', SCOPE_IDENTITY(), @now);
            """, ("@id", gardener), ("@now", _clock.Now), ("@pod", Guid.Parse(pod)), ("@white", white));
        await database.RowsAsync("""
            INSERT dbo.seed_gift (gardener_id, giver_id, client_request_id, given_at, source_code, kind_code, generation, is_pollen_unknown)
            VALUES (@id, NULL, NEWID(), @now, 'shelf', 'annual-01', 0, 0);
            INSERT dbo.given_seed (seed_gift_id, seed_number, genome_id)
            SELECT SCOPE_IDENTITY(), 1, genome_id FROM dbo.founder WHERE code = 'annual-01';
            INSERT dbo.park_watering (region_code, bed_number, gardener_id, watered_at, client_request_id) VALUES ('8312d2fffffffff', 1, @id, @now, NEWID());
            INSERT dbo.park_care (region_zone_code, week_start, gardener_id) VALUES ('8212d7fffffffff', '2027-03-01', @id);
            INSERT dbo.zone_cross (region_zone_code, lower_parent, higher_parent, made_up_name, name, identified_at, found_in, finder_id)
            VALUES ('8212d7fffffffff', 'annual-01', 'annual-02', N'x', N'Hers', @now, '8312d2fffffffff', @id);
            INSERT dbo.park_stay (gardener_id, region_code, until) VALUES (@id, '8312d2fffffffff', @now);
            INSERT dbo.seen_kind (gardener_id, kind_code) VALUES (@id, 'annual-01');
            INSERT dbo.outside_pollen (pollination_id, kind_code, genome, catalogue_version, region_code, region_name, week_start, plant_number)
            SELECT pollination_id, 'annual-01', N'x', 1, '8328d5fffffffff', N'x', '2027-03-01', 1 FROM dbo.pollination WHERE public_id = @pod;
            INSERT dbo.shown_flower (plant_id, shown_at, looks) SELECT plant_id, @now, '{}' FROM dbo.plant WHERE public_id = @white;
            INSERT dbo.garden_follow (follower_id, owner_id, since, flowers_until, varieties_until) VALUES (@id, @keeper, @now, @now, @now), (@keeper, @id, @now, @now, @now);
            """, ("@id", gardener), ("@now", _clock.Now), ("@pod", Guid.Parse(pod)), ("@white", white), ("@keeper", _gardener));
        await plants.TurnDaysAsync(gardener, Token);

        static JsonNode Find(JsonNode garden, Guid plant) => garden["plants"]!.AsArray().Single(each => (Guid)each!["id"]! == plant)!;

        async Task LiveUntilAsync(Func<JsonNode, bool> isSo)
        {
            while (!isSo(await ReadAsync(await page.GetAsync("/api/garden", Token))))
            {
                Assert.True(_clock.Now < Morning.AddDays(60));
                _clock.Now += TimeSpan.FromHours(12);
                await page.PostAsJsonAsync("/api/garden/care", new { action = "water", requestId = Guid.NewGuid() }, Token);
                await page.PostAsJsonAsync("/api/garden/care", new { action = "feed", requestId = Guid.NewGuid() }, Token);
            }
        }
    }
}
