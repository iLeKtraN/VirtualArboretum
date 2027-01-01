using System.Data;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>What there is to see in the gardener's region for two weeks, and what they noted of it (docs/spec/phase-4.md, M9).</summary>
public sealed class SightingStore
{
    private readonly string _connectionString;
    private readonly FindStore _wild;
    private readonly Sightings _sightings;
    private readonly TimeProvider _clock;

    /// <param name="connectionString">The project's database.</param>
    /// <param name="wild">What knows the gardener's region and what grows there.</param>
    /// <param name="sightings">What there is to see in each season.</param>
    /// <param name="clock">World time.</param>
    public SightingStore(string connectionString, FindStore wild, Sightings sightings, TimeProvider clock)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentNullException.ThrowIfNull(wild);
        ArgumentNullException.ThrowIfNull(sightings);
        ArgumentNullException.ThrowIfNull(clock);
        (_connectionString, _wild, _sightings, _clock) = (connectionString, wild, sightings, clock);
    }

    /// <summary>What there is to see now. Null most of the time, without a place, and while the region isn't open.</summary>
    public async Task<SeenSighting?> LookAsync(long gardenerId, CancellationToken cancellationToken = default)
    {
        if (await FindAsync(gardenerId, cancellationToken) is not { } now)
        {
            return null;
        }

        var flora = await _wild.ReadFloraAsync(cancellationToken);
        var isNoted = (await Work.ReadAsync(
            _connectionString,
            "SELECT region_code FROM dbo.sighting_note WHERE gardener_id = @gardener_id AND week_start = DATEADD(DAY, @week, CAST('00010101' AS date));",
            reader => reader.GetString(0),
            cancellationToken,
            ("@gardener_id", gardenerId),
            ("@week", (long)now.Start.DayNumber))).Contains(now.Region.Region.Code);
        return new SeenSighting(
            now.Sighting, await _wild.NameKindAsync(now.Sighting.Founder, cancellationToken), now.Park, now.Region.StartOf(now.Start), now.Region.StartOf(now.End),
            [.. flora.Show(now.Sighting, now.Region, now.Start)], isNoted);
    }

    /// <summary>Notes what there is to see now in the gardener's journal, or changes what they wrote about it. False if there is nothing.</summary>
    /// <param name="gardenerId">Whose journal.</param>
    /// <param name="text">What they write about it, or null for nothing.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<bool> NoteAsync(long gardenerId, string? text, CancellationToken cancellationToken = default)
    {
        if (await FindAsync(gardenerId, cancellationToken) is not { } now)
        {
            return false;
        }

        return await ChangeAsync(
            """
            UPDATE dbo.sighting_note WITH (UPDLOCK, HOLDLOCK) SET body = @body
            WHERE gardener_id = @gardener_id AND region_code = @region_code AND week_start = @week;

            IF @@ROWCOUNT = 0
                INSERT dbo.sighting_note (gardener_id, region_code, week_start, sighting_code, name, region_name, park_name, body, noted_at)
                VALUES (@gardener_id, @region_code, @week, @code, @name, @region_name, @park_name, @body, @now);
            SELECT 1;
            """,
            gardenerId,
            text,
            change =>
            {
                change.Parameters.Add("@region_code", SqlDbType.Char, 15).Value = now.Region.Region.Code;
                change.Parameters.Add("@week", SqlDbType.Date).Value = now.Start;
                change.Parameters.Add("@code", SqlDbType.VarChar, 32).Value = now.Sighting.Code;
                change.Parameters.Add("@name", SqlDbType.NVarChar, 100).Value = now.Sighting.Name;
                change.Parameters.Add("@region_name", SqlDbType.NVarChar, 100).Value = now.Region.Name;
                change.Parameters.Add("@park_name", SqlDbType.NVarChar, 200).Value = now.Park.Name;
                Work.AddTime(change, "@now", _clock.GetUtcNow());
            },
            cancellationToken);
    }

    /// <summary>Changes what the gardener wrote about a sighting, also one long gone. False if they noted no such one.</summary>
    public Task<bool> EditAsync(long gardenerId, Guid noteId, string? text, CancellationToken cancellationToken = default) => ChangeAsync(
        "UPDATE dbo.sighting_note SET body = @body OUTPUT 1 WHERE gardener_id = @gardener_id AND public_id = @note_id;",
        gardenerId, text, change => change.Parameters.Add("@note_id", SqlDbType.UniqueIdentifier).Value = noteId, cancellationToken);

    /// <summary>Takes a sighting out of the journal for good. False if the gardener noted no such one.</summary>
    public Task<bool> DeleteAsync(long gardenerId, Guid noteId, CancellationToken cancellationToken = default) => ChangeAsync(
        "DELETE dbo.sighting_note OUTPUT 1 WHERE gardener_id = @gardener_id AND public_id = @note_id;",
        gardenerId, text: null, change => change.Parameters.Add("@note_id", SqlDbType.UniqueIdentifier).Value = noteId, cancellationToken);

    /// <summary>The sightings that the gardener noted, the newest first.</summary>
    public Task<List<SightingNote>> ListAsync(long gardenerId, CancellationToken cancellationToken = default) => Work.ReadAsync(
        _connectionString,
        """
        SELECT public_id, sighting_code, name, region_name, park_name, week_start, noted_at, body
        FROM dbo.sighting_note
        WHERE gardener_id = @gardener_id
        ORDER BY week_start DESC, sighting_note_id DESC;
        """,
        reader => new SightingNote(
            reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetFieldValue<DateOnly>(5),
            reader.GetDateTimeOffset(6), Work.TextOrNull(reader, 7)),
        cancellationToken,
        ("@gardener_id", gardenerId));

    /// <summary>Tells the gardener what there is to see, once, in the list only: it never goes to a device (M9).</summary>
    public async Task TellAsync(long gardenerId, CancellationToken cancellationToken = default)
    {
        if (await FindAsync(gardenerId, cancellationToken) is not { } now)
        {
            return;
        }

        var since = now.Region.StartOf(now.Start);
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using (var find = work.Command("SELECT TOP (1) 1 FROM dbo.notice WHERE gardener_id = @gardener_id AND kind_code = @kind_code AND occurred_at = @since;"))
        {
            find.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
            find.Parameters.Add("@kind_code", SqlDbType.VarChar, 32).Value = NoticeText.Sighting;
            Work.AddTime(find, "@since", since);
            if (await find.ExecuteScalarAsync(cancellationToken) is not null)
            {
                return;
            }
        }

        await NoticeWriter.WriteAsync(
            work, gardenerId, source: null, since, NoticeText.SightingAt(now.Sighting, now.Park.Name, now.End.AddDays(-1)), canPush: false, _clock.GetUtcNow(), cancellationToken);
        await work.CommitAsync(cancellationToken);
    }

    private async Task<Current?> FindAsync(long gardenerId, CancellationToken cancellationToken)
    {
        if (await _wild.FindRegionAsync(gardenerId, cancellationToken) is not { } region)
        {
            return null;
        }

        var week = region.WeekAt(_clock.GetUtcNow());
        var (sighting, start) = _sightings.Of(region, week);
        var end = start.AddDays(Sightings.Days);
        return start <= week && week < end ? new Current(sighting, region, WildFlora.ParkOf(region, start), start, end) : null;
    }

    private async Task<bool> ChangeAsync(
        string sql, long gardenerId, string? text, Action<Microsoft.Data.SqlClient.SqlCommand> add, CancellationToken cancellationToken)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var change = work.Command(sql);
        change.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        change.Parameters.Add("@body", SqlDbType.NVarChar, NoteStore.LongestNote).Value = (object?)text ?? DBNull.Value;
        add(change);
        var isChanged = await change.ExecuteScalarAsync(cancellationToken) is not null;
        await work.CommitAsync(cancellationToken);
        return isChanged;
    }

    private sealed record Current(Sighting Sighting, RegionParks Region, Park Park, DateOnly Start, DateOnly End);
}

/// <summary>A sighting as it can be seen.</summary>
/// <param name="Sighting">Which it is.</param>
/// <param name="Kind">The kind that grows there.</param>
/// <param name="Park">Where.</param>
/// <param name="StartedAt">When it began.</param>
/// <param name="EndsAt">When it is over.</param>
/// <param name="Plants">How its plants look.</param>
/// <param name="IsNoted">Whether the gardener has it in their journal.</param>
public sealed record SeenSighting(
    Sighting Sighting, KindName Kind, Park Park, DateTimeOffset StartedAt, DateTimeOffset EndsAt, IReadOnlyList<(PlantLooks Looks, PlantDna Dna)> Plants, bool IsNoted);

/// <summary>A sighting in the gardener's journal.</summary>
/// <param name="Id">Names it outside the database.</param>
/// <param name="Code">Which it was.</param>
/// <param name="Name">What it was called.</param>
/// <param name="Region">What the region was called.</param>
/// <param name="Park">What the park was called.</param>
/// <param name="StartedOn">The Monday on which it began.</param>
/// <param name="NotedAt">When it was noted.</param>
/// <param name="Text">What the gardener wrote about it, or null.</param>
public sealed record SightingNote(Guid Id, string Code, string Name, string Region, string Park, DateOnly StartedOn, DateTimeOffset NotedAt, string? Text);
