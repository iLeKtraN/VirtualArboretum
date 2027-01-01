using System.Data;
using System.Globalization;
using System.Threading.Channels;
using Microsoft.Data.SqlClient;
using VirtualArboretum.Plant.Core;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// Which gardens are open, what their owners have seen, and telling them of a visit (docs/spec/phase-4.md, M14 and M18; ADR 0047). The
/// visit itself is in <see cref="PlantStore.VisitAsync"/>.
/// </summary>
public sealed class VisitStore(string connectionString, PlantWorld world, TimeProvider clock, ChannelWriter<long>? deliveries = null)
{
    private const int IsThere = 2627; // a second row for a unique constraint

    /// <summary>Whether a gardener has opened their garden.</summary>
    public async Task<bool> IsOpenAsync(long gardenerId, CancellationToken cancellationToken = default) =>
        (await Work.ReadAsync(
            connectionString, "SELECT 1 FROM dbo.garden_door WHERE gardener_id = @id AND opened_at IS NOT NULL;", reader => reader.GetInt32(0), cancellationToken,
            ("@id", gardenerId))).Count > 0;

    /// <summary>Opens or closes a garden, at once.</summary>
    public Task SetOpenAsync(long gardenerId, bool isOpen, CancellationToken cancellationToken = default) => ChangeDoorAsync(
        gardenerId, isOpen ? "opened_at = COALESCE(opened_at, @at)" : "opened_at = NULL", clock.GetUtcNow(), cancellationToken);

    /// <summary>Everybody else whose garden is open, by name (2A). One whose access has ended isn't among them.</summary>
    /// <param name="gardenerId">Who asks.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<IReadOnlyList<OpenGarden>> ListOpenAsync(long gardenerId, CancellationToken cancellationToken = default) =>
        await Work.ReadAsync(
            connectionString,
            """
            SELECT a.gardener_id, a.public_id, a.name
            FROM dbo.garden_door AS d JOIN dbo.account AS a ON a.gardener_id = d.gardener_id
            WHERE d.opened_at IS NOT NULL AND a.access_ended_at IS NULL AND a.name IS NOT NULL AND a.gardener_id <> @id
            ORDER BY a.name;
            """,
            reader => new OpenGarden(reader.GetInt64(0), reader.GetGuid(1), reader.GetString(2)), cancellationToken, ("@id", gardenerId));

    /// <summary>Keeps that an owner has had their garden on the screen. What began later is held back from visitors (1A).</summary>
    /// <param name="gardenerId">The owner.</param>
    /// <param name="at">The moment that the garden was shown for, which can be a while ago if the page has stood still. A later one than now counts as now.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task SeeAsync(long gardenerId, DateTimeOffset at, CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow();
        if (at < now.AddYears(-1))
        {
            return; // no page stands still for so long, so that is no time at all
        }

        at = at > now ? now : at.ToUniversalTime();

        // Glowing leaves show by the hour of where the plant is, so both have to be dark.
        var hour = StepGrid.AtOrBefore(at);
        var outdoors = await new PlaceStore(connectionString).FindOutdoorsAsync(gardenerId, world, at, cancellationToken);
        var isDark = !world.Greenhouse.Sample(hour).IsDaylight && outdoors?.Environment.Sample(hour).IsDaylight != true;
        await ChangeDoorAsync(
            gardenerId,
            $"seen_at = IIF(seen_at > @at, seen_at, @at){(isDark ? ", seen_in_dark_at = IIF(seen_in_dark_at > @at, seen_in_dark_at, @at)" : "")}",
            at, cancellationToken);
    }

    /// <summary>
    /// Tells an owner that somebody visited, once a day for each visitor by the owner's own day (Y10). If they want to hear of no visits, nothing is kept.
    /// </summary>
    /// <param name="owner">Whose garden.</param>
    /// <param name="visitor">Who came.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task TellAsync(long owner, Account visitor, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, await new PlaceStore(connectionString).FindClockAsync(owner, world, cancellationToken)).DateTime);
        var onceFor = string.Create(CultureInfo.InvariantCulture, $"{visitor.PublicId}:{today:yyyy-MM-dd}");
        try
        {
            await using var work = await Work.StartAsync(connectionString, cancellationToken);
            await using (var find = work.Command("SELECT 1 FROM dbo.notice WITH (FORCESEEK) WHERE gardener_id = @owner AND dedupe_key = @key;"))
            {
                find.Parameters.Add("@owner", SqlDbType.BigInt).Value = owner;
                find.Parameters.Add("@key", SqlDbType.VarChar, 100).Value = $"{NoticeText.GardenVisited}:{onceFor}";
                if (await find.ExecuteScalarAsync(cancellationToken) is not null)
                {
                    return;
                }
            }

            var written = await NoticeWriter.WriteAsync(work, owner, source: null, now, NoticeText.Visit(visitor.Name), canPush: true, now, cancellationToken, onceFor);
            await work.CommitAsync(cancellationToken);
            foreach (var delivery in written)
            {
                deliveries?.TryWrite(delivery);
            }
        }
        catch (SqlException problem) when (problem.Number == IsThere)
        {
            // They came twice at the same moment, and the other time has told it.
        }
    }

    private async Task ChangeDoorAsync(long gardenerId, string change, DateTimeOffset at, CancellationToken cancellationToken)
    {
        await using var work = await Work.StartAsync(connectionString, cancellationToken);
        await using var update = work.Command($"""
            INSERT dbo.garden_door (gardener_id)
            SELECT @id WHERE NOT EXISTS (SELECT 1 FROM dbo.garden_door WITH (UPDLOCK, HOLDLOCK) WHERE gardener_id = @id);
            UPDATE dbo.garden_door SET {change} WHERE gardener_id = @id;
            """);
        update.Parameters.Add("@id", SqlDbType.BigInt).Value = gardenerId;
        Work.AddTime(update, "@at", at);
        await update.ExecuteNonQueryAsync(cancellationToken);
        await work.CommitAsync(cancellationToken);
    }
}

/// <summary>A garden that others may look at.</summary>
/// <param name="GardenerId">The owner's row in the database.</param>
/// <param name="Id">What it is called in addresses.</param>
/// <param name="Name">The owner's name.</param>
public sealed record OpenGarden(long GardenerId, Guid Id, string Name);
