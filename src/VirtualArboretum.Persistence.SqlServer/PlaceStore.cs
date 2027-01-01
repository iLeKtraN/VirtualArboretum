using System.Data;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// The hexagons on the map with their climate, and which one is a gardener's (docs/spec/phase-2.md, R1 to R4). Setting a
/// place moves plants, so that is in <see cref="PlantStore"/>.
/// </summary>
public sealed class PlaceStore
{
    private readonly string _connectionString;

    /// <param name="connectionString">The project's database.</param>
    public PlaceStore(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
    }

    /// <summary>The gardener's place, or null if they haven't set one.</summary>
    public async Task<Place?> FindAsync(long gardenerId, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        return await ReadPlaceOfAsync(work, gardenerId, cancellationToken);
    }

    /// <summary>
    /// Outdoors at the gardener's place in the hour of a moment, whether or not a plant stands there, or null if they haven't
    /// set one. An hour that a plant has lived there is as that plant had it.
    /// </summary>
    public async Task<OutdoorsAtPlace?> FindOutdoorsAsync(
        long gardenerId, PlantWorld world, DateTimeOffset moment, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(world);
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        if (await ReadPlaceOfAsync(work, gardenerId, cancellationToken) is not { } place)
        {
            return null;
        }

        var (outdoors, _) = await Surroundings.ReadZoneAsync(
            work, world, place.Hexagon.Code, StepGrid.AtOrBefore(moment) - OutdoorEnvironment.ColdBehind, cancellationToken);
        await using var select = work.Command("SELECT time_zone FROM dbo.zone WHERE code = @zone;");
        AddZone(select, place.Hexagon.Code);
        return new OutdoorsAtPlace(outdoors, await select.ExecuteScalarAsync(cancellationToken) as string);
    }

    /// <summary>
    /// The hexagons that need weather, each with the first hour that does: those with a living plant outdoors from where the
    /// first of them has yet to live, and every gardener's place from where its soil has come to, or else from now, since the page shows its
    /// weather.
    /// </summary>
    /// <param name="now">World time.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<Dictionary<Hexagon, DateTimeOffset>> ListPlacesInUseAsync(DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var places = await Work.ReadAsync(
            _connectionString,
            """
            SELECT s.zone_code, MIN(p.state_as_of)
            FROM dbo.plant AS p
            CROSS APPLY (SELECT TOP (1) zone_code FROM dbo.plant_spot WHERE plant_id = p.plant_id ORDER BY since DESC) AS s
            WHERE p.is_alive = 1 AND p.place_code IS NOT NULL AND s.zone_code IS NOT NULL
            GROUP BY s.zone_code
            UNION ALL
            SELECT o.zone_code, (SELECT MIN(s.moisture_at) FROM dbo.garden_soil AS s WHERE s.gardener_id = o.gardener_id)
            FROM dbo.gardener AS o WHERE o.zone_code IS NOT NULL;
            """,
            reader => (Hexagon: Hexagon.Parse(reader.GetString(0)), From: reader.IsDBNull(1) ? StepGrid.AtOrBefore(now) : reader.GetDateTimeOffset(1)),
            cancellationToken);
        return places.GroupBy(place => place.Hexagon, place => place.From).ToDictionary(place => place.Key, place => place.Min());
    }

    /// <summary>Whether a hexagon's climate is known, so that it needn't be asked for again.</summary>
    public async Task<bool> HasClimateAsync(Hexagon hexagon, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(hexagon);
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        return await ReadClimateAsync(work, hexagon.Code, cancellationToken) is not null;
    }

    /// <summary>Keeps a hexagon's climate for good. If it is there already, that one stays.</summary>
    public async Task AddClimateAsync(Hexagon hexagon, Climate climate, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(hexagon);
        ArgumentNullException.ThrowIfNull(climate);

        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var insert = work.Command("""
            INSERT dbo.zone (code)
            SELECT @zone WHERE NOT EXISTS (SELECT 1 FROM dbo.zone WITH (UPDLOCK, HOLDLOCK) WHERE code = @zone);

            IF @@ROWCOUNT = 1
                INSERT dbo.zone_climate (zone_code, month, day_temperature, night_temperature, rain_mm, wet_days)
                SELECT @zone, month, day_temperature, night_temperature, rain_mm, wet_days
                FROM OPENJSON(@months) WITH (
                    month tinyint, day_temperature decimal(4,1), night_temperature decimal(4,1), rain_mm decimal(6,1), wet_days decimal(3,1));
            """);
        AddZone(insert, hexagon.Code);
        insert.Parameters.Add("@months", SqlDbType.NVarChar, -1).Value = System.Text.Json.JsonSerializer.Serialize(climate.Months.Select((month, index) => new
        {
            month = index + 1,
            day_temperature = month.DayTemperature,
            night_temperature = month.NightTemperature,
            rain_mm = month.RainMillimetres,
            wet_days = month.WetDays,
        }));
        await insert.ExecuteNonQueryAsync(cancellationToken);
        await work.CommitAsync(cancellationToken);
    }

    /// <summary>The hexagons whose time zone isn't known yet, the oldest first, up to a hundred.</summary>
    public async Task<IReadOnlyList<Hexagon>> ListWithoutTimeZoneAsync(CancellationToken cancellationToken = default) =>
        await Work.ReadAsync(
            _connectionString, "SELECT TOP (100) code FROM dbo.zone WHERE time_zone IS NULL ORDER BY created_at, code;",
            reader => Hexagon.Parse(reader.GetString(0)), cancellationToken);

    /// <summary>Keeps a hexagon's time zone. One that is there already stays.</summary>
    public async Task SetTimeZoneAsync(Hexagon hexagon, string timeZone, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(hexagon);
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZone);
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var update = work.Command("UPDATE dbo.zone SET time_zone = @time_zone WHERE code = @zone AND time_zone IS NULL;");
        AddZone(update, hexagon.Code);
        update.Parameters.Add("@time_zone", SqlDbType.VarChar, 64).Value = timeZone;
        await update.ExecuteNonQueryAsync(cancellationToken);
        await work.CommitAsync(cancellationToken);
    }

    /// <summary>The clock by which a gardener's days go: that of their place, or else the one the program has for everybody (ADR 0047, 4B).</summary>
    public async Task<TimeZoneInfo> FindClockAsync(long gardenerId, PlantWorld world, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(world);
        var zones = await Work.ReadAsync(
            _connectionString,
            "SELECT z.time_zone FROM dbo.gardener AS g JOIN dbo.zone AS z ON z.code = g.zone_code WHERE g.gardener_id = @id;",
            reader => Work.TextOrNull(reader, 0), cancellationToken, ("@id", gardenerId));
        return ClockOf(zones.FirstOrDefault(), world);
    }

    internal static TimeZoneInfo ClockOf(string? timeZone, PlantWorld world) =>
        timeZone is not null && TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out var clock) ? clock : world.TimeZone;

    internal static void AddZone(Microsoft.Data.SqlClient.SqlCommand command, string? code) =>
        command.Parameters.Add("@zone", SqlDbType.Char, 15).Value = (object?)code ?? DBNull.Value;

    internal static async Task<Place?> ReadPlaceOfAsync(Work work, long gardenerId, CancellationToken cancellationToken)
    {
        await using var select = work.Command("SELECT zone_code FROM dbo.gardener WHERE gardener_id = @gardener_id;");
        select.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        return await select.ExecuteScalarAsync(cancellationToken) is string code
            ? new Place(Hexagon.Parse(code), await ReadClimateAsync(work, code, cancellationToken) ?? throw new InvalidOperationException("A place has no climate."))
            : null;
    }

    internal static async Task<Climate?> ReadClimateAsync(Work work, string code, CancellationToken cancellationToken)
    {
        await using var select = work.Command("""
            SELECT day_temperature, night_temperature, rain_mm, wet_days FROM dbo.zone_climate WHERE zone_code = @zone ORDER BY month;
            """);
        AddZone(select, code);
        var months = new List<ClimateMonth>();
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            months.Add(new ClimateMonth(reader.GetDecimal(0), reader.GetDecimal(1), reader.GetDecimal(2), reader.GetDecimal(3)));
        }

        return months.Count > 0 ? new Climate(months) : null;
    }
}

/// <summary>Outdoors at a gardener's place.</summary>
/// <param name="Environment">The sun and weather there.</param>
/// <param name="TimeZone">Its time zone, only for the clock on the page, or null until it is known (ADR 0042).</param>
public sealed record OutdoorsAtPlace(OutdoorEnvironment Environment, string? TimeZone);

/// <summary>A place on the map.</summary>
/// <param name="Hexagon">Which hexagon.</param>
/// <param name="Climate">What is usual there.</param>
public sealed record Place(Hexagon Hexagon, Climate Climate);
