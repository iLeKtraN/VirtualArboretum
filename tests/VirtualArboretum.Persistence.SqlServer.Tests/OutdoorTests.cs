using Microsoft.Data.SqlClient;
using VirtualArboretum.Environment.Fixed;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Environment.World.Tests;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Tests.Genetics;
using VirtualArboretum.Tests.Shared;
using Climates = VirtualArboretum.Environment.World.Tests.Places;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>Places, spots, weather and frost with a real SQL Server (docs/spec/phase-2.md, part 1).</summary>
public class OutdoorTests(TestDatabase database)
{
    private static readonly DateTimeOffset Spring = new(2027, 4, 10, 8, 20, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Autumn = new(2027, 11, 1, 8, 20, 0, TimeSpan.Zero);

    private readonly TestClock _clock = new(Spring);

    [Fact]
    public async Task OutdoorsNeedsAPlace()
    {
        var gardener = await database.AddGardenerAsync();
        Assert.Equal(PlantingOutcome.NoPlace, (await PlantAsync(gardener, Spot.Outdoors)).Outcome);

        var plant = (await PlantAsync(gardener, Spot.Greenhouse)).PublicId!.Value;
        Assert.Equal(new MoveResult(MoveOutcome.NoPlace, null), await Store().MoveAsync(plant, Spot.Outdoors, cancellationToken: Token));
        Assert.Equal(MoveOutcome.NoSuchPlant, (await Store().MoveAsync(Guid.NewGuid(), Spot.Greenhouse, cancellationToken: Token)).Outcome);
        Assert.Null(await Places().FindAsync(gardener, Token));

        await SetPlaceAsync(gardener, Climates.Seattle);
        var place = (await Places().FindAsync(gardener, Token))!;
        Assert.Equal(Climates.Seattle.Place, place.Hexagon);
        Assert.Equal(Climates.Seattle.Climate.Months, place.Climate.Months);
        Assert.Equal(MoveOutcome.Moved, (await Store().MoveAsync(plant, Spot.Outdoors, cancellationToken: Token)).Outcome);
    }

    // D3: seen every few hours or only at the end, with the same care and moves, it is the same life. The weather that
    // passed is kept, and a replay goes through the same spots.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task AWatchedPlantLivesLikeAnUnwatchedOne(int number)
    {
        var random = new Random(number);
        var where = Climates.Seattle;
        var (watcher, other) = (await database.AddGardenerAsync(), await database.AddGardenerAsync());
        await SetPlaceAsync(watcher, where);
        await SetPlaceAsync(other, where);
        var watched = (await PlantAsync(watcher, Spot.Outdoors, number)).PublicId!.Value;
        var unwatched = (await PlantAsync(other, Spot.Outdoors, number)).PublicId!.Value;

        var (water, move) = (Spring.AddDays(3), Spring.AddDays(6));
        var spot = Spot.Outdoors;
        while (_clock.Now < Spring.AddDays(30))
        {
            await Store().CatchUpAsync(watched, Token);
            foreach (var plant in new[] { watched, unwatched })
            {
                if (_clock.Now >= water)
                {
                    await Store().RecordCareAsync(plant, CareAction.Water, Guid.NewGuid(), Token);
                    await Store().RecordCareAsync(plant, CareAction.Feed, Guid.NewGuid(), Token);
                }

                if (_clock.Now >= move)
                {
                    await Store().MoveAsync(plant, spot == Spot.Outdoors ? Spot.Greenhouse : Spot.Outdoors, cancellationToken: Token);
                }
            }

            water = _clock.Now >= water ? _clock.Now.AddHours(random.Next(60, 130)) : water;
            (move, spot) = _clock.Now >= move ? (_clock.Now.AddHours(random.Next(1, 200)), 1 - spot) : (move, spot);
            _clock.Now += TimeSpan.FromMinutes(random.Next(10, 700));
        }

        await Store().CatchUpAsync(watched, Token);
        await Store().CatchUpAsync(unwatched, Token);
        Assert.Equal(await RowAsync(unwatched), await RowAsync(watched));
        Assert.True((await Store().ReplayAsync(watched, Token))!.IsExact);
        Assert.True((await Store().ReplayAsync(unwatched, Token))!.IsExact);

        async Task<object[]> RowAsync(Guid plant) => (await database.RowsAsync("""
            SELECT stage, is_alive, biological_age_s, state_as_of, CAST(state AS nvarchar(max)), next_event_at, next_event_kind, rested_hours,
                   (SELECT STRING_AGG(CONCAT(kind, ' ', occurred_at), ',') WITHIN GROUP (ORDER BY plant_event_id) FROM dbo.plant_event AS e WHERE e.plant_id = p.plant_id)
            FROM dbo.plant AS p WHERE public_id = @id;
            """, ("@id", plant)))[0];
    }

    [Fact]
    public async Task WhatHasPassedNeverChanges()
    {
        var gardener = await database.AddGardenerAsync();
        await SetPlaceAsync(gardener, Climates.Phoenix);
        var plant = (await PlantAsync(gardener, Spot.Outdoors)).PublicId!.Value;
        _clock.Now += TimeSpan.FromDays(2);
        await Store().CatchUpAsync(plant, Token);

        var zone = Climates.Phoenix.Place.Code;
        var hours = await database.RowsAsync(
            "SELECT starts_at, source_code FROM dbo.weather_hour WHERE zone_code = @zone AND starts_at >= @from ORDER BY starts_at;", ("@zone", zone), ("@from", Spring));
        Assert.Equal(47, hours.Count); // from 9 o'clock up to now, and nothing of what is to come
        Assert.All(hours, hour => Assert.Equal("made_up", hour[1]));

        Assert.Equal(51061, await FailAsync("UPDATE dbo.weather_hour SET temperature = 1 WHERE zone_code = @zone;", ("@zone", zone)));
        Assert.Equal(51060, await FailAsync("DELETE dbo.zone_climate WHERE zone_code = @zone;", ("@zone", zone)));
        Assert.Equal(51062, await FailAsync(
            "DELETE s FROM dbo.plant_spot AS s JOIN dbo.plant AS p ON p.plant_id = s.plant_id WHERE p.public_id = @id;", ("@id", plant)));
        Assert.Equal(547, await FailAsync("INSERT dbo.zone (code) VALUES ('47.65,-122.2525');"));
        Assert.Equal(547, await FailAsync("UPDATE dbo.zone SET time_zone = 'Not a zone' WHERE code = @zone;", ("@zone", zone)));
    }

    // R4 and R5, with the journal's lines for them.
    // R17 to R21: real weather counts where it is known, the rest is made up, and what has passed stays as it was.
    [Fact]
    public async Task RealWeatherCountsUntilItHasPassed()
    {
        var gardener = await database.AddGardenerAsync();
        var (place, climate) = (Hexagon.Parse("84bb501ffffffff"), Climates.Singapore.Climate); // a hexagon no other test has weather in
        await SetPlaceAsync(gardener, (place, climate));
        var world = new PlantWorld([TestGenetics.Catalogue], [TestDatabase.Rules], compressionFactor: 9, new FixedEnvironment(), TestDatabase.GardenRules);
        var store = new PlantStore(database.ConnectionString, world, _clock);
        var plant = (await store.PlantFounderAsync(gardener, "annual-01", 0, spot: Spot.Outdoors, cancellationToken: Token)).PublicId!.Value;
        Assert.Contains(place, (await Places().ListPlacesInUseAsync(_clock.Now, Token)).Keys);

        // Dry for a day and then unknown.
        var start = new DateTimeOffset(2027, 4, 10, 9, 0, 0, TimeSpan.Zero);
        var dry = new WeatherHour(21.5m, 0, 0.2m);
        world.Forecasts.Put(place, new Forecast(_clock.Now, start, new PlaceWeather(Enumerable.Range(0, 24).ToDictionary(hour => start.AddHours(hour), _ => dry), new Dictionary<DateTimeOffset, SkyHour>())));
        _clock.Now = start.AddHours(23.5);
        var visit = (await store.CatchUpAsync(plant, Token))!;
        Assert.Equal((dry, true), (visit.Spot.Weather, visit.Spot.IsRealWeather));

        _clock.Now = start.AddHours(30.5);
        visit = (await store.CatchUpAsync(plant, Token))!;
        Assert.False(visit.Spot.IsRealWeather);
        Assert.Equal((place, climate).Outdoors().WeatherAt(_clock.Now), visit.Spot.Weather);
        Assert.Equal([("made_up", 7), ("open_meteo", 24)], await SourcesAsync());

        // One more than the plant had: the soil around it starts in the hour in which it was planted.
        // A new forecast changes what is to come, and what the plant will need, but nothing it has lived.
        var before = visit.Needs.WaterAt!.Value;
        var rainy = new WeatherHour(21.5m, 1, 0.05m);
        world.Forecasts.Put(place, new Forecast(_clock.Now, start, new PlaceWeather(Enumerable.Range(0, 24 * 10).ToDictionary(hour => start.AddHours(hour), _ => rainy), new Dictionary<DateTimeOffset, SkyHour>())));
        visit = (await store.CatchUpAsync(plant, Token))!;
        Assert.Equal((rainy, true), (visit.Spot.Weather, visit.Spot.IsRealWeather));
        Assert.True(visit.Needs.WaterAt is not { } later || later > before.AddDays(3));
        Assert.Equal([("made_up", 7), ("open_meteo", 24)], await SourcesAsync());
        Assert.True((await store.ReplayAsync(plant, Token))!.IsExact);

        async Task<IEnumerable<(string, int)>> SourcesAsync() => (await database.RowsAsync(
            "SELECT source_code, COUNT(*) FROM dbo.weather_hour WHERE zone_code = @zone GROUP BY source_code ORDER BY source_code;", ("@zone", place.Code)))
            .Select(row => ((string)row[0], (int)row[1]));
    }

    [Fact]
    public async Task MovesCountFromTheirHourAndStandInTheHistory()
    {
        var gardener = await database.AddGardenerAsync();
        await SetPlaceAsync(gardener, Climates.Singapore);
        var plant = (await PlantAsync(gardener, Spot.Outdoors)).PublicId!.Value;
        _clock.Now += TimeSpan.FromDays(1);
        Assert.Equal(Spot.Greenhouse, (await Store().MoveAsync(plant, Spot.Greenhouse, cancellationToken: Token)).Visit!.Spot.Spot);
        await Store().MoveAsync(plant, Spot.Greenhouse, cancellationToken: Token); // there already
        _clock.Now += TimeSpan.FromDays(1);
        await Store().MoveAsync(plant, Spot.Outdoors, cancellationToken: Token);
        _clock.Now += TimeSpan.FromMinutes(10);
        await Store().MoveAsync(plant, Spot.Greenhouse, cancellationToken: Token); // a change of mind within the hour
        _clock.Now += TimeSpan.FromHours(3);
        await Store().MoveAsync(plant, Spot.Outdoors, cancellationToken: Token);
        _clock.Now += TimeSpan.FromDays(1);
        await SetPlaceAsync(gardener, Climates.Phoenix);

        var stays = await database.RowsAsync("""
            SELECT s.since, s.spot_code, s.zone_code FROM dbo.plant_spot AS s JOIN dbo.plant AS p ON p.plant_id = s.plant_id WHERE p.public_id = @id ORDER BY s.since;
            """, ("@id", plant));
        Assert.Equal(["outdoors", "greenhouse", "outdoors", "outdoors"], stays.Select(stay => stay[1]));
        Assert.Equal(new DateTimeOffset(2027, 4, 11, 8, 0, 0, TimeSpan.Zero), stays[1][0]);
        Assert.Equal(Climates.Phoenix.Place.Code, stays[3][2]);

        var told = (await new GardenStore(database.ConnectionString).ReadHistoryAsync(gardener, plant, Token))!
            .Where(entry => entry.Event?.Kind is "planted_in" or "moved" or "place_changed").Select(entry => $"{entry.Event!.Kind} {entry.Event.Detail}");
        Assert.Equal(
            ["place_changed {\"to\":\"outdoors\"}", "moved {\"to\":\"outdoors\"}", "moved {\"to\":\"greenhouse\"}", "planted_in {\"to\":\"outdoors\"}"], told);
        Assert.True((await Store().ReplayAsync(plant, Token))!.IsExact);
    }

    [Fact]
    public async Task ASeedOutOfSeasonRestsAndTakesNoCare()
    {
        _clock.Now = new DateTimeOffset(2027, 1, 10, 8, 20, 0, TimeSpan.Zero);
        var gardener = await database.AddGardenerAsync();
        await SetPlaceAsync(gardener, Climates.Oslo);
        var plant = (await PlantAsync(gardener, Spot.Outdoors)).PublicId!.Value;

        _clock.Now += TimeSpan.FromDays(60);
        var visit = (await Store().CatchUpAsync(plant, Token))!;
        Assert.True(visit.Spot is { IsResting: true, IsFreezing: false, FrostAt: null });
        Assert.InRange(visit.Spot.SproutsFrom!.Value, new DateOnly(2027, 5, 1), new DateOnly(2027, 5, 20));
        Assert.Equal((LifeStage.Seed, 1.0), (visit.Seen.Stage, visit.Seen.State.Needs.Hydration));
        Assert.Equal(CareOutcome.PlantIsResting, (await Store().RecordCareAsync(plant, CareAction.Water, Guid.NewGuid(), Token))!.Outcome);
        Assert.Equal(0, await database.ScalarAsync("SELECT COUNT(*) FROM dbo.notice WHERE gardener_id = @gardener;", ("@gardener", gardener)));

        // Nothing is foreseen for it, so the hourly look is what finds that it has sprouted.
        _clock.Now = new DateTimeOffset(2027, 5, 25, 8, 0, 0, TimeSpan.Zero);
        Assert.Contains(plant, await Store().FindDuePlantsAsync(Token));
        visit = (await Store().CatchUpAsync(plant, Token))!;
        Assert.DoesNotContain(plant, await Store().FindDuePlantsAsync(Token));
        Assert.True(visit.Plant.Stage > LifeStage.Seed);
        Assert.InRange(visit.Plant.RestedSteps, 24 * 110, 24 * 131);
        Assert.True((await Store().ReplayAsync(plant, Token))!.IsExact);
    }

    // R16 and D7: told before each cold spell, once, and only while it matters.
    [Fact]
    public async Task FrostIsToldOnceForEachColdSpell()
    {
        _clock.Now = Autumn;
        var gardener = await database.AddGardenerAsync();
        var where = Climates.Oslo;
        await SetPlaceAsync(gardener, where);
        await new PlaceStore(database.ConnectionString).SetTimeZoneAsync(where.Place, "Europe/Oslo", Token);
        var plant = (await PlantAsync(gardener, Spot.Greenhouse)).PublicId!.Value;
        _clock.Now += TimeSpan.FromDays(3);
        await Store().MoveAsync(plant, Spot.Outdoors, cancellationToken: Token); // a seedling by now, late in the year

        List<DateTimeOffset> told = [];
        for (var hour = 0; hour < 24 * 25; hour++)
        {
            if (hour % 48 == 0)
            {
                await Store().RecordCareAsync(plant, CareAction.Water, Guid.NewGuid(), Token);
            }

            var visit = (await Store().CatchUpAsync(plant, Token))!;
            var notices = await database.RowsAsync(
                "SELECT occurred_at, title, body FROM dbo.notice WHERE gardener_id = @gardener AND kind_code = 'frost_coming' ORDER BY notice_id;", ("@gardener", gardener));
            if (notices.Count > told.Count)
            {
                told.Add((DateTimeOffset)notices[^1][0]);
                Assert.Equal("Frost is coming for First annual", notices[^1][1]);
                var there = TimeZoneInfo.ConvertTime(visit.Spot.FrostAt!.Value, TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo"));
                Assert.Equal(NoticeText.Frost("First annual", there).Body, notices[^1][2]); // by the clock at the plant's place
                Assert.InRange(visit.Spot.FrostAt!.Value - _clock.Now, TimeSpan.FromHours(-1), TimeSpan.FromHours(48));
            }

            if (!visit.Plant.IsAlive)
            {
                break;
            }

            _clock.Now += TimeSpan.FromHours(1);
        }

        // Counted from the weather itself: a spell ends when two days pass without frost.
        var weather = where.Outdoors();
        var frosts = Enumerable.Range(0, (int)(_clock.Now - Autumn.AddDays(3)).TotalHours + 48)
            .Select(hour => new DateTimeOffset(2027, 11, 4, 8, 0, 0, TimeSpan.Zero).AddHours(hour)).Where(hour => weather.Sample(hour).IsFreezing).ToList();
        Assert.NotEmpty(told);
        Assert.Equal(1 + frosts.Zip(frosts.Skip(1)).Count(pair => pair.Second - pair.First > TimeSpan.FromHours(48)), told.Count);
        Assert.InRange(frosts[0] - told[0], TimeSpan.Zero, TimeSpan.FromHours(48));

        // In the greenhouse there is nothing to tell.
        _clock.Now = Autumn.AddDays(90);
        var indoors = (await PlantAsync(await database.AddGardenerAsync(), Spot.Greenhouse)).PublicId!.Value;
        Assert.Null((await Store().CatchUpAsync(indoors, Token))!.Spot.FrostAt);
    }

    // Its writer may be waiting for the weather that this visit has settled, and then neither would get on.
    [Fact]
    public async Task FrostIsToldWhileANoticeIsWrittenToSomebodyElse()
    {
        _clock.Now = Autumn;
        var (gardener, other) = (await database.AddGardenerAsync(), await database.AddGardenerAsync());
        await SetPlaceAsync(gardener, Climates.Oslo);
        var plant = (await PlantAsync(gardener, Spot.Greenhouse)).PublicId!.Value;
        _clock.Now += TimeSpan.FromDays(3);

        await using var connection = new SqlConnection(database.ConnectionString);
        await connection.OpenAsync(Token);
        await using var writing = (SqlTransaction)await connection.BeginTransactionAsync(Token);
        await using var insert = new SqlCommand(
            """
            INSERT dbo.notice (gardener_id, kind_code, level_code, dedupe_key, title, body, occurred_at, in_app)
            SELECT @gardener, code, level_code, 'test', N'Test', N'Test', @now, 1 FROM dbo.notice_kind WHERE code = 'frost_coming';
            """, connection, writing);
        insert.Parameters.AddWithValue("@gardener", other);
        insert.Parameters.AddWithValue("@now", _clock.Now);
        Assert.Equal(1, await insert.ExecuteNonQueryAsync(Token));

        await Store().MoveAsync(plant, Spot.Outdoors, cancellationToken: Token).WaitAsync(TimeSpan.FromSeconds(5), Token);
        for (var visit = 0; visit < 20; visit++)
        {
            _clock.Now += TimeSpan.FromHours(6);
            await Store().CatchUpAsync(plant, Token).WaitAsync(TimeSpan.FromSeconds(5), Token);
        }

        await writing.RollbackAsync(Token);
        Assert.NotNull(await database.ScalarAsync("SELECT 1 FROM dbo.notice WHERE gardener_id = @gardener AND kind_code = 'frost_coming';", ("@gardener", gardener)));
    }

    [Fact]
    public async Task FrostIsTheCauseOfDeath()
    {
        _clock.Now = new DateTimeOffset(2028, 1, 5, 8, 20, 0, TimeSpan.Zero);
        var gardener = await database.AddGardenerAsync();
        await SetPlaceAsync(gardener, Climates.Oslo);
        var plant = (await PlantAsync(gardener, Spot.Greenhouse)).PublicId!.Value;
        _clock.Now += TimeSpan.FromDays(2);
        await Store().RecordCareAsync(plant, CareAction.Water, Guid.NewGuid(), Token);
        await Store().MoveAsync(plant, Spot.Outdoors, cancellationToken: Token);
        _clock.Now += TimeSpan.FromDays(14);

        Assert.False((await Store().CatchUpAsync(plant, Token))!.Plant.IsAlive);
        Assert.Equal(MoveOutcome.PlantIsDead, (await Store().MoveAsync(plant, Spot.Greenhouse, cancellationToken: Token)).Outcome);
        Assert.Equal("frost", (await new GardenStore(database.ConnectionString).FindPlantAsync(gardener, plant, Token))!.CauseOfDeath);
        Assert.Equal("It froze.", await database.ScalarAsync(
            "SELECT body FROM dbo.notice WHERE gardener_id = @gardener AND kind_code = 'died';", ("@gardener", gardener)));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private PlantStore Store() => new(database.ConnectionString, TestDatabase.World, _clock);

    private PlaceStore Places() => new(database.ConnectionString);

    private Task<PlantingResult> PlantAsync(long gardener, Spot spot, long seed = 0) =>
        Store().PlantFounderAsync(gardener, "annual-01", seed, spot: spot, cancellationToken: Token);

    private async Task SetPlaceAsync(long gardener, (Hexagon Place, Climate Climate) where)
    {
        await Places().AddClimateAsync(where.Place, where.Climate, Token);
        Assert.True(await Places().HasClimateAsync(where.Place, Token));
        await Store().SetPlaceAsync(gardener, where.Place, Token);
    }

    private async Task<int> FailAsync(string sql, params (string, object)[] parameters) =>
        (await Assert.ThrowsAsync<SqlException>(() => database.RowsAsync(sql, parameters))).Number;
}
