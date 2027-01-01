using System.Data;
using System.Text.Json;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>A gardener's notices and which ones they want (ADR 0016). <see cref="PlantStore"/> writes those about plants.</summary>
public sealed class NoticeStore
{
    private static readonly TimeSpan BackupReminder = TimeSpan.FromDays(7);

    private readonly string _connectionString;
    private readonly string _channels; // email joins these once it is built

    /// <param name="connectionString">The project's database.</param>
    /// <param name="hasPush">Whether the host can send to devices. If not, that isn't offered.</param>
    public NoticeStore(string connectionString, bool hasPush = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
        _channels = hasPush ? "'in_app', 'web_push'" : "'in_app'";
    }

    /// <summary>The newest notices that weren't dismissed, newest first, and how many of all of them are unread.</summary>
    /// <param name="gardenerId">Whose.</param>
    /// <param name="limit">How many to read at most.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<NoticeList> ListAsync(long gardenerId, int limit, CancellationToken cancellationToken = default)
    {
        // The count comes with each row, so it always fits the list.
        var rows = await Work.ReadAsync(
            _connectionString,
            """
            SELECT TOP (@limit) n.public_id, n.kind_code, n.level_code, n.title, n.body, n.occurred_at, p.public_id,
                   CAST(IIF(n.read_at IS NULL, 0, 1) AS bit), COUNT(IIF(n.read_at IS NULL, 1, NULL)) OVER (),
                   flower.public_id, f.looks
            FROM dbo.notice AS n
            LEFT JOIN dbo.plant AS p ON p.plant_id = n.plant_id
            LEFT JOIN dbo.shown_flower AS f ON f.notice_id = n.notice_id
            LEFT JOIN dbo.plant AS flower WITH (FORCESEEK) ON flower.plant_id = f.plant_id
            WHERE n.gardener_id = @gardener_id AND n.in_app = 1 AND n.dismissed_at IS NULL
            ORDER BY n.notice_id DESC;
            """,
            reader => (
                Unread: reader.GetInt32(8),
                Notice: new Notice(
                    reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4),
                    reader.GetDateTimeOffset(5), reader.IsDBNull(6) ? null : reader.GetGuid(6), reader.GetBoolean(7),
                    reader.IsDBNull(9) ? null : new NoticeFlower(reader.GetGuid(9), JsonSerializer.Deserialize<JsonElement>(reader.GetString(10))))),
            cancellationToken,
            ("@gardener_id", gardenerId),
            ("@limit", (long)limit));
        return new NoticeList(rows.Count > 0 ? rows[0].Unread : 0, rows.ConvertAll(row => row.Notice));
    }

    /// <summary>
    /// Marks a notice and every older one as read. Naming the newest one the gardener saw keeps one that arrived since
    /// unread. False if they have no such notice.
    /// </summary>
    public async Task<bool> MarkReadAsync(long gardenerId, Guid newestSeen, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var update = work.Command("""
            DECLARE @notice_id bigint = (SELECT notice_id FROM dbo.notice WHERE gardener_id = @gardener_id AND public_id = @public_id);

            UPDATE dbo.notice
            SET read_at = TODATETIMEOFFSET(SYSUTCDATETIME(), 0)
            WHERE gardener_id = @gardener_id AND notice_id <= @notice_id AND read_at IS NULL;

            SELECT @notice_id;
            """);
        update.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        update.Parameters.Add("@public_id", SqlDbType.UniqueIdentifier).Value = newestSeen;
        var isFound = await update.ExecuteScalarAsync(cancellationToken) is long;
        await work.CommitAsync(cancellationToken);
        return isFound;
    }

    /// <summary>Takes a notice off the list. False if the gardener has no such notice.</summary>
    public async Task<bool> DismissAsync(long gardenerId, Guid publicId, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var update = work.Command("""
            UPDATE dbo.notice
            SET dismissed_at = COALESCE(dismissed_at, TODATETIMEOFFSET(SYSUTCDATETIME(), 0))
            WHERE gardener_id = @gardener_id AND public_id = @public_id;
            """);
        update.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        update.Parameters.Add("@public_id", SqlDbType.UniqueIdentifier).Value = publicId;
        var isFound = await update.ExecuteNonQueryAsync(cancellationToken) == 1;
        await work.CommitAsync(cancellationToken);
        return isFound;
    }

    /// <summary>
    /// Tells the gardener that backups have stopped, unless they were told since the last good one and less than 7 days ago
    /// (ADR 0027). <see cref="PushStore"/> finds what is to be sent.
    /// </summary>
    /// <param name="gardenerId">Whom to tell.</param>
    /// <param name="lastGood">When the last good backup was made, or null if there never was one.</param>
    /// <param name="now">World time.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task TellBackupsStoppedAsync(long gardenerId, DateTimeOffset? lastGood, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using (var find = work.Command("""
            SELECT TOP (1) 1 FROM dbo.notice
            WHERE gardener_id = @gardener_id AND kind_code = @kind_code AND occurred_at > @told_since;
            """))
        {
            find.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
            find.Parameters.Add("@kind_code", SqlDbType.VarChar, 32).Value = NoticeText.BackupFailed;
            var reminder = now - BackupReminder;
            Work.AddTime(find, "@told_since", lastGood > reminder ? lastGood : reminder);
            if (await find.ExecuteScalarAsync(cancellationToken) is not null)
            {
                return;
            }
        }

        await NoticeWriter.WriteAsync(
            work, gardenerId, source: null, now, NoticeText.BackupsStopped(now - lastGood), canPush: true, now, cancellationToken);
        await work.CommitAsync(cancellationToken);
    }

    /// <summary>Calls off what is still to be sent about backups, now that there is a good one again. The list keeps it.</summary>
    public async Task CallOffBackupNoticeAsync(long gardenerId, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var update = work.Command("""
            UPDATE d
            SET status_code = 'cancelled', next_attempt_at = NULL
            FROM dbo.notice_delivery AS d WITH (READPAST)
            JOIN dbo.notice AS n WITH (READPAST) ON n.notice_id = d.notice_id
            WHERE d.status_code = 'pending' AND n.gardener_id = @gardener_id AND n.kind_code = @kind_code;
            """);
        update.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        update.Parameters.Add("@kind_code", SqlDbType.VarChar, 32).Value = NoticeText.BackupFailed;
        await update.ExecuteNonQueryAsync(cancellationToken);
        await work.CommitAsync(cancellationToken);
    }

    /// <summary>Everything there is to choose from, in the order to show it.</summary>
    public async Task<NoticeOptions> ReadOptionsAsync(CancellationToken cancellationToken = default) => new(
        await Work.ReadAsync(
            _connectionString,
            $"SELECT code, name, description, default_min_level_code FROM dbo.notice_channel WHERE code IN ({_channels}) ORDER BY sort_order;",
            reader => new NoticeChannel(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3)),
            cancellationToken),
        await Work.ReadAsync(
            _connectionString,
            "SELECT code, name, description FROM dbo.notice_level ORDER BY sort_order;",
            reader => new NoticeOption(reader.GetString(0), reader.GetString(1), reader.GetString(2)),
            cancellationToken),
        await Work.ReadAsync(
            _connectionString,
            "SELECT code, name, description FROM dbo.notice_category ORDER BY sort_order;",
            reader => new NoticeOption(reader.GetString(0), reader.GetString(1), reader.GetString(2)),
            cancellationToken),
        await Work.ReadAsync(
            _connectionString,
            "SELECT code, name, description, category_code, level_code FROM dbo.notice_kind ORDER BY sort_order;",
            reader => new NoticeKind(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4)),
            cancellationToken));

    /// <summary>The gardener's rules for all their plants. None means that every channel follows its own default.</summary>
    public Task<List<NoticeRule>> ListRulesAsync(long gardenerId, CancellationToken cancellationToken = default) => Work.ReadAsync(
        _connectionString,
        $"""
        SELECT channel_code, category_code, kind_code, min_level_code, is_enabled
        FROM dbo.notice_subscription
        WHERE gardener_id = @gardener_id AND scope_code = 'own_plants' AND channel_code IN ({_channels})
        ORDER BY notice_subscription_id;
        """,
        reader => new NoticeRule(
            reader.GetString(0), Work.TextOrNull(reader, 1), Work.TextOrNull(reader, 2), reader.GetString(3), reader.GetBoolean(4)),
        cancellationToken,
        ("@gardener_id", gardenerId));

    /// <summary>Replaces the gardener's rules for all their plants. The caller has checked the codes and that no two rules are for the same thing.</summary>
    public async Task SaveRulesAsync(long gardenerId, IReadOnlyList<NoticeRule> rules, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rules);
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);

        // Locks the gardener's row, so that two devices saving at once don't mix their rules.
        await using (var clear = work.Command($"""
            SELECT gardener_id FROM dbo.gardener WITH (UPDLOCK, ROWLOCK) WHERE gardener_id = @gardener_id;
            DELETE dbo.notice_subscription
            WHERE gardener_id = @gardener_id AND scope_code = 'own_plants' AND channel_code IN ({_channels});
            """))
        {
            clear.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
            await clear.ExecuteNonQueryAsync(cancellationToken);
        }

        foreach (var rule in rules)
        {
            await using var insert = work.Command("""
                INSERT dbo.notice_subscription (gardener_id, channel_code, scope_code, category_code, kind_code, min_level_code, is_enabled)
                VALUES (@gardener_id, @channel_code, 'own_plants', @category_code, @kind_code, @min_level_code, @is_enabled);
                """);
            insert.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
            insert.Parameters.Add("@channel_code", SqlDbType.VarChar, 32).Value = rule.Channel;
            insert.Parameters.Add("@category_code", SqlDbType.VarChar, 32).Value = (object?)rule.Category ?? DBNull.Value;
            insert.Parameters.Add("@kind_code", SqlDbType.VarChar, 32).Value = (object?)rule.Kind ?? DBNull.Value;
            insert.Parameters.Add("@min_level_code", SqlDbType.VarChar, 32).Value = rule.MinLevel;
            insert.Parameters.Add("@is_enabled", SqlDbType.Bit).Value = rule.IsEnabled;
            await insert.ExecuteNonQueryAsync(cancellationToken);
        }

        await work.CommitAsync(cancellationToken);
    }
}

/// <summary>A gardener's notices.</summary>
/// <param name="Unread">How many are unread, older ones that aren't in the list included.</param>
/// <param name="Notices">The newest ones, newest first.</param>
public sealed record NoticeList(int Unread, IReadOnlyList<Notice> Notices);

/// <summary>Something the gardener was told.</summary>
/// <param name="Id">Names the notice outside the database.</param>
/// <param name="Kind">What it is about.</param>
/// <param name="Level">How much it matters.</param>
/// <param name="Title">One line that says it all.</param>
/// <param name="Body">What it means or what to do.</param>
/// <param name="OccurredAt">When it happened, which can be long before anyone could tell.</param>
/// <param name="PlantId">The plant it is about, or null.</param>
/// <param name="IsRead">Whether the gardener has seen it.</param>
/// <param name="Flower">The flower that somebody shows with it, or null.</param>
public sealed record Notice(
    Guid Id, string Kind, string Level, string Title, string Body, DateTimeOffset OccurredAt, Guid? PlantId, bool IsRead, NoticeFlower? Flower);

/// <summary>A flower that somebody shows.</summary>
/// <param name="Id">Gives its picture the same shape as in its own garden. The plant can't be opened with it.</param>
/// <param name="Looks">How it was at its best in flower, as the API sends looks.</param>
public sealed record NoticeFlower(Guid Id, JsonElement Looks);

/// <summary>What a gardener can choose from.</summary>
public sealed record NoticeOptions(
    IReadOnlyList<NoticeChannel> Channels, IReadOnlyList<NoticeOption> Levels, IReadOnlyList<NoticeOption> Categories, IReadOnlyList<NoticeKind> Kinds);

/// <summary>A level or category. Levels come lowest first.</summary>
public sealed record NoticeOption(string Code, string Name, string Description);

/// <summary>A way to reach the gardener, and the lowest level it tells about without a rule.</summary>
public sealed record NoticeChannel(string Code, string Name, string Description, string DefaultMinLevel);

/// <summary>A kind of notice, its category and its level.</summary>
public sealed record NoticeKind(string Code, string Name, string Description, string Category, string Level);

/// <summary>What a gardener wants on one channel. The most specific rule counts: kind, then category, then neither.</summary>
/// <param name="Channel">The channel.</param>
/// <param name="Category">A category, or null.</param>
/// <param name="Kind">A kind, or null. Never together with a category.</param>
/// <param name="MinLevel">The lowest level to tell about.</param>
/// <param name="IsEnabled">False to tell nothing.</param>
public sealed record NoticeRule(string Channel, string? Category, string? Kind, string MinLevel, bool IsEnabled);
