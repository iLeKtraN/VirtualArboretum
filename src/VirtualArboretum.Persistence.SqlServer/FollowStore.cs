using System.Data;
using System.Globalization;
using System.Threading.Channels;
using Microsoft.Data.SqlClient;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>Following somebody's open garden, and the news from it (docs/spec/phase-4.md, M28; ADR 0048, 9A and G13 to G15).</summary>
public sealed class FollowStore(string connectionString, PlantWorld world, TimeProvider clock, ChannelWriter<long>? deliveries = null)
{
    private const int IsThere = 2627; // a second row for a unique constraint

    // What is followed: an open garden that wasn't closed since. Who has no access at the moment hears nothing either.
    private const string Followed = """
        FROM dbo.garden_follow AS f
        JOIN dbo.garden_door AS d ON d.gardener_id = f.owner_id AND d.opened_at <= f.since
        JOIN dbo.account AS a ON a.gardener_id = f.owner_id AND a.access_ended_at IS NULL AND a.leaving_since IS NULL AND a.name IS NOT NULL
        JOIN dbo.account AS mine ON mine.gardener_id = f.follower_id AND mine.access_ended_at IS NULL AND mine.leaving_since IS NULL
        """;

    /// <summary>The gardens that a gardener follows, by their owners' rows.</summary>
    public async Task<IReadOnlySet<long>> ListAsync(long gardenerId, CancellationToken cancellationToken = default) => (await Work.ReadAsync(
        connectionString, $"SELECT f.owner_id {Followed} WHERE f.follower_id = @id;", reader => reader.GetInt64(0), cancellationToken, ("@id", gardenerId))).ToHashSet();

    /// <summary>Follows an open garden. Its owner is told the first time. Following it already changes nothing. False if it isn't open.</summary>
    /// <param name="follower">Who follows.</param>
    /// <param name="ownerId">Whose garden.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<bool> FollowAsync(Account follower, long ownerId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(follower);
        var now = clock.GetUtcNow();
        await using var work = await Work.StartAsync(connectionString, cancellationToken);

        // What bloomed or was named before is no news. A flower that its owner hasn't seen yet will be.
        await using (var add = work.Command("""
            SELECT gardener_id FROM dbo.gardener WITH (UPDLOCK, ROWLOCK) WHERE gardener_id = @follower; -- two taps one after the other
            DECLARE @opened_at datetimeoffset(3), @seen_at datetimeoffset(3);
            SELECT @opened_at = opened_at, @seen_at = ISNULL(seen_at, @now) FROM dbo.garden_door WHERE gardener_id = @owner;
            DELETE dbo.garden_follow WHERE follower_id = @follower AND owner_id = @owner AND (@opened_at IS NULL OR since < @opened_at);
            INSERT dbo.garden_follow (follower_id, owner_id, since, flowers_until, varieties_until)
            SELECT @follower, @owner, @now, @seen_at, @now
            WHERE @opened_at IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.garden_follow WHERE follower_id = @follower AND owner_id = @owner);
            SELECT IIF(@opened_at IS NULL, 0, 1),
                   IIF(EXISTS (SELECT 1 FROM dbo.notice WITH (FORCESEEK) WHERE gardener_id = @owner AND dedupe_key = @key), 1, 0);
            """))
        {
            add.Parameters.Add("@follower", SqlDbType.BigInt).Value = follower.GardenerId;
            add.Parameters.Add("@owner", SqlDbType.BigInt).Value = ownerId;
            add.Parameters.Add("@key", SqlDbType.VarChar, 100).Value = $"{NoticeText.GardenFollowed}:{follower.PublicId}";
            Work.AddTime(add, "@now", now);
            await using var reader = await add.ExecuteReaderAsync(cancellationToken);
            await reader.NextResultAsync(cancellationToken);
            await reader.ReadAsync(cancellationToken);
            if (reader.GetInt32(0) == 0)
            {
                return false;
            }

            if (reader.GetInt32(1) == 1)
            {
                await reader.DisposeAsync();
                await work.CommitAsync(cancellationToken);
                return true;
            }
        }

        var written = await NoticeWriter.WriteAsync(
            work, ownerId, source: null, now, NoticeText.Followed(follower.Name), canPush: true, now, cancellationToken, $"{follower.PublicId}");
        await work.CommitAsync(cancellationToken);
        Send(written);
        return true;
    }

    /// <summary>Stops following a garden, whether it is open or not. Its owner isn't told.</summary>
    /// <param name="gardenerId">Who followed.</param>
    /// <param name="owner">What the garden is called in addresses.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task StopAsync(long gardenerId, Guid owner, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(connectionString, cancellationToken);
        await using var delete = work.Command(
            "DELETE dbo.garden_follow WHERE follower_id = @id AND owner_id = (SELECT gardener_id FROM dbo.account WHERE public_id = @owner);");
        delete.Parameters.Add("@id", SqlDbType.BigInt).Value = gardenerId;
        delete.Parameters.Add("@owner", SqlDbType.UniqueIdentifier).Value = owner;
        await delete.ExecuteNonQueryAsync(cancellationToken);
        await work.CommitAsync(cancellationToken);
    }

    /// <summary>
    /// Tells a follower what is new in the gardens that they follow, at most once a day for each by their own day. What comes later that day waits
    /// for the next.
    /// </summary>
    public async Task TellAsync(long gardenerId, CancellationToken cancellationToken = default)
    {
        var follows = await Work.ReadAsync(
            connectionString,
            $"SELECT f.owner_id, a.public_id, a.name, f.since, f.flowers_until, f.varieties_until, ISNULL(d.seen_at, f.flowers_until) {Followed} WHERE f.follower_id = @id;",
            reader => new Follow(
                reader.GetInt64(0), reader.GetGuid(1), reader.GetString(2), reader.GetDateTimeOffset(3), reader.GetDateTimeOffset(4), reader.GetDateTimeOffset(5),
                reader.GetDateTimeOffset(6)),
            cancellationToken, ("@id", gardenerId));
        if (follows.Count == 0)
        {
            return;
        }

        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, await new PlaceStore(connectionString).FindClockAsync(gardenerId, world, cancellationToken)).DateTime);
        foreach (var follow in follows)
        {
            var flowers = await ReadFirstFlowersAsync(follow, cancellationToken);
            var varieties = await Work.ReadAsync(
                connectionString,
                "SELECT name FROM dbo.variety WHERE gardener_id = @owner AND origin_id IS NULL AND named_at > @from AND named_at <= @to ORDER BY named_at, variety_id;",
                reader => reader.GetString(0), cancellationToken, ("@owner", follow.OwnerId), ("@from", follow.VarietiesUntil), ("@to", now));
            if (flowers.Count + varieties.Count > 0)
            {
                await WriteAsync(gardenerId, follow, NoticeText.News(follow.Name, flowers, varieties), now, today, cancellationToken);
            }
        }
    }

    // Of plants that still stand there. What their owner hasn't had on the screen yet waits (M28), as it does for a visitor.
    private Task<List<string>> ReadFirstFlowersAsync(Follow follow, CancellationToken cancellationToken) => Work.ReadAsync(
        connectionString,
        $"""
        SELECT {PlantKind.ColumnsOf("p")}, p.name
        FROM dbo.plant AS p {PlantStore.OfGardener}
        {PlantKind.JoinsOf("p")}
        CROSS APPLY (
            SELECT TOP (1) e.occurred_at AS at FROM dbo.plant_event AS e WITH (FORCESEEK)
            WHERE e.plant_id = p.plant_id AND e.kind = '{PlantEventKinds.StageChanged}' AND JSON_VALUE(e.detail, '$.to') = 'flowering'
            ORDER BY e.occurred_at) AS flowered
        WHERE p.gardener_id = @gardener_id AND p.place_code IS NOT NULL AND p.is_alive = 1 AND flowered.at > @from AND flowered.at <= @to
        ORDER BY flowered.at, p.plant_id;
        """,
        reader =>
        {
            var (kind, name) = (PlantKind.Read(reader, 0).Name, Work.TextOrNull(reader, PlantKind.Columns));
            return name is not null && kind is not null ? $"{name} ({kind})" : name ?? kind ?? "A plant";
        },
        cancellationToken, ("@gardener_id", follow.OwnerId), ("@from", follow.FlowersUntil), ("@to", follow.SeenAt));

    private async Task WriteAsync(long follower, Follow follow, NoticeText text, DateTimeOffset now, DateOnly today, CancellationToken cancellationToken)
    {
        var onceFor = string.Create(CultureInfo.InvariantCulture, $"{follow.Owner}:{today:yyyy-MM-dd}");
        try
        {
            await using var work = await Work.StartAsync(connectionString, cancellationToken);
            await using (var update = work.Command("""
                UPDATE dbo.garden_follow SET flowers_until = @seen_at, varieties_until = @now
                WHERE follower_id = @follower AND owner_id = @owner AND since = @since
                    AND NOT EXISTS (SELECT 1 FROM dbo.notice WITH (FORCESEEK) WHERE gardener_id = @follower AND dedupe_key = @key);
                """))
            {
                update.Parameters.Add("@follower", SqlDbType.BigInt).Value = follower;
                update.Parameters.Add("@owner", SqlDbType.BigInt).Value = follow.OwnerId;
                update.Parameters.Add("@key", SqlDbType.VarChar, 100).Value = $"{NoticeText.GardenNews}:{onceFor}";
                Work.AddTime(update, "@since", follow.Since);
                Work.AddTime(update, "@seen_at", follow.SeenAt);
                Work.AddTime(update, "@now", now);
                if (await update.ExecuteNonQueryAsync(cancellationToken) == 0)
                {
                    return; // told today, or not followed any more
                }
            }

            var written = await NoticeWriter.WriteAsync(work, follower, source: null, now, text, canPush: true, now, cancellationToken, onceFor);
            await work.CommitAsync(cancellationToken);
            Send(written);
        }
        catch (SqlException problem) when (problem.Number == IsThere)
        {
            // Two looked at the same moment, and the other one has told it.
        }
    }

    private void Send(List<long> written)
    {
        foreach (var delivery in written)
        {
            deliveries?.TryWrite(delivery);
        }
    }

    private sealed record Follow(
        long OwnerId, Guid Owner, string Name, DateTimeOffset Since, DateTimeOffset FlowersUntil, DateTimeOffset VarietiesUntil, DateTimeOffset SeenAt);
}
