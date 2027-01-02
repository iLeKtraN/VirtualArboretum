using System.Data;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// What a zone's gardeners do for its living parks, and the parks' journals (docs/spec/phase-4.md, M38 and M42; ADR 0051, Decisions 2 and 3). Of who cared
/// for a park nothing more is kept than that they did in a week, somewhere in the zone.
/// </summary>
public sealed class ParkLife
{
    /// <summary>For how long the journal says who cared (J11).</summary>
    private const int CareStaysDays = 366;

    private readonly string _connectionString;
    private readonly OpenRegions _regions;
    private readonly TimeProvider _clock;

    /// <param name="connectionString">The project's database.</param>
    /// <param name="regions">Every open region.</param>
    /// <param name="clock">World time.</param>
    public ParkLife(string connectionString, OpenRegions regions, TimeProvider clock)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentNullException.ThrowIfNull(regions);
        ArgumentNullException.ThrowIfNull(clock);
        (_connectionString, _regions, _clock) = (connectionString, regions, clock);
    }

    /// <summary>
    /// Notes that a gardener is in another region of their zone, until midnight there. It takes the place of any earlier one. Nobody checks it (W3).
    /// </summary>
    /// <param name="gardenerId">Who.</param>
    /// <param name="home">The region where they live.</param>
    /// <param name="here">Where they are. If that is their own, or null, nothing is noted any more.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>False if it isn't an open region of their zone.</returns>
    public async Task<bool> StayAsync(long gardenerId, Region home, Region? here, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(home);
        var region = here is null || here == home ? null : _regions.InZoneOf(home).FirstOrDefault(parks => parks.Region == here);
        if (region is null && here is not null && here != home)
        {
            return false;
        }

        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var update = work.Command("""
            DELETE dbo.park_stay WHERE gardener_id = @gardener;
            IF @region IS NOT NULL
                INSERT dbo.park_stay (gardener_id, region_code, until) VALUES (@gardener, @region, @until);
            """);
        update.Parameters.Add("@gardener", SqlDbType.BigInt).Value = gardenerId;
        update.Parameters.Add("@region", SqlDbType.Char, 15).Value = (object?)region?.Region.Code ?? DBNull.Value;
        Work.AddTime(update, "@until", region is null ? null : EndOfDay(region, _clock.GetUtcNow()));
        await update.ExecuteNonQueryAsync(cancellationToken);
        await work.CommitAsync(cancellationToken);
        return true;
    }

    /// <summary>In which other region of their zone a gardener is today, and until when that counts. Null if they haven't said so, or have moved to another zone since.</summary>
    public async Task<(Region Region, DateTimeOffset Until)?> FindStayAsync(long gardenerId, Region home, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(home);
        var stays = await Work.ReadAsync(
            _connectionString, "SELECT region_code, until FROM dbo.park_stay WHERE gardener_id = @gardener AND until > @now;",
            reader => (Code: reader.GetString(0), Until: reader.GetDateTimeOffset(1)), cancellationToken, ("@gardener", gardenerId), ("@now", _clock.GetUtcNow()));
        return stays is [var stay] && Region.TryParse(stay.Code, out var region) && region != home && region.Zone == home.Zone ? (region, stay.Until) : null;
    }

    /// <summary>Whether a gardener's name may stand in the journals of their zone's parks. Null until they have chosen.</summary>
    public async Task<bool?> ShowsNameAsync(long gardenerId, CancellationToken cancellationToken = default) => (await Work.ReadAsync(
        _connectionString, "SELECT shows_name_in_park FROM dbo.account WHERE gardener_id = @id;", reader => reader.IsDBNull(0) ? (bool?)null : reader.GetBoolean(0),
        cancellationToken, ("@id", gardenerId))).FirstOrDefault();

    /// <summary>Shows the gardener's name there, or not. It counts for all lines, earlier ones too (J12).</summary>
    public async Task ShowNameAsync(long gardenerId, bool shows, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var update = work.Command("UPDATE dbo.account SET shows_name_in_park = @shows WHERE gardener_id = @id;");
        update.Parameters.Add("@id", SqlDbType.BigInt).Value = gardenerId;
        update.Parameters.Add("@shows", SqlDbType.Bit).Value = shows;
        await update.ExecuteNonQueryAsync(cancellationToken);
        await work.CommitAsync(cancellationToken);
    }

    /// <summary>Forgets where people were on days that are over, and who cared for parks more than a year ago.</summary>
    public async Task ForgetAsync(CancellationToken cancellationToken = default)
    {
        var now = _clock.GetUtcNow();
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var delete = work.Command("DELETE dbo.park_stay WHERE until <= @now; DELETE dbo.park_care WHERE week_start < @since;");
        Work.AddTime(delete, "@now", now);
        delete.Parameters.Add("@since", SqlDbType.Date).Value = DateOnly.FromDateTime(now.UtcDateTime).AddDays(-CareStaysDays);
        await delete.ExecuteNonQueryAsync(cancellationToken);
        await work.CommitAsync(cancellationToken);
    }

    /// <summary>
    /// A park's journal, the newest first. It tells of no deaths (J10), and of care only once its week is over, so that nobody can see who is here today.
    /// </summary>
    /// <param name="park">Which park.</param>
    /// <param name="tellsNames">Whether who reads lives in its zone. To others all who cared are somebody.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<IReadOnlyList<ParkEntry>> ReadJournalAsync(LivingPark park, bool tellsNames, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(park);
        const int K = PlantKind.Columns;
        var flowers = await Work.ReadAsync(
            _connectionString,
            $"""
            SELECT {PlantKind.ColumnsOf("p")}, e.kind, e.occurred_at, JSON_VALUE(e.detail, '$.trait')
            FROM dbo.plant AS p {PlantStore.OfGardener}
            {PlantKind.JoinsOf("p")}
            JOIN dbo.plant_event AS e WITH (FORCESEEK) ON e.plant_id = p.plant_id
            WHERE p.gardener_id = @park
                AND (e.kind = '{PlantEventKinds.TraitDiscovered}' OR (e.kind = '{PlantEventKinds.StageChanged}' AND JSON_VALUE(e.detail, '$.to') = 'flowering'))
            ORDER BY e.occurred_at, e.plant_event_id;
            """,
            reader => (Kind: PlantKind.Read(reader, 0), Trait: Work.TextOrNull(reader, K + 2), At: reader.GetDateTimeOffset(K + 1)),
            cancellationToken, ("@park", park.GardenerId));
        var entries = new List<ParkEntry> { new(ParkEntryKind.Sown, park.BegunAt) };
        entries.AddRange(flowers.Where(each => each.Trait is null && each.Kind.Name is not null).DistinctBy(each => (each.Kind.Pure?.Code, each.Kind.Cross?.Id))
            .Select(each => new ParkEntry(ParkEntryKind.FirstFlower, each.At) { Kind = each.Kind.Pure, Cross = each.Kind.Cross?.Name }));
        entries.AddRange(flowers.Where(each => each.Trait is not null).DistinctBy(each => each.Trait)
            .Select(each => new ParkEntry(ParkEntryKind.FirstTrait, each.At) { Kind = each.Kind.Pure, Cross = each.Kind.Cross?.Name, Trait = each.Trait }));
        entries.AddRange(await Work.ReadAsync(
            _connectionString, $"SELECT began_at, ended_at FROM dbo.park_dry_spell WHERE region_code = '{park.Region.Code}';",
            reader => new ParkEntry(ParkEntryKind.DrySpell, reader.GetDateTimeOffset(0)) { EndedAt = reader.IsDBNull(1) ? null : reader.GetDateTimeOffset(1) }, cancellationToken));

        if (_regions.Find(park.Region) is { } region)
        {
            var care = await Work.ReadAsync(
                _connectionString,
                $"""
                SELECT c.week_start, {ZoneCrosses.ShownName}
                FROM dbo.park_care AS c LEFT JOIN dbo.account AS a WITH (FORCESEEK) ON a.gardener_id = c.gardener_id
                WHERE c.region_zone_code = '{park.Region.ZoneCode}' AND c.week_start < DATEADD(DAY, @week, CAST('00010101' AS date))
                    AND c.week_start >= DATEADD(DAY, @since, CAST('00010101' AS date));
                """,
                reader => (Week: reader.GetFieldValue<DateOnly>(0), Name: Work.TextOrNull(reader, 1)), cancellationToken,
                ("@week", (long)region.WeekAt(_clock.GetUtcNow()).DayNumber), ("@since", (long)region.WeekAt(park.BegunAt).DayNumber));
            entries.AddRange(care.GroupBy(each => each.Week).Select(week =>
            {
                List<string> names = tellsNames ? [.. week.Select(each => each.Name).OfType<string>().Order(StringComparer.InvariantCultureIgnoreCase)] : [];
                return new ParkEntry(ParkEntryKind.Care, region.StartOf(week.Key.AddDays(7))) { Week = week.Key, Names = names, Others = week.Count() - names.Count };
            }));
        }

        entries.AddRange(await Work.ReadAsync(
            _connectionString,
            $"""
            SELECT z.identified_at, z.name, {ZoneCrosses.ShownName}
            FROM dbo.zone_cross AS z LEFT JOIN dbo.account AS a WITH (FORCESEEK) ON a.gardener_id = z.finder_id
            WHERE z.found_in = '{park.Region.Code}';
            """,
            reader => tellsNames && Work.TextOrNull(reader, 2) is { } finder
                ? new ParkEntry(ParkEntryKind.Identified, reader.GetDateTimeOffset(0)) { Cross = reader.GetString(1), Names = [finder] }
                : new ParkEntry(ParkEntryKind.Identified, reader.GetDateTimeOffset(0)) { Cross = reader.GetString(1), Others = 1 }, cancellationToken));
        return [.. entries.OrderByDescending(entry => entry.At)];
    }

    /// <summary>Notes that somebody cared for a zone in a week. Once, however often they do.</summary>
    internal static async Task AddCareAsync(Work work, RegionParks region, long gardenerId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var insert = work.Command("""
            INSERT dbo.park_care (region_zone_code, week_start, gardener_id)
            SELECT @zone, @week, @gardener
            WHERE NOT EXISTS (
                SELECT 1 FROM dbo.park_care WITH (UPDLOCK, HOLDLOCK, FORCESEEK) WHERE gardener_id = @gardener AND region_zone_code = @zone AND week_start = @week);
            """);
        insert.Parameters.Add("@zone", SqlDbType.Char, 15).Value = region.Region.ZoneCode;
        insert.Parameters.Add("@week", SqlDbType.Date).Value = region.WeekAt(now);
        insert.Parameters.Add("@gardener", SqlDbType.BigInt).Value = gardenerId;
        await insert.ExecuteNonQueryAsync(cancellationToken);
    }

    private static DateTimeOffset EndOfDay(RegionParks region, DateTimeOffset now) =>
        region.StartOf(DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, region.TimeZone).DateTime).AddDays(1));
}

/// <summary>What a park's journal tells of.</summary>
public enum ParkEntryKind
{
    /// <summary>The park began.</summary>
    Sown,

    /// <summary>A kind or a cross was in flower there for the first time.</summary>
    FirstFlower,

    /// <summary>A hidden trait was seen there for the first time.</summary>
    FirstTrait,

    /// <summary>A bed without the stream was dry.</summary>
    DrySpell,

    /// <summary>Who looked after the zone's parks in a week.</summary>
    Care,

    /// <summary>Somebody was the first in the zone to identify a cross.</summary>
    Identified,
}

/// <summary>A line of a park's journal. What doesn't belong to its sort is null.</summary>
/// <param name="What">What it tells of.</param>
/// <param name="At">When. For a dry spell its beginning, and for care the end of its week.</param>
public sealed record ParkEntry(ParkEntryKind What, DateTimeOffset At)
{
    /// <summary>The kind that flowered or showed the trait, or null if that was a cross.</summary>
    public KindName? Kind { get; init; }

    /// <summary>What the cross is called, or null.</summary>
    public string? Cross { get; init; }

    /// <summary>The trait's code.</summary>
    public string? Trait { get; init; }

    /// <summary>When the dry spell ended, or null while it lasts.</summary>
    public DateTimeOffset? EndedAt { get; init; }

    /// <summary>The Monday of the week of care.</summary>
    public DateOnly? Week { get; init; }

    /// <summary>The names of those who cared or identified it and let theirs be shown, in the order of the alphabet.</summary>
    public IReadOnlyList<string> Names { get; init; } = [];

    /// <summary>How many others did.</summary>
    public int Others { get; init; }
}
