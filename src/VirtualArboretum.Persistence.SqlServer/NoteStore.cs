using System.Data;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>The gardener's own notes about their plants, living and dead (ADR 0028).</summary>
public sealed class NoteStore
{
    /// <summary>The most characters a note can have, as in <c>dbo.plant_note</c>.</summary>
    public const int LongestNote = 1000;

    private readonly string _connectionString;
    private readonly TimeProvider _clock;

    /// <param name="connectionString">The project's database.</param>
    /// <param name="clock">World time.</param>
    public NoteStore(string connectionString, TimeProvider clock)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentNullException.ThrowIfNull(clock);
        (_connectionString, _clock) = (connectionString, clock);
    }

    /// <summary>The notes about one of the gardener's plants, newest first.</summary>
    public Task<List<PlantNote>> ListAsync(long gardenerId, Guid plantId, CancellationToken cancellationToken = default) => Work.ReadAsync(
        _connectionString,
        """
        SELECT n.public_id, n.body, n.written_at, n.edited_at
        FROM dbo.plant_note AS n JOIN dbo.plant AS p ON p.plant_id = n.plant_id
        WHERE p.gardener_id = @gardener_id AND p.public_id = @plant_id
        ORDER BY n.written_at DESC, n.plant_note_id DESC;
        """,
        reader => new PlantNote(
            reader.GetGuid(0), reader.GetString(1), reader.GetDateTimeOffset(2), reader.IsDBNull(3) ? null : reader.GetDateTimeOffset(3)),
        cancellationToken,
        ("@gardener_id", gardenerId),
        ("@plant_id", plantId));

    /// <summary>
    /// Adds a note. One that was already added, because the answer got lost, takes the text sent last. False if the
    /// gardener has no such plant, or the id belongs to a note about another.
    /// </summary>
    /// <param name="gardenerId">Whose plant it is.</param>
    /// <param name="plantId">The plant.</param>
    /// <param name="noteId">Made up by the page for each new note.</param>
    /// <param name="text">What it says.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public Task<bool> AddAsync(long gardenerId, Guid plantId, Guid noteId, string text, CancellationToken cancellationToken = default) => ChangeAsync(
        """
        DECLARE @plant bigint = (SELECT plant_id FROM dbo.plant WHERE gardener_id = @gardener_id AND public_id = @plant_id);

        UPDATE dbo.plant_note WITH (UPDLOCK, HOLDLOCK) SET body = @body WHERE public_id = @note_id AND plant_id = @plant;

        IF @@ROWCOUNT = 1
            SELECT 1;
        ELSE
            INSERT dbo.plant_note (public_id, plant_id, body, written_at)
            OUTPUT 1
            SELECT @note_id, @plant, @body, @now
            WHERE @plant IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.plant_note WHERE public_id = @note_id);
        """,
        gardenerId, plantId, noteId, text, cancellationToken);

    /// <summary>Changes what a note says. False if the gardener has no such note.</summary>
    public Task<bool> EditAsync(long gardenerId, Guid plantId, Guid noteId, string text, CancellationToken cancellationToken = default) => ChangeAsync(
        """
        UPDATE n
        SET body = @body, edited_at = @now
        OUTPUT 1
        FROM dbo.plant_note AS n JOIN dbo.plant AS p ON p.plant_id = n.plant_id
        WHERE n.public_id = @note_id AND p.gardener_id = @gardener_id AND p.public_id = @plant_id;
        """,
        gardenerId, plantId, noteId, text, cancellationToken);

    /// <summary>Deletes a note for good. False if the gardener has no such note.</summary>
    public Task<bool> DeleteAsync(long gardenerId, Guid plantId, Guid noteId, CancellationToken cancellationToken = default) => ChangeAsync(
        """
        DELETE n
        OUTPUT 1
        FROM dbo.plant_note AS n JOIN dbo.plant AS p ON p.plant_id = n.plant_id
        WHERE n.public_id = @note_id AND p.gardener_id = @gardener_id AND p.public_id = @plant_id;
        """,
        gardenerId, plantId, noteId, text: null, cancellationToken);

    // Each statement answers with a row if it changed something.
    private async Task<bool> ChangeAsync(
        string sql, long gardenerId, Guid plantId, Guid noteId, string? text, CancellationToken cancellationToken)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var change = work.Command(sql);
        change.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        change.Parameters.Add("@plant_id", SqlDbType.UniqueIdentifier).Value = plantId;
        change.Parameters.Add("@note_id", SqlDbType.UniqueIdentifier).Value = noteId;
        change.Parameters.Add("@body", SqlDbType.NVarChar, LongestNote).Value = (object?)text ?? DBNull.Value;
        Work.AddTime(change, "@now", _clock.GetUtcNow());
        var isChanged = await change.ExecuteScalarAsync(cancellationToken) is not null;
        await work.CommitAsync(cancellationToken);
        return isChanged;
    }
}

/// <summary>Something the gardener wrote about a plant.</summary>
/// <param name="Id">Names the note outside the database.</param>
/// <param name="Text">What it says, which can have several lines.</param>
/// <param name="WrittenAt">When it was written.</param>
/// <param name="EditedAt">When it was last changed, or null.</param>
public sealed record PlantNote(Guid Id, string Text, DateTimeOffset WrittenAt, DateTimeOffset? EditedAt);
