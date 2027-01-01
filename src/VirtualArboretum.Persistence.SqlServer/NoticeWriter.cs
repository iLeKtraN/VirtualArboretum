using System.Data;
using System.Globalization;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Rules;
using VirtualArboretum.Plant.Core.State;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// Writes the notices that events lead to, in the transaction that logs the events, so that neither exists without
/// the other (ADR 0016, Decision 5).
/// </summary>
internal static class NoticeWriter
{
    /// <summary>
    /// Whether an event still says how things are. Events can be found long after they happened, and a phone shouldn't
    /// buzz about thirst when the plant has died since. The list in the app tells everything.
    /// </summary>
    /// <param name="item">What happened.</param>
    /// <param name="plant">The plant now.</param>
    /// <param name="rules">Where the lines for thirst and hunger are.</param>
    public static bool IsCurrent(PlantEvent item, PlantCheckpoint plant, CoreRules rules)
    {
        var state = plant.State;
        return item.Kind switch
        {
            PlantEventKinds.NeedsWater => plant.IsAlive && state.Needs.Hydration < rules.Needs.DryBelow,
            PlantEventKinds.NeedsFood => plant.IsAlive && state.Needs.Nutrients < rules.Needs.HungryBelow,
            PlantEventKinds.Stressed => IsIn(ConditionBand.Stressed),
            PlantEventKinds.Wilted => IsIn(ConditionBand.Wilting),
            PlantEventKinds.Dying => IsIn(ConditionBand.Dying),
            PlantEventKinds.Recovered => plant.IsAlive && state.Condition.Band < ConditionBand.Wilting,
            PlantEventKinds.Dormant => plant.IsAlive && state.Dormancy is not null,
            PlantEventKinds.Revived => plant.IsAlive && state.Dormancy is null,
            PlantEventKinds.StageChanged or PlantEventKinds.Outgrowing => plant.IsAlive,
            _ => true, // a death or a discovery stays news
        };

        bool IsIn(ConditionBand band) => plant.IsAlive && state.Condition.Band == band;
    }

    /// <summary>
    /// Writes a notice if its gardener wants to hear about it on some channel, and what is to be sent to
    /// their devices. Returns the ids of those deliveries.
    /// </summary>
    /// <remarks>
    /// The most specific rule decides: one for this plant before one for all plants, and then one for this kind before
    /// one for its category before one for everything. Without a rule the channel's own lowest level counts.
    /// </remarks>
    /// <param name="work">The transaction the event is logged in.</param>
    /// <param name="gardenerId">Whom to tell.</param>
    /// <param name="source">The plant and the logged event it is about, if it is about one, or null for one about the arboretum. Rules for one plant
    /// don't count for that.</param>
    /// <param name="occurredAt">When it happened.</param>
    /// <param name="text">What to say.</param>
    /// <param name="canPush">Whether it is worth sending to a device.</param>
    /// <param name="now">World time.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <param name="onceFor">What it is told only once for, or null if the kind and time say that.</param>
    public static async Task<List<long>> WriteAsync(
        Work work,
        long gardenerId,
        (long PlantId, long? EventId)? source,
        DateTimeOffset occurredAt,
        NoticeText text,
        bool canPush,
        DateTimeOffset now,
        CancellationToken cancellationToken,
        string? onceFor = null)
    {
        await using var insert = work.Command("""
            DECLARE @accepted TABLE (channel_code varchar(32) NOT NULL PRIMARY KEY);

            INSERT @accepted (channel_code)
            SELECT channel.code
            FROM dbo.notice_kind AS kind
            JOIN dbo.notice_level AS level ON level.code = kind.level_code
            JOIN dbo.notice_channel AS channel ON channel.code = 'in_app'
                OR (channel.code = 'web_push' AND @can_push = 1
                    AND EXISTS (SELECT 1 FROM dbo.push_subscription WHERE gardener_id = @gardener_id AND revoked_at IS NULL))
            JOIN dbo.notice_level AS channel_level ON channel_level.code = channel.default_min_level_code
            OUTER APPLY
            (
                SELECT TOP (1) s.is_enabled, min_level.sort_order AS min_rank
                FROM dbo.notice_subscription AS s
                JOIN dbo.notice_level AS min_level ON min_level.code = s.min_level_code
                WHERE s.gardener_id = @gardener_id AND s.channel_code = channel.code
                    AND (s.scope_code = 'own_plants' OR (s.scope_code = 'plant' AND s.plant_id = @plant_id))
                    AND (s.kind_code = kind.code OR s.category_code = kind.category_code OR (s.kind_code IS NULL AND s.category_code IS NULL))
                ORDER BY CASE s.scope_code WHEN 'plant' THEN 0 ELSE 1 END,
                         CASE WHEN s.kind_code IS NOT NULL THEN 0 WHEN s.category_code IS NOT NULL THEN 1 ELSE 2 END
            ) AS chosen
            WHERE kind.code = @kind_code
                AND COALESCE(chosen.is_enabled, 1) = 1
                AND level.sort_order >= COALESCE(chosen.min_rank, channel_level.sort_order);

            INSERT dbo.notice
                (gardener_id, kind_code, level_code, plant_id, plant_event_id, dedupe_key, title, body, occurred_at, in_app)
            SELECT @gardener_id, code, level_code, @plant_id, @plant_event_id, @dedupe_key,
                   @title, @body, @occurred_at, IIF(EXISTS (SELECT 1 FROM @accepted WHERE channel_code = 'in_app'), 1, 0)
            FROM dbo.notice_kind
            WHERE code = @kind_code AND EXISTS (SELECT 1 FROM @accepted);

            INSERT dbo.notice_delivery (notice_id, channel_code, push_subscription_id, next_attempt_at, created_at)
            OUTPUT inserted.notice_delivery_id
            SELECT SCOPE_IDENTITY(), a.channel_code, s.push_subscription_id, @now, @now
            FROM @accepted AS a
            JOIN dbo.push_subscription AS s ON s.gardener_id = @gardener_id AND s.revoked_at IS NULL
            WHERE a.channel_code = 'web_push';
            """);
        insert.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        insert.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = (object?)source?.PlantId ?? DBNull.Value;
        insert.Parameters.Add("@plant_event_id", SqlDbType.BigInt).Value = (object?)source?.EventId ?? DBNull.Value;
        insert.Parameters.Add("@dedupe_key", SqlDbType.VarChar, 100).Value = source?.EventId is { } eventId
            ? string.Create(CultureInfo.InvariantCulture, $"plant_event:{eventId}")
            : onceFor is not null ? $"{text.Kind}:{onceFor}"
            : string.Create(CultureInfo.InvariantCulture, $"{text.Kind}:{occurredAt.UtcDateTime:yyyy-MM-dd'T'HH:mm:ss.fff}");
        insert.Parameters.Add("@kind_code", SqlDbType.VarChar, 32).Value = text.Kind;
        insert.Parameters.Add("@title", SqlDbType.NVarChar, 200).Value = text.Title;
        insert.Parameters.Add("@body", SqlDbType.NVarChar, 1000).Value = text.Body;
        Work.AddTime(insert, "@occurred_at", occurredAt);
        insert.Parameters.Add("@can_push", SqlDbType.Bit).Value = canPush;
        Work.AddTime(insert, "@now", now);

        var deliveries = new List<long>();
        await using var reader = await insert.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            deliveries.Add(reader.GetInt64(0));
        }

        return deliveries;
    }

    /// <summary>
    /// Tells that it will freeze where a plant is, once for each cold spell (R16): not again while it was told in the
    /// last two days. That it hasn't frozen in those days is for the caller to know.
    /// </summary>
    public static async Task<List<long>> TellFrostAsync(
        Work work, long gardenerId, long plantId, string? plantName, DateTimeOffset frostAt, PlantWorld world, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // The plant is locked, so nobody else is writing about it. Notices of others that are being written don't matter here, and
        // waiting for one could be a deadlock: its writer may be waiting for the weather that this visit has settled.
        await using (var select = work.Command(
            "SELECT TOP (1) 1 FROM dbo.notice WITH (READPAST) WHERE plant_id = @plant_id AND kind_code = @kind AND occurred_at > @since;"))
        {
            select.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
            select.Parameters.Add("@kind", SqlDbType.VarChar, 32).Value = NoticeText.FrostComing;
            Work.AddTime(select, "@since", now - Surroundings.FrostAhead);
            if (await select.ExecuteScalarAsync(cancellationToken) is not null)
            {
                return [];
            }
        }

        // By the clock where the plant is. Its own rows are safe to read here, and the gardener's might be locked by a change of place.
        string? zone;
        await using (var select = work.Command("""
            SELECT z.time_zone
            FROM (SELECT TOP (1) zone_code FROM dbo.plant_spot WHERE plant_id = @plant_id ORDER BY since DESC) AS s JOIN dbo.zone AS z ON z.code = s.zone_code;
            """))
        {
            select.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
            zone = await select.ExecuteScalarAsync(cancellationToken) as string;
        }

        var text = NoticeText.Frost(plantName, TimeZoneInfo.ConvertTime(frostAt, PlaceStore.ClockOf(zone, world)));
        return await WriteAsync(work, gardenerId, (plantId, null), now, text, canPush: true, now, cancellationToken);
    }

    /// <summary>Calls off what a gardener who has just cared for a plant, or moved it, doesn't need to be told about it any more.</summary>
    /// <remarks>Rows another transaction holds are passed over: they are being sent, or belong to another plant.</remarks>
    public static async Task CancelCareAsync(Work work, long plantId, bool isMove, CancellationToken cancellationToken)
    {
        await using var update = work.Command("""
            UPDATE d
            SET status_code = 'cancelled', next_attempt_at = NULL
            FROM dbo.notice_delivery AS d WITH (READPAST)
            JOIN dbo.notice AS n WITH (READPAST) ON n.notice_id = d.notice_id
            JOIN dbo.notice_kind AS k ON k.code = n.kind_code
            WHERE d.status_code = 'pending' AND n.plant_id = @plant_id AND k.category_code = 'care'
                AND IIF(k.code = @frost, 1, 0) = @is_move; -- water is no help against frost, nor a move against thirst
            """);
        update.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
        update.Parameters.Add("@frost", SqlDbType.VarChar, 32).Value = NoticeText.FrostComing;
        update.Parameters.Add("@is_move", SqlDbType.Int).Value = isMove ? 1 : 0;
        await update.ExecuteNonQueryAsync(cancellationToken);
    }
}
