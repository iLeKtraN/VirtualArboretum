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

    /// <summary>Stops a host whose codes differ from the database's lookup tables, such as when a migration is missing (ADR 0011).</summary>
    /// <exception cref="InvalidOperationException">They differ.</exception>
    public async Task CheckCodesAsync(CancellationToken cancellationToken = default)
    {
        await CheckAsync("SELECT code FROM dbo.life_stage;", "life stages", Enum.GetValues<LifeStage>().Select(LifeStageCodes.ToCode));
        await CheckAsync("SELECT code FROM dbo.care_action;", "care actions", CareCodes.All);

        async Task CheckAsync(string sql, string what, IEnumerable<string> expected)
        {
            var stored = await ReadAsync(sql, reader => reader.GetString(0), cancellationToken);
            if (!expected.ToHashSet().SetEquals(stored))
            {
                throw new InvalidOperationException(
                    $"The database's {what} are {string.Join(", ", stored)}, but the program expects {string.Join(", ", expected)}. Has every migration been applied?");
            }
        }
    }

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

    /// <summary>
    /// The seeds a gardener can plant. Their descriptions are left out: they are notes for designers and give away
    /// hidden traits.
    /// </summary>
    public Task<List<FounderSeed>> ListFoundersAsync(CancellationToken cancellationToken = default) => ReadAsync(
        "SELECT code, name FROM dbo.founder ORDER BY sort_order;",
        reader => new FounderSeed(reader.GetString(0), reader.GetString(1)),
        cancellationToken);

    /// <summary>The gardener's newest plant, alive or dead, or null if they never planted one.</summary>
    public async Task<Guid?> FindCurrentPlantAsync(long gardenerId, CancellationToken cancellationToken = default)
    {
        var found = await ReadAsync(
            "SELECT TOP (1) public_id FROM dbo.plant WHERE gardener_id = @gardener_id ORDER BY plant_id DESC;",
            reader => reader.GetGuid(0),
            cancellationToken,
            ("@gardener_id", gardenerId));
        return found.Count > 0 ? found[0] : null;
    }

    /// <summary>The gardener's dead plants, newest first. One that died since it was last seen is not known to be dead yet.</summary>
    public Task<List<PlantSummary>> ListPastPlantsAsync(long gardenerId, CancellationToken cancellationToken = default) =>
        ReadSummariesAsync("p.gardener_id = @gardener_id AND p.is_alive = 0", cancellationToken, ("@gardener_id", gardenerId));

    /// <summary>One of the gardener's plants as last saved, or null if they have no such plant.</summary>
    public async Task<PlantSummary?> FindPlantAsync(long gardenerId, Guid publicId, CancellationToken cancellationToken = default) =>
        (await ReadSummariesAsync(
            "p.gardener_id = @gardener_id AND p.public_id = @public_id", cancellationToken, ("@gardener_id", gardenerId), ("@public_id", publicId)))
        .FirstOrDefault();

    /// <summary>
    /// What happened to a plant and what was done for it, newest first. Null if the gardener has no such plant.
    /// </summary>
    /// <remarks>
    /// Care counts from the start of its hour, where events are dated, so within an hour care comes before what it led to.
    /// </remarks>
    public async Task<IReadOnlyList<HistoryEntry>?> ReadHistoryAsync(long gardenerId, Guid publicId, CancellationToken cancellationToken = default)
    {
        if (await FindPlantAsync(gardenerId, publicId, cancellationToken) is null)
        {
            return null;
        }

        var events = await ReadAsync(
            """
            SELECT e.occurred_at, e.kind, CAST(e.detail AS nvarchar(max))
            FROM dbo.plant_event AS e JOIN dbo.plant AS p ON p.plant_id = e.plant_id
            WHERE p.public_id = @public_id
            ORDER BY e.occurred_at, e.plant_event_id;
            """,
            reader => new HistoryEntry(reader.GetDateTimeOffset(0), new PlantEvent(reader.GetDateTimeOffset(0), reader.GetString(1), TextOrNull(reader, 2)), null),
            cancellationToken,
            ("@public_id", publicId));
        var care = await ReadAsync(
            """
            SELECT c.occurred_at, c.action, CAST(c.parameters AS nvarchar(max))
            FROM dbo.care_event AS c JOIN dbo.plant AS p ON p.plant_id = c.plant_id
            WHERE p.public_id = @public_id
            ORDER BY c.occurred_at, c.care_event_id;
            """,
            reader => new HistoryEntry(reader.GetDateTimeOffset(0), null, CareCodes.Read(reader.GetString(1), TextOrNull(reader, 2))),
            cancellationToken,
            ("@public_id", publicId));

        // OrderBy keeps the order of equals, so each log stays in its own order.
        return [.. care.Concat(events).OrderBy(entry => StepGrid.AtOrBefore(entry.OccurredAt)).Reverse()];
    }

    private Task<List<PlantSummary>> ReadSummariesAsync(string where, CancellationToken cancellationToken, params (string Name, object Value)[] parameters) =>
        ReadAsync(
            $"""
            SELECT p.public_id, p.planted_at, p.stage, p.is_alive, died.occurred_at, JSON_VALUE(died.detail, '$.cause')
            FROM dbo.plant AS p
            LEFT JOIN dbo.plant_event AS died ON died.plant_id = p.plant_id AND died.kind = '{PlantEventKinds.Died}'
            WHERE {where}
            ORDER BY p.plant_id DESC;
            """,
            reader => new PlantSummary(
                reader.GetGuid(0),
                reader.GetDateTimeOffset(1),
                LifeStageCodes.FromCode(reader.GetString(2)),
                reader.GetBoolean(3),
                reader.IsDBNull(4) ? null : reader.GetDateTimeOffset(4),
                TextOrNull(reader, 5)),
            cancellationToken,
            parameters);

    private static string? TextOrNull(SqlDataReader reader, int column) => reader.IsDBNull(column) ? null : reader.GetString(column);

    private async Task<List<T>> ReadAsync<T>(
        string sql, Func<SqlDataReader, T> read, CancellationToken cancellationToken, params (string Name, object Value)[] parameters)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.Add(name, value is Guid ? SqlDbType.UniqueIdentifier : SqlDbType.BigInt).Value = value;
        }

        var rows = new List<T>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(read(reader));
        }

        return rows;
    }
}

/// <summary>A seed on offer.</summary>
public sealed record FounderSeed(string Code, string Name);

/// <summary>A plant in a list, as last saved.</summary>
/// <param name="PublicId">Names the plant outside the database.</param>
/// <param name="PlantedAt">When its life started.</param>
/// <param name="Stage">How far it is, or got.</param>
/// <param name="IsAlive">False once dead.</param>
/// <param name="DiedAt">When it died, if it did.</param>
/// <param name="CauseOfDeath"><c>neglect</c> or <c>old_age</c>, if it died.</param>
public sealed record PlantSummary(Guid PublicId, DateTimeOffset PlantedAt, LifeStage Stage, bool IsAlive, DateTimeOffset? DiedAt, string? CauseOfDeath);

/// <summary>One line of a plant's history: something that happened, or something the gardener did.</summary>
public sealed record HistoryEntry(DateTimeOffset OccurredAt, PlantEvent? Event, CareAction? Care);
