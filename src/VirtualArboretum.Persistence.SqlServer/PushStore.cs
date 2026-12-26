using System.Data;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>The devices a gardener gets notices on, and what is still to be sent to them (ADR 0016, Decision 5).</summary>
public sealed class PushStore
{
    /// <summary>How often a message is tried before it is given up.</summary>
    public const int MostAttempts = 5;

    // Later than this it isn't news. The app's own list still has it.
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(1);

    private readonly string _connectionString;
    private readonly TimeProvider _clock;

    /// <param name="connectionString">The project's database.</param>
    /// <param name="clock">World time.</param>
    public PushStore(string connectionString, TimeProvider clock)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentNullException.ThrowIfNull(clock);
        (_connectionString, _clock) = (connectionString, clock);
    }

    /// <summary>The gardener's devices, oldest first.</summary>
    public Task<List<PushDevice>> ListDevicesAsync(long gardenerId, CancellationToken cancellationToken = default) => Work.ReadAsync(
        _connectionString,
        """
        SELECT push_subscription_id, device_label, created_at, last_success_at
        FROM dbo.push_subscription
        WHERE gardener_id = @gardener_id AND revoked_at IS NULL
        ORDER BY push_subscription_id;
        """,
        reader => new PushDevice(
            reader.GetInt64(0), Work.TextOrNull(reader, 1), reader.GetDateTimeOffset(2), reader.IsDBNull(3) ? null : reader.GetDateTimeOffset(3)),
        cancellationToken,
        ("@gardener_id", gardenerId));

    /// <summary>Adds a device, or brings one that is already known up to date. Returns its id.</summary>
    public async Task<long> SaveDeviceAsync(long gardenerId, PushAddress address, string? label, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(address);
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var save = work.Command("""
            DECLARE @hash binary(32) = CAST(HASHBYTES('SHA2_256', @endpoint) AS binary(32));

            UPDATE dbo.push_subscription WITH (UPDLOCK, HOLDLOCK)
            SET gardener_id = @gardener_id, p256dh = @p256dh, auth = @auth, device_label = @label, revoked_at = NULL
            WHERE endpoint_hash = @hash;

            IF @@ROWCOUNT = 0
                INSERT dbo.push_subscription (gardener_id, endpoint, p256dh, auth, device_label)
                VALUES (@gardener_id, @endpoint, @p256dh, @auth, @label);

            SELECT push_subscription_id FROM dbo.push_subscription WHERE endpoint_hash = @hash;
            """);
        save.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        save.Parameters.Add("@endpoint", SqlDbType.NVarChar, 2048).Value = address.Endpoint;
        save.Parameters.Add("@p256dh", SqlDbType.VarChar, 128).Value = address.P256dh;
        save.Parameters.Add("@auth", SqlDbType.VarChar, 64).Value = address.Auth;
        save.Parameters.Add("@label", SqlDbType.NVarChar, 100).Value = (object?)label ?? DBNull.Value;
        var id = (long)(await save.ExecuteScalarAsync(cancellationToken))!;
        await work.CommitAsync(cancellationToken);
        return id;
    }

    /// <summary>Stops sending to a device. False if the gardener has no such device.</summary>
    public async Task<bool> RemoveDeviceAsync(long gardenerId, long deviceId, CancellationToken cancellationToken = default) =>
        await ExecuteAsync(
            """
            UPDATE dbo.push_subscription
            SET revoked_at = @now
            WHERE push_subscription_id = @id AND gardener_id = @gardener_id AND revoked_at IS NULL;
            """,
            deviceId,
            cancellationToken,
            ("@gardener_id", gardenerId)) == 1;

    /// <summary>What is due to be sent now, after calling off what has become pointless: too old, already read, or for a device
    /// that is gone.</summary>
    public async Task<List<long>> FindDueAsync(CancellationToken cancellationToken = default)
    {
        await using (var work = await Work.StartAsync(_connectionString, cancellationToken))
        {
            await using var cancel = work.Command("""
                UPDATE d
                SET status_code = 'cancelled', next_attempt_at = NULL
                FROM dbo.notice_delivery AS d WITH (READPAST)
                JOIN dbo.notice AS n WITH (READPAST) ON n.notice_id = d.notice_id
                JOIN dbo.push_subscription AS s ON s.push_subscription_id = d.push_subscription_id
                WHERE d.status_code = 'pending'
                    AND (d.created_at < @oldest OR n.read_at IS NOT NULL OR n.dismissed_at IS NOT NULL OR s.revoked_at IS NOT NULL);
                """);
            Work.AddTime(cancel, "@oldest", _clock.GetUtcNow() - Lifetime);
            await cancel.ExecuteNonQueryAsync(cancellationToken);
            await work.CommitAsync(cancellationToken);
        }

        return await Work.ReadAsync(
            _connectionString,
            """
            SELECT notice_delivery_id
            FROM dbo.notice_delivery
            WHERE status_code = 'pending' AND channel_code = 'web_push' AND next_attempt_at <= @now
            ORDER BY notice_delivery_id;
            """,
            reader => reader.GetInt64(0),
            cancellationToken,
            ("@now", _clock.GetUtcNow()));
    }

    /// <summary>
    /// Takes a delivery on to send it, or returns null if it needn't be sent now. It is counted as tried and put off
    /// before it is sent, so nobody else sends it meanwhile, and if the program stops halfway it is tried again.
    /// </summary>
    /// <remarks>
    /// The same news of other plants that is due on the same device goes with it, as one message (docs/spec/phase-3.md,
    /// F9). News is the same if its kind and its body are: the body says which stage, trait or cause it was.
    /// </remarks>
    public async Task<PushDelivery?> TakeAsync(long deliveryId, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var take = work.Command("""
            DECLARE @device bigint, @kind varchar(32), @body nvarchar(1000);
            SELECT @device = d.push_subscription_id, @kind = n.kind_code, @body = n.body
            FROM dbo.notice_delivery AS d WITH (UPDLOCK, ROWLOCK)
            JOIN dbo.notice AS n ON n.notice_id = d.notice_id
            JOIN dbo.push_subscription AS s ON s.push_subscription_id = d.push_subscription_id
            WHERE d.notice_delivery_id = @id AND d.status_code = 'pending' AND d.next_attempt_at <= @now
                AND n.read_at IS NULL AND n.dismissed_at IS NULL AND s.revoked_at IS NULL;

            UPDATE d
            SET attempt_count = d.attempt_count + 1,
                last_attempt_at = @now,
                next_attempt_at = DATEADD(minute, CASE d.attempt_count WHEN 0 THEN 1 WHEN 1 THEN 5 WHEN 2 THEN 30 ELSE 120 END, @now)
            OUTPUT inserted.notice_delivery_id, inserted.attempt_count, s.endpoint, s.p256dh, s.auth,
                   n.public_id, n.kind_code, n.level_code, n.title, n.body, n.occurred_at, n.plant_id
            FROM dbo.notice_delivery AS d
            JOIN dbo.notice AS n ON n.notice_id = d.notice_id
            JOIN dbo.push_subscription AS s ON s.push_subscription_id = d.push_subscription_id
            WHERE d.push_subscription_id = @device AND n.kind_code = @kind AND n.body = @body
                AND (d.notice_delivery_id = @id OR n.plant_id IS NOT NULL)
                AND d.status_code = 'pending' AND d.next_attempt_at <= @now AND n.read_at IS NULL AND n.dismissed_at IS NULL;
            """);
        take.Parameters.Add("@id", SqlDbType.BigInt).Value = deliveryId;
        Work.AddTime(take, "@now", _clock.GetUtcNow());

        var taken = new List<(PushDelivery Delivery, long? PlantId)>();
        await using (var reader = await take.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                taken.Add((new PushDelivery(
                    [reader.GetInt64(0)],
                    reader.GetInt16(1),
                    new PushAddress(reader.GetString(2), reader.GetString(3), reader.GetString(4)),
                    reader.GetGuid(5),
                    reader.GetString(6),
                    reader.GetString(7),
                    reader.GetString(8),
                    reader.GetString(9),
                    reader.GetDateTimeOffset(10)),
                    reader.IsDBNull(11) ? null : reader.GetInt64(11)));
            }
        }

        await work.CommitAsync(cancellationToken);
        return taken.Count == 0 ? null : Join(taken);
    }

    // One message for all. It is given up only once the news that was tried least often is.
    private static PushDelivery Join(List<(PushDelivery Delivery, long? PlantId)> taken)
    {
        var newest = taken.MaxBy(item => item.Delivery.Ids[0]).Delivery;
        var titles = taken.OrderBy(item => item.Delivery.Ids[0]).DistinctBy(item => item.PlantId).Select(item => item.Delivery.Title).ToList();
        var text = titles.Count > 1 ? NoticeText.Together(newest.Kind, titles, newest.Body) : new NoticeText(newest.Kind, newest.Title, newest.Body);
        return newest with
        {
            Ids = [.. taken.Select(item => item.Delivery.Ids[0]).Order()],
            Attempt = taken.Min(item => item.Delivery.Attempt),
            Title = text.Title,
            Body = text.Body,
        };
    }

    /// <summary>Records that the push service took a message.</summary>
    public Task MarkSentAsync(PushDelivery delivery, CancellationToken cancellationToken = default) => ForEachAsync(
        delivery,
        """
        UPDATE dbo.notice_delivery SET status_code = 'sent', sent_at = @now, next_attempt_at = NULL, last_error = NULL WHERE notice_delivery_id = @id;

        UPDATE s SET last_success_at = @now
        FROM dbo.push_subscription AS s JOIN dbo.notice_delivery AS d ON d.push_subscription_id = s.push_subscription_id
        WHERE d.notice_delivery_id = @id;
        """,
        cancellationToken);

    /// <summary>Records what went wrong. The message stays due for another try, unless it is given up.</summary>
    public Task MarkProblemAsync(PushDelivery delivery, string problem, bool isGivenUp, CancellationToken cancellationToken = default) => ForEachAsync(
        delivery,
        """
        UPDATE dbo.notice_delivery
        SET last_error = LEFT(@problem, 400),
            status_code = IIF(@given_up = 1, 'failed', status_code),
            next_attempt_at = IIF(@given_up = 1, NULL, next_attempt_at)
        WHERE notice_delivery_id = @id AND status_code = 'pending';
        """,
        cancellationToken,
        ("@problem", problem),
        ("@given_up", isGivenUp ? 1L : 0L));

    /// <summary>Records that a message can't arrive because the device is gone, and stops sending to it.</summary>
    public Task MarkDeviceGoneAsync(PushDelivery delivery, string problem, CancellationToken cancellationToken = default) => ForEachAsync(
        delivery,
        """
        UPDATE s SET revoked_at = @now
        FROM dbo.push_subscription AS s JOIN dbo.notice_delivery AS d ON d.push_subscription_id = s.push_subscription_id
        WHERE d.notice_delivery_id = @id AND s.revoked_at IS NULL;

        UPDATE dbo.notice_delivery SET status_code = 'failed', next_attempt_at = NULL, last_error = LEFT(@problem, 400) WHERE notice_delivery_id = @id;
        """,
        cancellationToken,
        ("@problem", problem));

    private async Task ForEachAsync(PushDelivery delivery, string sql, CancellationToken cancellationToken, params (string Name, object Value)[] parameters)
    {
        ArgumentNullException.ThrowIfNull(delivery);
        foreach (var id in delivery.Ids)
        {
            await ExecuteAsync(sql, id, cancellationToken, parameters);
        }
    }

    private async Task<int> ExecuteAsync(
        string sql, long id, CancellationToken cancellationToken, params (string Name, object Value)[] parameters)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var command = work.Command(sql);
        command.Parameters.Add("@id", SqlDbType.BigInt).Value = id;
        Work.AddTime(command, "@now", _clock.GetUtcNow());
        foreach (var (name, value) in parameters)
        {
            command.Parameters.Add(name, value is string ? SqlDbType.NVarChar : SqlDbType.BigInt).Value = value;
        }

        var changed = await command.ExecuteNonQueryAsync(cancellationToken);
        await work.CommitAsync(cancellationToken);
        return changed;
    }
}

/// <summary>Where a browser receives messages, and the keys to encrypt them with. The endpoint is as good as a password: whoever
/// has it can try to send there, so it is never logged or sent out.</summary>
public sealed record PushAddress(string Endpoint, string P256dh, string Auth);

/// <summary>A device that gets notices.</summary>
/// <param name="Id">Names it to its own gardener.</param>
/// <param name="Label">What it is called, or null.</param>
/// <param name="AddedAt">When it was first added.</param>
/// <param name="LastSentAt">When a message last went out to it, or null.</param>
public sealed record PushDevice(long Id, string? Label, DateTimeOffset AddedAt, DateTimeOffset? LastSentAt);

/// <summary>A message on its way to a device: one notice, or the same news of several plants.</summary>
/// <param name="Ids">The deliveries it stands for.</param>
/// <param name="Attempt">Which try this is, from 1.</param>
/// <param name="Address">The device.</param>
/// <param name="NoticeId">Names the notice outside the database. The newest, if there are several.</param>
/// <param name="Kind">What it is about.</param>
/// <param name="Level">How much it matters.</param>
/// <param name="Title">One line that says it all.</param>
/// <param name="Body">What it means or what to do.</param>
/// <param name="OccurredAt">When it happened.</param>
public sealed record PushDelivery(
    IReadOnlyList<long> Ids, int Attempt, PushAddress Address, Guid NoticeId, string Kind, string Level, string Title, string Body, DateTimeOffset OccurredAt);
