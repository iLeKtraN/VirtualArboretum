using System.Data;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// Writes the notices that events lead to, in the transaction that logs the events, so that neither exists without
/// the other (ADR 0016, Decision 5).
/// </summary>
internal static class NoticeWriter
{
    /// <summary>Writes a notice for an event if its gardener wants to hear about it.</summary>
    /// <remarks>
    /// The most specific rule decides: one for this plant before one for all plants, and then one for this kind before
    /// one for its category before one for everything. Without a rule the channel's own lowest level counts.
    /// </remarks>
    public static async Task WriteAsync(
        Work work, long gardenerId, long plantId, long plantEventId, PlantEvent item, NoticeText text, CancellationToken cancellationToken)
    {
        await using var insert = work.Command("""
            INSERT dbo.notice
                (gardener_id, kind_code, level_code, plant_id, plant_event_id, dedupe_key, title, body, occurred_at, in_app)
            SELECT @gardener_id, kind.code, kind.level_code, @plant_id, @plant_event_id, CONCAT('plant_event:', @plant_event_id),
                   @title, @body, @occurred_at, 1
            FROM dbo.notice_kind AS kind
            JOIN dbo.notice_level AS level ON level.code = kind.level_code
            JOIN dbo.notice_channel AS channel ON channel.code = 'in_app'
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
            """);
        insert.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        insert.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
        insert.Parameters.Add("@plant_event_id", SqlDbType.BigInt).Value = plantEventId;
        insert.Parameters.Add("@kind_code", SqlDbType.VarChar, 32).Value = text.Kind;
        insert.Parameters.Add("@title", SqlDbType.NVarChar, 200).Value = text.Title;
        insert.Parameters.Add("@body", SqlDbType.NVarChar, 1000).Value = text.Body;
        Work.AddTime(insert, "@occurred_at", item.OccurredAt);
        await insert.ExecuteNonQueryAsync(cancellationToken);
    }
}
