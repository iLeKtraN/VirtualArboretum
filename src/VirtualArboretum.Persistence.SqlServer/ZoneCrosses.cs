using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using VirtualArboretum.Environment.World;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// The crosses of a zone's living parks: who identified each first, and what it is called in all of them (docs/spec/phase-4.md, M40 and M41; ADR 0053). Each
/// park has a row of its own for a cross besides, and so has each gardener with a seed of it. Those copy the name.
/// </summary>
public sealed class ZoneCrosses
{
    /// <summary>The name of whoever the query calls <c>a</c>, if it may stand in a park's journal.</summary>
    internal const string ShownName = "IIF(a.shows_name_in_park = 1 AND a.access_ended_at IS NULL AND a.leaving_since IS NULL, a.name, NULL)";

    private readonly string _connectionString;
    private readonly TimeProvider _clock;

    /// <param name="connectionString">The project's database.</param>
    /// <param name="clock">World time.</param>
    public ZoneCrosses(string connectionString, TimeProvider clock)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentNullException.ThrowIfNull(clock);
        (_connectionString, _clock) = (connectionString, clock);
    }

    /// <summary>Enters the crosses that have come up in a park since the last time. One that the zone knows gets its name here too.</summary>
    public async Task EnterAsync(LivingPark park, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(park);
        var isNew = await Work.ReadAsync(
            _connectionString, "SELECT TOP (1) 1 FROM dbo.bred_cross WITH (FORCESEEK) WHERE gardener_id = @park AND origin_id IS NULL AND zone_cross_id IS NULL;",
            reader => reader.GetInt32(0), cancellationToken, ("@park", park.GardenerId));
        if (isNew.Count == 0)
        {
            return;
        }

        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        var gardeners = await LockZoneAsync(work, park.Region.ZoneCode, cancellationToken);
        var crosses = new List<(long Id, string? SeedKind, long? SeedCross, string? PollenKind, long? PollenCross, string Name)>();
        await using (var select = work.Command("""
            SELECT bred_cross_id, seed_kind_code, seed_cross_id, pollen_kind_code, pollen_cross_id, made_up_name FROM dbo.bred_cross WITH (FORCESEEK)
            WHERE gardener_id = @park AND origin_id IS NULL AND zone_cross_id IS NULL
            ORDER BY bred_cross_id; -- parents before what came of them
            """))
        {
            select.Parameters.Add("@park", SqlDbType.BigInt).Value = park.GardenerId;
            await using var reader = await select.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                crosses.Add((reader.GetInt64(0), Work.TextOrNull(reader, 1), reader.IsDBNull(2) ? null : reader.GetInt64(2),
                    Work.TextOrNull(reader, 3), reader.IsDBNull(4) ? null : reader.GetInt64(4), reader.GetString(5)));
            }
        }

        foreach (var cross in crosses)
        {
            string[] parents = [await KeyOfAsync(cross.SeedKind, cross.SeedCross), await KeyOfAsync(cross.PollenKind, cross.PollenCross)];
            Array.Sort(parents, StringComparer.Ordinal);
            await using var enter = work.Command("""
                DECLARE @id bigint = (SELECT zone_cross_id FROM dbo.zone_cross WHERE region_zone_code = @zone AND lower_parent = @lower AND higher_parent = @higher);
                IF @id IS NULL
                BEGIN
                    INSERT dbo.zone_cross (region_zone_code, lower_parent, higher_parent, made_up_name, name) VALUES (@zone, @lower, @higher, @name, @name);
                    SET @id = SCOPE_IDENTITY();
                END;
                UPDATE dbo.bred_cross SET zone_cross_id = @id WHERE bred_cross_id = @cross;
                """);
            enter.Parameters.Add("@zone", SqlDbType.Char, 15).Value = park.Region.ZoneCode;
            enter.Parameters.Add("@lower", SqlDbType.VarChar, 32).Value = parents[0];
            enter.Parameters.Add("@higher", SqlDbType.VarChar, 32).Value = parents[1];
            enter.Parameters.Add("@name", SqlDbType.NVarChar, 40).Value = await FindFreeNameAsync(cross.Name);
            enter.Parameters.Add("@cross", SqlDbType.BigInt).Value = cross.Id;
            await enter.ExecuteNonQueryAsync(cancellationToken);
        }

        await CopyNamesAsync(work, park.Region.ZoneCode, gardeners, cancellationToken);
        await work.CommitAsync(cancellationToken);

        async Task<string> KeyOfAsync(string? kind, long? cross)
        {
            if (kind is not null)
            {
                return kind;
            }

            await using var select = work.Command("SELECT zone_cross_id FROM dbo.bred_cross WHERE bred_cross_id = @id;");
            select.Parameters.Add("@id", SqlDbType.BigInt).Value = cross;
            var id = (long)(await select.ExecuteScalarAsync(cancellationToken))!;
            return string.Create(CultureInfo.InvariantCulture, $"#{id}");
        }

        // The one that the park made up, unless another cross of the zone has it.
        async Task<string> FindFreeNameAsync(string name)
        {
            foreach (var next in Crosses.NamesFrom(RandomNumberGenerator.GetInt32(Crosses.Pairs)).Prepend(name))
            {
                if (!await IsTakenAsync(work, park.Region.ZoneCode, next, except: null, cancellationToken))
                {
                    return next;
                }
            }

            throw new InvalidOperationException("The names never end.");
        }
    }

    /// <summary>What a zone knows of a park's crosses, by the number that each has in that park.</summary>
    public async Task<IReadOnlyDictionary<Guid, ZoneCross>> ListAsync(LivingPark park, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(park);
        return (await Work.ReadAsync(
            _connectionString,
            $"""
            SELECT c.public_id, z.public_id, z.name, z.identified_at, IIF(z.name_taken_off_at IS NULL, 0, 1), z.finder_id, {ShownName}
            FROM dbo.bred_cross AS c WITH (FORCESEEK)
            JOIN dbo.zone_cross AS z ON z.zone_cross_id = c.zone_cross_id
            LEFT JOIN dbo.account AS a WITH (FORCESEEK) ON a.gardener_id = z.finder_id
            WHERE c.gardener_id = @park;
            """,
            reader => (InPark: reader.GetGuid(0), Cross: new ZoneCross(
                reader.GetGuid(1), reader.GetString(2), reader.IsDBNull(3) ? null : reader.GetDateTimeOffset(3), reader.GetInt32(4) == 1,
                reader.IsDBNull(5) ? null : reader.GetInt64(5), Work.TextOrNull(reader, 6))),
            cancellationToken, ("@park", park.GardenerId))).ToDictionary(each => each.InPark, each => each.Cross);
    }

    /// <summary>
    /// Identifies the cross that a plant in a park is, if nobody in the zone has before. That it is in flower, and that the gardener lives in its region or is
    /// there, is for the caller to know.
    /// </summary>
    /// <returns>The cross if this gardener is its finder by that, and whether they don't know all the kinds that it goes back to.</returns>
    public async Task<(ZoneCross? Cross, bool IsKindUnknown)> IdentifyAsync(LivingPark park, Guid plantId, long gardenerId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(park);
        await EnterAsync(park, cancellationToken);
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        var gardeners = await LockZoneAsync(work, park.Region.ZoneCode, cancellationToken);
        if (await FindPlantAsync() is not { } plant || await Crosses.OfPlantAsync(work, plant, cancellationToken) is not { Cross: { } cross } what)
        {
            return (null, false);
        }

        var (_, kinds) = await Crosses.TraceAsync(work, what, cancellationToken);
        await using (var unknown = work.Command(
            $"SELECT TOP (1) 1 FROM OPENJSON(@kinds) AS k CROSS APPLY (SELECT CAST(k.value AS varchar(32)) AS kind_code) AS of_it WHERE {CrossStore.IsUnknownKind("of_it.kind_code")};"))
        {
            unknown.Parameters.Add("@kinds", SqlDbType.NVarChar, -1).Value = JsonSerializer.Serialize(kinds);
            unknown.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
            if (await unknown.ExecuteScalarAsync(cancellationToken) is not null && !await IsIdentifiedAsync())
            {
                return (null, true);
            }
        }

        await using (var identify = work.Command("""
            UPDATE z SET identified_at = @now, found_in = @region, finder_id = @gardener_id
            FROM dbo.zone_cross AS z JOIN dbo.bred_cross AS c ON c.zone_cross_id = z.zone_cross_id
            WHERE c.bred_cross_id = @cross AND z.identified_at IS NULL;
            """))
        {
            identify.Parameters.Add("@cross", SqlDbType.BigInt).Value = cross;
            identify.Parameters.Add("@region", SqlDbType.Char, 15).Value = park.Region.Code;
            identify.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
            Work.AddTime(identify, "@now", _clock.GetUtcNow());
            if (await identify.ExecuteNonQueryAsync(cancellationToken) == 0)
            {
                return (null, false);
            }
        }

        await CopyNamesAsync(work, park.Region.ZoneCode, gardeners, cancellationToken);
        await work.CommitAsync(cancellationToken);
        var id = (await Work.ReadAsync(
            _connectionString, "SELECT public_id FROM dbo.bred_cross WHERE bred_cross_id = @id;", reader => reader.GetGuid(0), cancellationToken, ("@id", cross)))[0];
        return ((await ListAsync(park, cancellationToken))[id], false);

        async Task<long?> FindPlantAsync()
        {
            await using var find = work.Command("SELECT plant_id FROM dbo.plant WHERE public_id = @plant AND gardener_id = @park AND place_code IS NOT NULL;");
            find.Parameters.Add("@plant", SqlDbType.UniqueIdentifier).Value = plantId;
            find.Parameters.Add("@park", SqlDbType.BigInt).Value = park.GardenerId;
            return await find.ExecuteScalarAsync(cancellationToken) as long?;
        }

        async Task<bool> IsIdentifiedAsync()
        {
            await using var find = work.Command("SELECT 1 FROM dbo.bred_cross WHERE bred_cross_id = @cross AND identified_at IS NOT NULL;");
            find.Parameters.Add("@cross", SqlDbType.BigInt).Value = cross;
            return await find.ExecuteScalarAsync(cancellationToken) is not null;
        }
    }

    /// <summary>Its finder names a cross, or gives it back its made-up name (K2).</summary>
    public Task<NamingOutcome> RenameAsync(long gardenerId, Guid crossId, string? name, CancellationToken cancellationToken = default) =>
        ChangeNameAsync(crossId, gardenerId, name, cancellationToken);

    /// <summary>The keeper takes a cross's name off. The made-up one stands in for good, and the finder stays the finder (K6).</summary>
    /// <returns>False if no cross of that number has been identified.</returns>
    public async Task<bool> TakeNameOffAsync(Guid crossId, CancellationToken cancellationToken = default) =>
        await ChangeNameAsync(crossId, finder: null, name: null, cancellationToken) is NamingOutcome.Named or NamingOutcome.WasTakenOff;

    // Without a finder it is the keeper.
    private async Task<NamingOutcome> ChangeNameAsync(Guid crossId, long? finder, string? name, CancellationToken cancellationToken)
    {
        var zones = await Work.ReadAsync(
            _connectionString, "SELECT region_zone_code FROM dbo.zone_cross WHERE public_id = @id AND identified_at IS NOT NULL;", reader => reader.GetString(0),
            cancellationToken, ("@id", crossId));
        if (zones is not [var zone])
        {
            return NamingOutcome.NoSuchCross;
        }

        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        var gardeners = await LockZoneAsync(work, zone, cancellationToken);
        await using (var find = work.Command(
            "SELECT IIF(name_taken_off_at IS NULL, 0, 1) FROM dbo.zone_cross WHERE public_id = @id AND (@finder IS NULL OR finder_id = @finder);"))
        {
            find.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = crossId;
            find.Parameters.Add("@finder", SqlDbType.BigInt).Value = (object?)finder ?? DBNull.Value;
            if (await find.ExecuteScalarAsync(cancellationToken) is not int wasTakenOff)
            {
                return NamingOutcome.NoSuchCross;
            }

            if (wasTakenOff == 1)
            {
                return NamingOutcome.WasTakenOff;
            }
        }

        if (name is not null && await IsTakenAsync(work, zone, name, crossId, cancellationToken))
        {
            return NamingOutcome.NameIsTaken;
        }

        await using (var update = work.Command("UPDATE dbo.zone_cross SET name = ISNULL(@name, made_up_name), name_taken_off_at = @taken_off_at WHERE public_id = @id;"))
        {
            update.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = crossId;
            update.Parameters.Add("@name", SqlDbType.NVarChar, 40).Value = (object?)name ?? DBNull.Value;
            Work.AddTime(update, "@taken_off_at", finder is null ? _clock.GetUtcNow() : null);
            await update.ExecuteNonQueryAsync(cancellationToken);
        }

        await CopyNamesAsync(work, zone, gardeners, cancellationToken);
        await work.CommitAsync(cancellationToken);
        return NamingOutcome.Named;
    }

    // Everybody in the zone, its parks among them, in the order in which gardens are always locked. So nobody gets a seed while its name changes.
    private static async Task<List<long>> LockZoneAsync(Work work, string zone, CancellationToken cancellationToken)
    {
        var gardeners = new List<long>();
        await using (var select = work.Command("SELECT gardener_id, zone_code FROM dbo.gardener WHERE zone_code IS NOT NULL ORDER BY gardener_id;"))
        {
            await using var reader = await select.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                if (Region.Of(Hexagon.Parse(reader.GetString(1))).ZoneCode == zone)
                {
                    gardeners.Add(reader.GetInt64(0));
                }
            }
        }

        foreach (var gardener in gardeners)
        {
            await using var garden = work.Command("SELECT gardener_id FROM dbo.gardener WITH (UPDLOCK, ROWLOCK) WHERE gardener_id = @gardener_id;");
            garden.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardener;
            await garden.ExecuteScalarAsync(cancellationToken);
        }

        return gardeners;
    }

    // What gardeners call theirs at home doesn't count (K3).
    private static async Task<bool> IsTakenAsync(Work work, string zone, string name, Guid? except, CancellationToken cancellationToken)
    {
        await using var select = work.Command("""
            SELECT IIF(
                EXISTS (SELECT 1 FROM dbo.zone_cross WHERE region_zone_code = @zone AND @name IN (name, made_up_name) AND (@except IS NULL OR public_id <> @except))
                OR EXISTS (SELECT 1 FROM dbo.founder WHERE name = @name), 1, 0);
            """);
        select.Parameters.Add("@zone", SqlDbType.Char, 15).Value = zone;
        select.Parameters.Add("@name", SqlDbType.NVarChar, 40).Value = name;
        select.Parameters.Add("@except", SqlDbType.UniqueIdentifier).Value = (object?)except ?? DBNull.Value;
        return (int)(await select.ExecuteScalarAsync(cancellationToken))! == 1;
    }

    // To the parks of the zone, and from there to everybody in it who has such a seed or plant (5B). What a gardener bred has no origin, so their own names
    // stay, and who lives in another zone keeps the name that it came with.
    private static async Task CopyNamesAsync(Work work, string zone, IEnumerable<long> gardeners, CancellationToken cancellationToken)
    {
        await using var copy = work.Command("""
            UPDATE c SET name = z.name, made_up_name = z.made_up_name, identified_at = z.identified_at
            FROM dbo.zone_cross AS z
            JOIN dbo.bred_cross AS c WITH (FORCESEEK) ON c.zone_cross_id = z.zone_cross_id
            WHERE z.region_zone_code = @zone
                AND (c.name <> z.name COLLATE Latin1_General_BIN2 OR c.made_up_name <> z.made_up_name COLLATE Latin1_General_BIN2 OR (c.identified_at IS NULL AND z.identified_at IS NOT NULL));

            UPDATE h SET name = c.name, made_up_name = c.name, identified_at = ISNULL(h.identified_at, c.identified_at),
                         seed_parent_name = n.seed_parent, pollen_parent_name = n.pollen_parent
            FROM dbo.zone_cross AS z
            JOIN dbo.bred_cross AS c WITH (FORCESEEK) ON c.zone_cross_id = z.zone_cross_id
            LEFT JOIN dbo.founder AS sk ON sk.code = c.seed_kind_code
            LEFT JOIN dbo.bred_cross AS sc WITH (FORCESEEK) ON sc.bred_cross_id = c.seed_cross_id
            LEFT JOIN dbo.founder AS pk ON pk.code = c.pollen_kind_code
            LEFT JOIN dbo.bred_cross AS pc WITH (FORCESEEK) ON pc.bred_cross_id = c.pollen_cross_id
            CROSS APPLY (SELECT ISNULL(sk.name, sc.name), ISNULL(pk.name, pc.name)) AS n (seed_parent, pollen_parent)
            CROSS JOIN OPENJSON(@gardeners) WITH (gardener_id bigint '$') AS g
            JOIN dbo.bred_cross AS h WITH (FORCESEEK) ON h.gardener_id = g.gardener_id AND h.origin_id = c.public_id
            WHERE z.region_zone_code = @zone
                AND (h.name <> c.name COLLATE Latin1_General_BIN2 OR (h.identified_at IS NULL AND c.identified_at IS NOT NULL)
                    OR h.seed_parent_name <> n.seed_parent COLLATE Latin1_General_BIN2 OR h.pollen_parent_name <> n.pollen_parent COLLATE Latin1_General_BIN2);
            """);
        copy.Parameters.Add("@zone", SqlDbType.Char, 15).Value = zone;
        copy.Parameters.Add("@gardeners", SqlDbType.NVarChar, -1).Value = JsonSerializer.Serialize(gardeners);
        await copy.ExecuteNonQueryAsync(cancellationToken);
    }
}

/// <summary>A cross as a zone knows it.</summary>
/// <param name="Id">Names it, in all parks of the zone.</param>
/// <param name="Name">What it is called there.</param>
/// <param name="IdentifiedAt">When somebody was the first to identify it, or null.</param>
/// <param name="WasNameTakenOff">Whether the keeper took off the name that it had.</param>
/// <param name="FinderId">Who identified it. Null if nobody has, or if they have left.</param>
/// <param name="FinderName">Their name, if they let it be shown. Only for who lives in the zone.</param>
public sealed record ZoneCross(Guid Id, string Name, DateTimeOffset? IdentifiedAt, bool WasNameTakenOff, long? FinderId, string? FinderName);
