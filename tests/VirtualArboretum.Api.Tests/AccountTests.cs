using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Environment.World.Tests;
using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api.Tests;

/// <summary>Several gardeners: joining, names, the keeper's page for guests, and that nobody reaches another's garden (ADR 0047).</summary>
public sealed partial class ApiTests
{
    [Fact]
    public async Task AGuestJoinsWithALinkThatWorksOnce()
    {
        await SignInAsync(_page, Password);
        await ClearGuestsAsync();
        Assert.Equal((null, true), ReadAccount(await GetAsync("/api/account"))); // the keeper has yet to choose a name
        var keeper = $"Ada {_gardener}";
        Assert.Equal(HttpStatusCode.BadRequest, await RenameAsync(_page, "A"));
        Assert.Equal(HttpStatusCode.BadRequest, await RenameAsync(_page, "two\nlines"));
        Assert.Equal(HttpStatusCode.NoContent, await RenameAsync(_page, $" {keeper} "));

        Assert.Equal(HttpStatusCode.Forbidden, (await _page.PostAsJsonAsync("/api/guests/invitations", new { password = "wrong" }, Token)).StatusCode);
        var invitation = await PostAsync("/api/guests/invitations", new { password = Password });
        var secret = (string)invitation["secret"]!;
        Assert.Equal(_clock.Now.AddDays(7), (DateTimeOffset)invitation["expiresAt"]!);
        Assert.Equal(1, (int)(await database.ScalarAsync("SELECT COUNT(*) FROM dbo.invitation;"))!);
        Assert.DoesNotContain(secret, (await GetAsync("/api/guests")).ToJsonString()); // told once

        var guest = OpenFrom("10.0.0.1");
        var purpose = await ReadAsync(await guest.PostAsJsonAsync("/api/invitation", new { secret }, Token));
        Assert.Null(purpose["name"]);
        ContractSamples.Check("account",
            ("account", "Account", "The keeper of the arboretum.", Anonymous(await GetAsync("/api/account"))),
            ("linkToJoin", "LinkPurpose", "What a link for a new guest is for.", purpose));

        // The name is taken, in capitals or not, and the link still works.
        var name = $"Zoë {_gardener}";
        Assert.Equal(HttpStatusCode.Conflict, await JoinAsync(guest, secret, keeper.ToUpperInvariant(), "a guest's password"));
        Assert.Equal(HttpStatusCode.BadRequest, await JoinAsync(guest, secret, name, "short"));
        Assert.Equal(HttpStatusCode.NoContent, await JoinAsync(guest, secret, name, "a guest's password"));
        Assert.Equal(HttpStatusCode.NotFound, await JoinAsync(OpenFrom("10.0.0.2"), secret, "Somebody", "a guest's password"));

        // An empty garden of their own, and no page for guests.
        Assert.Equal((name, false), ReadAccount(await ReadAsync(await guest.GetAsync("/api/account", Token))));
        Assert.Empty((await ReadAsync(await guest.GetAsync("/api/garden", Token)))["plants"]!.AsArray());
        Assert.Equal(HttpStatusCode.Forbidden, (await guest.GetAsync("/api/guests", Token)).StatusCode);

        // By name on another device, and the answer doesn't say what was wrong.
        var phone = OpenFrom("10.0.0.3");
        Assert.Equal(await RefusalAsync(name, "wrong"), await RefusalAsync("Nobody at all", "a guest's password"));
        Assert.Equal(HttpStatusCode.NoContent, (await SignInAsync(phone, "a guest's password", name.ToUpperInvariant())).StatusCode);

        // A lost password: the newest link counts, and every device is signed out.
        var id = (string)Assert.Single((await GetAsync("/api/guests"))["guests"]!.AsArray())!["id"]!;
        var replaced = (string)(await PostAsync($"/api/guests/{id}/new-password", new { password = Password }))["secret"]!;
        _ = await PostAsync("/api/guests/invitations", new { password = Password });
        var lost = (string)(await ReadAsync(await ConfirmAsync($"/api/guests/{id}/new-password")))["secret"]!;
        ContractSamples.Check("guests", ("guests", "Guests", "A guest with a link for a new password, and a link for somebody new.", Anonymous(await GetAsync("/api/guests"))));
        Assert.Equal(HttpStatusCode.NotFound, await JoinAsync(OpenFrom("10.0.0.4"), replaced, null, "a new password"));
        Assert.Equal(name, (string)(await ReadAsync(await OpenFrom("10.0.0.4").PostAsJsonAsync("/api/invitation", new { secret = lost }, Token)))["name"]!);
        Assert.Equal(HttpStatusCode.NoContent, await JoinAsync(OpenFrom("10.0.0.4"), lost, null, "a new password"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync("/api/garden", Token)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await phone.GetAsync("/api/garden", Token)).StatusCode);

        // Two people can't have one name.
        await BecomeSomebodyElseAsync();
        Assert.Equal(HttpStatusCode.Conflict, await RenameAsync(_page, name));

        async Task<string> RefusalAsync(string who, string password)
        {
            var answer = await SignInAsync(OpenFrom("10.0.0.5"), password, who);
            Assert.Equal(HttpStatusCode.Unauthorized, answer.StatusCode);
            return (string)JsonNode.Parse(await answer.Content.ReadAsStringAsync(Token))!["title"]! + JsonNode.Parse(await answer.Content.ReadAsStringAsync(Token))!["detail"];
        }

        JsonNode Anonymous(JsonNode guests) => JsonNode.Parse(guests.ToJsonString().Replace($" {_gardener}", "", StringComparison.Ordinal))!;
    }

    [Fact]
    public async Task TheKeeperEndsAGuestsAccessAndGivesItBack()
    {
        await ClearGuestsAsync();
        var name = await AddGuestAsync();
        var guest = OpenFrom("10.0.1.1");
        await SignInAsync(guest, Password, name);
        await guest.PostAsJsonAsync("/api/push/devices", new { subscription = _pushService.Subscription }, Token);
        await SignInAsync(_page, Password);
        var id = (string)(await GetAsync("/api/guests"))["guests"]![0]!["id"]!;

        Assert.Equal(HttpStatusCode.NoContent, (await ConfirmAsync($"/api/guests/{id}/end-access")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync("/api/garden", Token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SignInAsync(guest, Password, name)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(guest, "wrong", name)).StatusCode); // no word of it to others
        Assert.Equal(HttpStatusCode.NotFound, (await ConfirmAsync($"/api/guests/{id}/new-password")).StatusCode);
        Assert.Equal(0, (int)(await database.ScalarAsync(
            "SELECT COUNT(*) FROM dbo.push_subscription AS p JOIN dbo.account AS a ON a.gardener_id = p.gardener_id WHERE a.public_id = @id AND p.revoked_at IS NULL;",
            ("@id", Guid.Parse(id))))!);

        Assert.Equal(HttpStatusCode.NoContent, (await ConfirmAsync($"/api/guests/{id}/give-access")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync("/api/garden", Token)).StatusCode); // old devices stay out
        Assert.Equal(HttpStatusCode.NoContent, (await SignInAsync(guest, Password, name)).StatusCode);

        // The keeper can't be shut out, not even by themselves.
        var keeper = (Guid)(await database.ScalarAsync("SELECT public_id FROM dbo.account WHERE is_keeper = 1;"))!;
        Assert.Equal(HttpStatusCode.NotFound, (await ConfirmAsync($"/api/guests/{keeper}/end-access")).StatusCode);
    }

    [Fact]
    public async Task ThereAreAtMostTenGuests()
    {
        await ClearGuestsAsync();
        for (var i = 0; i < AccountStore.MostGuests - 1; i++)
        {
            await AddGuestAsync();
        }

        var accounts = _program.Services.GetRequiredService<AccountStore>();
        var made = await Task.WhenAll(accounts.InviteAsync(Token), accounts.InviteAsync(Token), accounts.InviteAsync(Token));
        var last = Assert.Single(made, invitation => invitation is not null)!;

        // One that has expired or was withdrawn makes room, and doesn't work.
        _clock.Now += TimeSpan.FromDays(7);
        Assert.Null(await accounts.LookAtLinkAsync(last.Secret, Token));
        Assert.Equal(JoinOutcome.NoSuchLink, (await accounts.JoinAsync(last.Secret, "Late", "hash", Token)).Outcome);
        var next = (await accounts.InviteAsync(Token))!;
        Assert.Null(await accounts.InviteAsync(Token));
        Assert.True(await accounts.WithdrawAsync(next.Id, Token));
        Assert.False(await accounts.WithdrawAsync(next.Id, Token));
        Assert.NotNull(await accounts.InviteAsync(Token));
    }

    [Fact]
    public async Task OneLinkUsedTwiceAtOnceLetsOneGuestIn()
    {
        await ClearGuestsAsync();
        var accounts = _program.Services.GetRequiredService<AccountStore>();
        var link = (await accounts.InviteAsync(Token))!;
        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(i => accounts.JoinAsync(link.Secret, $"Twin {i} {_gardener}", "hash", Token)));
        Assert.Single(results, result => result.Outcome == JoinOutcome.Joined);
        Assert.Equal(3, results.Count(result => result.Outcome == JoinOutcome.NoSuchLink));
    }

    // Y5: also from ever new addresses.
    [Fact]
    public async Task TryingOnePersonsPasswordIsSlowedDown()
    {
        var name = await AddGuestAsync();
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(OpenFrom($"10.0.2.{i}"), "guess", name)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, (await SignInAsync(OpenFrom("10.0.2.9"), Password, name.ToUpperInvariant())).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await SignInAsync(OpenFrom("10.0.2.9"), Password)).StatusCode); // others aren't
    }

    // 4B: days and words go by the clock at the gardener's place.
    [Fact]
    public async Task EachGardenerHasTheirOwnDay()
    {
        _clock.Now = new DateTimeOffset(2027, 3, 1, 3, 0, 0, TimeSpan.Zero); // still February in Seattle
        var places = new PlaceStore(database.ConnectionString);
        await places.AddClimateAsync(Places.Seattle.Place, Places.Seattle.Climate, Token);
        var seeds = _program.Services.GetRequiredService<SeedStore>();
        Assert.Equal(new DateOnly(2027, 3, 1), await FirstDayAsync());

        await _program.Services.GetRequiredService<PlantStore>().SetPlaceAsync(_gardener, Places.Seattle.Place, Token);
        await places.SetTimeZoneAsync(Places.Seattle.Place, "America/Los_Angeles", Token);
        Assert.Equal(new DateOnly(2026, 12, 1), await FirstDayAsync());

        // When this season's seed came.
        async Task<DateOnly> FirstDayAsync()
        {
            var shelf = await seeds.ListAsync(_gardener, Token);
            var here = shelf.Single(seed => seed is { Season: not null, IsOnShelf: true });
            await seeds.TakeAsync(_gardener, here.Code, Token);
            return DateOnly.FromDateTime((DateTime)(await database.ScalarAsync(
                "SELECT season_start FROM dbo.taken_seed WHERE gardener_id = @gardener AND founder_code = @code;", ("@gardener", _gardener), ("@code", here.Code)))!);
        }
    }

    // Z5. A new request has to be added here, or this fails.
    [Fact]
    public async Task NoRequestReachesAnothersGarden()
    {
        // Somebody with one of everything.
        await SignInAsync(_page, Password);
        await new PlaceStore(database.ConnectionString).AddClimateAsync(Places.Seattle.Place, Places.Seattle.Climate, Token);
        await ReadAsync(await _page.PutAsJsonAsync("/api/place", new { hexagon = Places.Seattle.Place.Code }, Token));
        var device = (long)(await PostAsync("/api/push/devices", new { subscription = _pushService.Subscription, label = "Private phone" }))["id"]!;
        var plant = (string)(await PostAsync("/api/garden", new { seed = "annual-01", name = "Private name" }))["plant"]!["id"]!;
        var note = Guid.NewGuid().ToString();
        await _page.PutAsJsonAsync($"/api/plants/{plant}/notes/{note}", new { text = "Private note" }, Token);
        await _page.PostAsJsonAsync($"/api/plants/{plant}/guesses", new { kind = "days_lived", number = 24 }, Token);
        var flower = await _program.Services.GetRequiredService<PlantStore>().PlantFounderAsync(_gardener, "annual-02", 1, cancellationToken: Token);
        while (!(await GetAsync("/api/garden"))["plants"]!.AsArray().All(each => (bool)each!["openFlowers"]!["plant"]!))
        {
            Assert.True(_clock.Now < Morning.AddDays(40));
            _clock.Now += TimeSpan.FromHours(12);
            await PostAsync("/api/garden/care", new { action = "water", requestId = Guid.NewGuid() });
            await PostAsync("/api/garden/care", new { action = "feed", requestId = Guid.NewGuid() });
        }

        var crossed = await PostAsync($"/api/garden/{plant}/pollen", new { from = flower.PublicId, requestId = Guid.NewGuid() });
        var cross = (string)crossed["newCross"]!["id"]!;
        var pod = (string)crossed["plant"]!["pods"]![0]!["id"]!;
        var variety = await database.ScalarAsync(
            "INSERT dbo.variety (gardener_id, name, looks, named_at) OUTPUT inserted.public_id VALUES (@gardener, N'Private line', '{}', '2027-01-01T00:00:00Z');", ("@gardener", _gardener));
        var sighting = await database.ScalarAsync("""
            INSERT dbo.sighting_note (gardener_id, region_code, week_start, sighting_code, name, region_name, park_name, body, noted_at)
            OUTPUT inserted.public_id VALUES (@gardener, '8328d5fffffffff', '2027-03-01', 'meadow', N'x', N'x', N'x', N'Private sighting', '2027-03-02T00:00:00Z');
            """, ("@gardener", _gardener));
        var notice = (string)(await GetAsync("/api/notices"))["notices"]![0]!["id"]!;
        var door = await PublicIdAsync(_gardener); // closed, and what a visitor sees of an open one is in VisitTests
        var gift = await database.ScalarAsync("""
            INSERT dbo.seed_gift (gardener_id, giver_id, client_request_id, given_at, source_code, kind_code, generation, is_pollen_unknown)
            OUTPUT inserted.public_id VALUES (@gardener, NULL, NEWID(), '2027-01-01T00:00:00Z', 'shelf', 'annual-01', 0, 0);
            """, ("@gardener", _gardener));
        await database.RowsAsync("""
            INSERT dbo.given_seed (seed_gift_id, seed_number, genome_id)
            SELECT seed_gift_id, 1, (SELECT genome_id FROM dbo.founder WHERE code = 'annual-01') FROM dbo.seed_gift WHERE public_id = @gift;
            """, ("@gift", gift!));
        var before = await LookAroundAsync();
        Assert.Contains("Private note", before);
        string[] ids = [$"{gift}", plant, note, $"{flower.PublicId}", cross, pod, $"{variety}", $"{sighting}", notice];

        // What a request without an id needs.
        var bodies = new Dictionary<string, object?>
        {
            ["GET /api/account"] = null,
            ["GET /api/garden"] = null,
            ["GET /api/garden/ground"] = null,
            ["GET /api/garden/as-visitor"] = null,
            ["GET /api/garden/open"] = null,
            ["GET /api/gardens"] = null,
            ["GET /api/gifts"] = null,
            ["GET /api/gifts/people"] = null,
            ["GET /api/gifts/taking"] = null,
            ["GET /api/herbarium"] = null,
            ["GET /api/notices"] = null,
            ["GET /api/notices/settings"] = null,
            ["GET /api/park"] = null,
            ["GET /api/parks"] = null,
            ["GET /api/parks/{region}"] = null,
            ["GET /api/parks/{region}/journal"] = null,
            ["PUT /api/parks/crosses/{id:guid}/name"] = new { name = "Mine" },
            ["POST /api/parks/{region}/plants/{id:guid}/identify"] = null,
            ["PUT /api/here"] = new { region = (string?)null },
            ["PUT /api/park/name"] = new { shows = false },
            ["GET /api/place"] = null,
            ["GET /api/plants"] = null,
            ["GET /api/push"] = null,
            ["GET /api/region"] = null,
            ["GET /api/region/sighting"] = null,
            ["GET /api/region/wild"] = null,
            ["GET /api/seeds"] = null,
            ["GET /api/seeds/bred"] = null,
            ["GET /api/seeds/found"] = null,
            ["GET /api/sightings"] = null,
            ["POST /api/garden"] = new { pod },
            ["POST /api/garden/care"] = new { action = "water", requestId = Guid.NewGuid() },
            ["POST /api/gifts"] = new { to = door, gift, requestId = Guid.NewGuid() },
            ["POST /api/seeds/let-go"] = new { gift },
            ["POST /api/notices/read"] = new { newestSeen = notice },
            ["PUT /api/region/sighting/note"] = new { text = "Mine" },

            // With somebody's id, or a number that is only one's own.
            ["DELETE /api/garden/{id:guid}"] = null,
            ["DELETE /api/notices/{id:guid}"] = null,
            ["DELETE /api/plants/{id:guid}/notes/{noteId:guid}"] = null,
            ["DELETE /api/push/devices/{id:long}"] = null,
            ["DELETE /api/sightings/{id:guid}"] = null,
            ["GET /api/garden/{id:guid}"] = null,
            ["GET /api/gardens/{id:guid}"] = null,
            ["GET /api/plants/{id:guid}"] = null,
            ["GET /api/plants/{id:guid}/family"] = null,
            ["GET /api/plants/{id:guid}/guess-help"] = null,
            ["GET /api/plants/{id:guid}/replay"] = null,
            ["PATCH /api/plants/{id:guid}/notes/{noteId:guid}"] = new { text = "Mine" },
            ["PATCH /api/sightings/{id:guid}"] = new { text = "Mine" },
            ["POST /api/garden/ground/{pod:guid}/seeds"] = new { seeds = new[] { 1 } },
            ["POST /api/garden/{id:guid}/care"] = new { action = "water", requestId = Guid.NewGuid() },
            ["POST /api/garden/{id:guid}/identify"] = null,
            ["POST /api/garden/{id:guid}/place"] = new { spot = "outdoors", number = 1 },
            ["POST /api/garden/{id:guid}/pods/{pod:guid}/seeds"] = new { seeds = new[] { 1 } },
            ["POST /api/garden/{id:guid}/pollen"] = new { from = flower.PublicId, requestId = Guid.NewGuid() },
            ["POST /api/park/beds/{number:int}/water"] = new { requestId = Guid.NewGuid() },
            ["POST /api/parks/{region}/beds/{number:int}/water"] = new { requestId = Guid.NewGuid() },
            ["POST /api/park/pods/{pod:guid}/take"] = new { requestId = Guid.NewGuid() },
            ["POST /api/plants/{id:guid}/guesses"] = new { kind = "greatest_height", number = 70 },
            ["POST /api/plants/{id:guid}/variety"] = new { name = "Mine" },
            ["POST /api/region/wild/{number:int}/take"] = new { week = "2027-03-01" },
            ["PUT /api/crosses/{id:guid}/name"] = new { name = "Mine" },
            ["POST /api/kinds/seen"] = new { kinds = new[] { "annual-01" } },
            ["POST /api/plants/{id:guid}/show"] = null,
            ["PUT /api/gardens/{id:guid}/follow"] = null, // closed
            ["PUT /api/garden/soil/{number:int}"] = new { seedsComeUp = true },
            ["PUT /api/plants/{id:guid}/name"] = new { name = "Mine" },
            ["PUT /api/plants/{id:guid}/notes/{noteId:guid}"] = new { text = "Mine" },
            ["PUT /api/varieties/{id:guid}/name"] = new { name = "Mine" },
        };

        // They name nobody else and change only what is one's own, or are the keeper's, which has tests of its own above.
        string[] elsewhere =
        [
            "DELETE /api/session", "DELETE /api/gardens/{id:guid}/follow", "POST /api/session", "POST /api/invitation", "POST /api/invitation/accept", "PUT /api/account/name", "PUT /api/account/password", "POST /api/account/leave",
            "POST /api/push/devices", "PUT /api/notices/settings", "PUT /api/place", "PUT /api/garden/open", "PUT /api/gifts/taking", "POST /api/garden/seen", "POST /api/seeds/{code}/take",
        ];

        await BecomeSomebodyElseAsync();
        var routes = _program.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .SelectMany(route => (route.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? []).Select(method => (Method: method, Path: $"/{route.RoutePattern.RawText!.Trim('/')}")))
            .Where(route => route.Path.StartsWith("/api/", StringComparison.Ordinal))
            .ToList();
        Assert.True(routes.Count > 50);
        foreach (var (method, path) in routes)
        {
            var route = $"{method} {path}";
            if (path.StartsWith("/api/guests", StringComparison.Ordinal) || route is "DELETE /api/parks/crosses/{id:guid}/name")
            {
                Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(method, Fill(path), new { password = Password })).StatusCode);
            }
            else if (!elsewhere.Contains(route))
            {
                Assert.True(bodies.TryGetValue(route, out var body), $"Say here what {route} does to another gardener.");
                var answer = await SendAsync(method, Fill(path), body);
                var text = await answer.Content.ReadAsStringAsync(Token);
                Assert.DoesNotContain("Private", text);
                Assert.DoesNotContain(ids, id => text.Contains(id, StringComparison.OrdinalIgnoreCase));
                Assert.True((int)answer.StatusCode is not 400 and < 500, $"{route}: {text}");
                if (path.Contains(":guid}", StringComparison.Ordinal) || path.Contains(":long}", StringComparison.Ordinal) || route is "POST /api/garden" or "POST /api/notices/read" or "POST /api/gifts" or "POST /api/seeds/let-go")
                {
                    Assert.True(answer.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Conflict, $"{route}: {answer.StatusCode}");
                }
            }
        }

        // Nor with a plant of one's own on one side.
        var own = (string)(await PostAsync("/api/garden", new { seed = "annual-01" }))["plant"]!["id"]!;
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync("POST", $"/api/garden/{own}/pollen", new { from = plant, requestId = Guid.NewGuid() })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync("PATCH", $"/api/plants/{own}/notes/{note}", new { text = "Mine" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync("POST", $"/api/garden/{own}/pods/{pod}/seeds", new { seeds = new[] { 1 } })).StatusCode);

        await SignInAsync(_page, Password);
        Assert.Equal(before, await LookAroundAsync());

        Task<HttpResponseMessage> SendAsync(string method, string path, object? body) => _page.SendAsync(
            new HttpRequestMessage(new HttpMethod(method), path) { Content = body is null ? null : JsonContent.Create(body) }, Token);

        string Fill(string path) => RouteValue().Replace(path, value => (value.Value, path.Split('/')[2]) switch
        {
            ("{noteId:guid}", _) => note,
            ("{pod:guid}", _) => pod,
            ("{id:long}", _) => $"{device}",
            ("{number:int}", _) => "1",
            (_, "crosses") => cross,
            (_, "varieties") => $"{variety}",
            (_, "sightings") => $"{sighting}",
            (_, "notices") => notice,
            (_, "gardens") => $"{door}",
            _ => plant,
        });

        async Task<string> LookAroundAsync()
        {
            string[] paths =
            [
                "garden", "garden/ground", "gifts", "gifts/taking", "plants", $"plants/{plant}", $"plants/{flower.PublicId}", "herbarium", "notices", "notices/settings", "place", "push", "seeds", "seeds/bred",
                "seeds/found", "sightings",
            ];
            var all = new List<string>();
            foreach (var path in paths)
            {
                all.Add((await GetAsync($"/api/{path}")).ToJsonString());
            }

            return string.Join('\n', all);
        }
    }

    private Task<HttpResponseMessage> ConfirmAsync(string path) => _page.PostAsJsonAsync(path, new { password = Password }, Token);

    private static async Task<HttpStatusCode> RenameAsync(HttpClient page, string name) => (await page.PutAsJsonAsync("/api/account/name", new { name }, Token)).StatusCode;

    private static async Task<HttpStatusCode> JoinAsync(HttpClient page, string secret, string? name, string password) =>
        (await page.PostAsJsonAsync("/api/invitation/accept", new { secret, name, password }, Token)).StatusCode;

    private static (string? Name, bool IsKeeper) ReadAccount(JsonNode account) => ((string?)account["name"], (bool)account["isKeeper"]!);

    // Earlier tests' guests would count toward the most there can be.
    private Task ClearGuestsAsync() => database.RowsAsync("DELETE dbo.invitation; DELETE dbo.account WHERE is_keeper = 0;");

    // A device with an address of its own, so that it has its own tries.
    private HttpClient OpenFrom(string address)
    {
        var page = Open(_program);
        page.DefaultRequestHeaders.Add("X-Forwarded-For", address);
        return page;
    }

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex RouteValue();
}
