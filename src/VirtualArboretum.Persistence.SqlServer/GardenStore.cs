using System.Data;
using Microsoft.Data.SqlClient;
using VirtualArboretum.Plant.Core;

using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>What is around the plant: the gardener, the seeds on offer, past plants and their history. Changes no plant.</summary>
public sealed class GardenStore
{
    private readonly string _connectionString;

    /// <param name="connectionString">The project's database.</param>
    public GardenStore(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
    }

    /// <summary>Stops a host that doesn't fit the database, such as when a migration is missing: the codes must match the lookup tables
    /// (ADR 0011).</summary>
    /// <exception cref="InvalidOperationException">It doesn't fit.</exception>
    public async Task CheckDatabaseAsync(CancellationToken cancellationToken = default)
    {
        await CheckAsync("SELECT code FROM dbo.life_stage;", "life stages", Enum.GetValues<LifeStage>().Select(LifeStageCodes.ToCode));
        await CheckAsync("SELECT code FROM dbo.care_action;", "care actions", CareCodes.All);
        await CheckAsync("SELECT code FROM dbo.notice_kind;", "notice kinds", NoticeText.Kinds);

        if ((await Work.ReadAsync(_connectionString, "SELECT COL_LENGTH('dbo.plant', 'name');", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database's plants have no name column. Has every migration been applied?");
        }

        if ((await Work.ReadAsync(
            _connectionString, "SELECT OBJECT_ID('dbo.plant_note') + OBJECT_ID('dbo.guess_kind');", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database has no tables for notes or guesses about plants. Has every migration been applied?");
        }

        if ((await Work.ReadAsync(_connectionString, "SELECT OBJECT_ID('dbo.plant_spot');", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database has no table for where plants are. Has every migration been applied?");
        }

        if ((await Work.ReadAsync(_connectionString, "SELECT OBJECT_ID('dbo.garden_place');", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database has no table for the places in a garden. Has every migration been applied?");
        }

        await CheckAsync("SELECT code FROM dbo.garden_place;", "places in a garden", GardenPlace.All.Select(place => place.Code));
        await CheckAsync("SELECT code FROM dbo.guess_kind;", "kinds of guesses", GuessStore.KindCodes);
        await CheckAsync("SELECT code FROM dbo.spot;", "spots", SpotCodes.All);

        async Task CheckAsync(string sql, string what, IEnumerable<string> expected)
        {
            var stored = await Work.ReadAsync(_connectionString, sql, reader => reader.GetString(0), cancellationToken);
            if (!expected.ToHashSet().SetEquals(stored))
            {
                throw new InvalidOperationException(
                    $"The database's {what} are {string.Join(", ", stored)}, but the program expects {string.Join(", ", expected)}. Has every migration been applied?");
            }
        }
    }

    /// <summary>Fails if the database can't be reached or read.</summary>
    public Task PingAsync(CancellationToken cancellationToken = default) =>
        Work.ReadAsync(_connectionString, "SELECT MIN(gardener_id) FROM dbo.gardener;", _ => 0, cancellationToken);

    /// <summary>The one gardener of Phase 1, added the first time.</summary>
    public async Task<long> GetOrAddGardenerAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var command = work.Command("""
            INSERT dbo.gardener (display_name)
            SELECT N'Gardener'
            WHERE NOT EXISTS (SELECT 1 FROM dbo.gardener WITH (UPDLOCK, HOLDLOCK));

            SELECT MIN(gardener_id) FROM dbo.gardener;
            """);
        var gardenerId = (long)(await command.ExecuteScalarAsync(cancellationToken))!;
        await work.CommitAsync(cancellationToken);
        return gardenerId;
    }


    /// <summary>The plants in the garden, alive or dead, as last saved.</summary>
    public Task<List<PlantSummary>> ListGardenAsync(long gardenerId, CancellationToken cancellationToken = default) =>
        ReadSummariesAsync("p.gardener_id = @gardener_id AND p.place_code IS NOT NULL", cancellationToken, ("@gardener_id", gardenerId));

    /// <summary>The plants that were cleared from the garden, the last to have lived first.</summary>
    public Task<List<PlantSummary>> ListPastPlantsAsync(long gardenerId, CancellationToken cancellationToken = default) =>
        ReadSummariesAsync("p.gardener_id = @gardener_id AND p.cleared_at IS NOT NULL", cancellationToken, ("@gardener_id", gardenerId));

    /// <summary>Every plant the gardener ever planted, as last saved.</summary>
    public Task<List<PlantSummary>> ListAllAsync(long gardenerId, CancellationToken cancellationToken = default) =>
        ReadSummariesAsync("p.gardener_id = @gardener_id", cancellationToken, ("@gardener_id", gardenerId));

    /// <summary>One of the gardener's plants as last saved, or null if they have no such plant.</summary>
    public async Task<PlantSummary?> FindPlantAsync(long gardenerId, Guid publicId, CancellationToken cancellationToken = default) =>
        (await ReadSummariesAsync(
            "p.gardener_id = @gardener_id AND p.public_id = @public_id", cancellationToken, ("@gardener_id", gardenerId), ("@public_id", publicId)))
        .FirstOrDefault();

    /// <summary>Names one of the gardener's plants, or takes its name away. False if they have no such plant.</summary>
    /// <remarks>A name changes nothing about how the plant lives, so there is nothing to catch up first.</remarks>
    public async Task<bool> RenamePlantAsync(long gardenerId, Guid publicId, string? name, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var update = work.Command("UPDATE dbo.plant SET name = @name WHERE gardener_id = @gardener_id AND public_id = @public_id;");
        update.Parameters.Add("@name", SqlDbType.NVarChar, 40).Value = (object?)name ?? DBNull.Value;
        update.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        update.Parameters.Add("@public_id", SqlDbType.UniqueIdentifier).Value = publicId;
        var isFound = await update.ExecuteNonQueryAsync(cancellationToken) == 1;
        await work.CommitAsync(cancellationToken);
        return isFound;
    }

    /// <summary>
    /// What happened to a plant and what was done for it, newest first. Null if the gardener has no such plant.
    /// </summary>
    /// <remarks>
    /// Care counts from the start of its hour, where events are dated, so within an hour care comes before what it led to.
    /// </remarks>
    public async Task<IReadOnlyList<HistoryEntry>?> ReadHistoryAsync(long gardenerId, Guid publicId, CancellationToken cancellationToken = default)
    {
        if (await FindPlantAsync(gardenerId, publicId, cancellationToken) is not { } plant)
        {
            return null;
        }

        var events = await Work.ReadAsync(
            _connectionString,
            """
            SELECT e.occurred_at, e.kind, CAST(e.detail AS nvarchar(max))
            FROM dbo.plant_event AS e JOIN dbo.plant AS p ON p.plant_id = e.plant_id
            WHERE p.public_id = @public_id
            ORDER BY e.occurred_at, e.plant_event_id;
            """,
            reader => new HistoryEntry(reader.GetDateTimeOffset(0), new PlantEvent(reader.GetDateTimeOffset(0), reader.GetString(1), Work.TextOrNull(reader, 2)), null),
            cancellationToken,
            ("@public_id", publicId));
        var care = await Work.ReadAsync(
            _connectionString,
            """
            SELECT c.occurred_at, c.action, CAST(c.parameters AS nvarchar(max))
            FROM dbo.care_event AS c JOIN dbo.plant AS p ON p.plant_id = c.plant_id
            WHERE p.public_id = @public_id
            ORDER BY c.occurred_at, c.care_event_id;
            """,
            reader => new HistoryEntry(reader.GetDateTimeOffset(0), null, CareCodes.Read(reader.GetString(1), Work.TextOrNull(reader, 2))),
            cancellationToken,
            ("@public_id", publicId));

        // Outdoors to outdoors is a change of place. Which hexagon isn't told.
        var moves = await Work.ReadAsync(
            _connectionString,
            """
            SELECT s.moved_at, s.spot_code, LAG(s.spot_code) OVER (ORDER BY s.since), IIF(s.since = p.planted_at, 1, 0)
            FROM dbo.plant_spot AS s JOIN dbo.plant AS p ON p.plant_id = s.plant_id
            WHERE p.public_id = @public_id
            ORDER BY s.since;
            """,
            reader =>
            {
                var (at, to) = (reader.GetDateTimeOffset(0), reader.GetString(1));
                var kind = Work.TextOrNull(reader, 2) == to ? HistoryEntry.PlaceChanged
                    : reader.GetInt32(3) == 1 ? HistoryEntry.PlantedIn
                    : HistoryEntry.Moved;
                return new HistoryEntry(at, new PlantEvent(at, kind, $$"""{"to":"{{to}}"}"""), null);
            },
            cancellationToken,
            ("@public_id", publicId));

        HistoryEntry[] end = plant.TakenOutAt is { } takenOutAt ? [new HistoryEntry(takenOutAt, new PlantEvent(takenOutAt, HistoryEntry.TakenOut), null)] : [];

        // OrderBy keeps the order of equals, so each log stays in its own order.
        return [.. moves.Concat(care).Concat(events).Concat(end).OrderBy(entry => StepGrid.AtOrBefore(entry.OccurredAt)).Reverse()];
    }

    private Task<List<PlantSummary>> ReadSummariesAsync(string where, CancellationToken cancellationToken, params (string Name, object Value)[] parameters) =>
        Work.ReadAsync(
            _connectionString,
            $"""
            SELECT p.public_id, p.planted_at, p.stage, p.is_alive, died.occurred_at, JSON_VALUE(died.detail, '$.cause'), p.name, f.code, f.name,
                   p.place_code, p.cleared_at
            FROM dbo.plant AS p
            LEFT JOIN dbo.founder AS f ON f.genome_id = p.genome_id
            LEFT JOIN dbo.plant_event AS died ON died.plant_id = p.plant_id AND died.kind = '{PlantEventKinds.Died}'
            WHERE {where}
            ORDER BY ISNULL(died.occurred_at, p.cleared_at) DESC, p.plant_id DESC;
            """,
            reader => new PlantSummary(
                reader.GetGuid(0),
                reader.GetDateTimeOffset(1),
                LifeStageCodes.FromCode(reader.GetString(2)),
                reader.GetBoolean(3),
                reader.IsDBNull(4) ? null : reader.GetDateTimeOffset(4),
                Work.TextOrNull(reader, 5),
                Work.TextOrNull(reader, 6),
                Work.TextOrNull(reader, 7),
                Work.TextOrNull(reader, 8),
                Work.TextOrNull(reader, 9) is { } place ? GardenPlace.FromCode(place) : null,
                reader.IsDBNull(10) ? null : reader.GetDateTimeOffset(10)),
            cancellationToken,
            parameters);
}

/// <summary>A plant in a list, as last saved.</summary>
/// <param name="PublicId">Names the plant outside the database.</param>
/// <param name="PlantedAt">When its life started.</param>
/// <param name="Stage">How far it is, or got.</param>
/// <param name="IsAlive">False once dead.</param>
/// <param name="DiedAt">When it died, if it did.</param>
/// <param name="CauseOfDeath"><c>neglect</c>, <c>frost</c> or <c>old_age</c>, if it died.</param>
/// <param name="Name">What the gardener calls it, or null.</param>
/// <param name="FounderCode">Which founder it was grown from, or null if from none.</param>
/// <param name="FounderName">That founder's common name.</param>
/// <param name="Place">Where it stands, or null once it was cleared.</param>
/// <param name="ClearedAt">When it was, or null.</param>
public sealed record PlantSummary(
    Guid PublicId, DateTimeOffset PlantedAt, LifeStage Stage, bool IsAlive, DateTimeOffset? DiedAt, string? CauseOfDeath, string? Name,
    string? FounderCode, string? FounderName, GardenPlace? Place, DateTimeOffset? ClearedAt)
{
    /// <summary>When it was taken out alive, or null.</summary>
    public DateTimeOffset? TakenOutAt => IsAlive ? ClearedAt : null;
}

/// <summary>One line of a plant's history: something that happened, or something the gardener did.</summary>
public sealed record HistoryEntry(DateTimeOffset OccurredAt, PlantEvent? Event, CareAction? Care)
{
    /// <summary>The seed was planted in the spot in the detail. Not in the log of events, like those below.</summary>
    public const string PlantedIn = "planted_in";

    /// <summary>The gardener moved the plant; the detail says to which spot.</summary>
    public const string Moved = "moved";

    /// <summary>The gardener changed their place, and the plant outdoors went with it.</summary>
    public const string PlaceChanged = "place_changed";

    /// <summary>The gardener took the plant out alive.</summary>
    public const string TakenOut = "taken_out";
}
