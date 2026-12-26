using System.Data;
using System.Threading.Channels;
using Microsoft.Data.SqlClient;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.State;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// Plants, cares for and catches up plants kept in SQL Server (SPEC §8, ADR 0017, 0022).
/// </summary>
/// <remarks>
/// Every write locks the plant's row first and reads the clock only once it has the lock. Care can then never be
/// stamped earlier than a checkpoint that is already saved, where no later catch-up would find it (ADR 0017,
/// Decision 7). Each call is one transaction, so a plant and its logs always agree.
/// </remarks>
public sealed class PlantStore
{
    private readonly string _connectionString;
    private readonly PlantWorld _world;
    private readonly TimeProvider _clock;
    private readonly ChannelWriter<long>? _deliveries;

    /// <param name="connectionString">The project's database.</param>
    /// <param name="world">What plants need that the database doesn't hold.</param>
    /// <param name="clock">World time.</param>
    /// <param name="deliveries">Where to announce notices that are to be sent, once they are saved (ADR 0016, 5D). One that
    /// doesn't fit is found in the database later.</param>
    public PlantStore(string connectionString, PlantWorld world, TimeProvider clock, ChannelWriter<long>? deliveries = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(clock);
        (_connectionString, _world, _clock, _deliveries) = (connectionString, world, clock, deliveries);
    }

    /// <summary>
    /// Plants a founder seed, whose life starts at the next step boundary. Refused while the gardener has a living plant
    /// (ADR 0023): the plant is caught up first, so one that has died since it was last seen doesn't stand in the way.
    /// </summary>
    /// <param name="gardenerId">Whose plant it is.</param>
    /// <param name="founderCode">Which founder, such as <c>annual-01</c>.</param>
    /// <param name="randomSeed">The plant's own seed for chance, which must be different for every plant.</param>
    /// <param name="name">What the gardener calls it, or null.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<PlantingResult> PlantFounderAsync(
        long gardenerId, string founderCode, long randomSeed, string? name = null, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        if (await HasLivingPlantAsync(work, gardenerId, cancellationToken))
        {
            return new PlantingResult(PlantingOutcome.PlantIsAlive, null);
        }

        long genomeId;
        Genome genome;
        await using (var find = work.Command("""
            SELECT g.genome_id, g.sequence, g.catalogue_version
            FROM dbo.founder AS f
            JOIN dbo.genome AS g ON g.genome_id = f.genome_id
            WHERE f.code = @code;
            """))
        {
            find.Parameters.Add("@code", SqlDbType.VarChar, 32).Value = founderCode;
            await using var reader = await find.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return new PlantingResult(PlantingOutcome.UnknownFounder, null);
            }

            genomeId = reader.GetInt64(0);
            genome = Genome.Parse(reader.GetString(1), _world.GetCatalogue(reader.GetInt32(2)));
        }

        var plantedAt = StepGrid.AtOrAfter(Now());
        var life = _world.CreateLife(genome, randomSeed, plantedAt, _world.CurrentRules.Version);
        var start = life.Start();

        await using var insert = work.Command("""
            INSERT dbo.plant
                (gardener_id, genome_id, name, random_seed, planted_at, stage, is_alive, biological_age_s, state_as_of,
                 state_format_version, state, next_event_at, next_event_kind, has_sport, rules_version, compression_factor)
            OUTPUT inserted.public_id
            VALUES
                (@gardener_id, @genome_id, @name, @random_seed, @planted_at, @stage, @is_alive, @biological_age_s, @state_as_of,
                 @state_format_version, @state, @next_event_at, @next_event_kind, @has_sport, @rules_version, @compression_factor);
            """);
        insert.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        insert.Parameters.Add("@genome_id", SqlDbType.BigInt).Value = genomeId;
        insert.Parameters.Add("@name", SqlDbType.NVarChar, 40).Value = (object?)name ?? DBNull.Value;
        insert.Parameters.Add("@random_seed", SqlDbType.BigInt).Value = randomSeed;
        Work.AddTime(insert, "@planted_at", plantedAt);
        AddCheckpoint(insert, start, life.PredictNext(start, [], _world.Environment), genome);
        var publicId = (Guid)(await insert.ExecuteScalarAsync(cancellationToken))!;

        await CommitAsync(work, cancellationToken);
        return new PlantingResult(PlantingOutcome.Planted, publicId);
    }

    /// <summary>Brings a plant up to the current step and saves it. Null if there is no such plant.</summary>
    public async Task<PlantVisit?> CatchUpAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        if (await LockAsync(work, publicId, cancellationToken) is not { } stored)
        {
            return null;
        }

        var visit = await LiveAsync(work, stored, Now(), cancellationToken);
        if (visit.Plant.AsOf != stored.Checkpoint.AsOf)
        {
            await SaveCheckpointAsync(work, stored, visit, cancellationToken);
        }

        await CommitAsync(work, cancellationToken);
        return visit;
    }

    /// <summary>
    /// Works a plant's life out again from its care log, up to where it was last saved (ADR 0028). Null if there is no
    /// such plant. Saves nothing.
    /// </summary>
    public async Task<ReplayedLife?> ReplayAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        if (await LockAsync(work, publicId, cancellationToken) is not { } stored)
        {
            return null;
        }

        var care = await ReadCareAsync(work, stored.PlantId, DateTimeOffset.MinValue, cancellationToken);
        var saved = stored.Checkpoint;
        var (moments, end) = stored.Life.Replay(saved.AsOf, care, _world.Environment);
        var isExact = end with { State = saved.State } == saved && end.State.Write() == saved.State.Write();
        return new ReplayedLife(moments, isExact);
    }

    /// <summary>The living plants with something to tell: catching them up now would produce their next event (ADR 0001).</summary>
    public Task<List<Guid>> FindDuePlantsAsync(CancellationToken cancellationToken = default) => Work.ReadAsync(
        _connectionString,
        "SELECT public_id FROM dbo.plant WHERE is_alive = 1 AND next_event_at <= @now ORDER BY next_event_at;",
        reader => reader.GetGuid(0),
        cancellationToken,
        ("@now", Now()));

    /// <summary>Catches a plant up, then records care given now. Null if there is no such plant.</summary>
    /// <param name="publicId">The plant.</param>
    /// <param name="action">What the gardener did.</param>
    /// <param name="requestId">Names this request, so that sending it again doesn't count twice.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<CareResult?> RecordCareAsync(Guid publicId, CareAction action, Guid requestId, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        if (await LockAsync(work, publicId, cancellationToken) is not { } stored)
        {
            return null;
        }

        var now = NoEarlierThanSaved(Now(), stored);
        var visit = await LiveAsync(work, stored, now, cancellationToken);
        var outcome =
            await IsRecordedAsync(work, stored, requestId, cancellationToken) ? CareOutcome.AlreadyRecorded
            : !visit.Plant.IsAlive ? CareOutcome.PlantIsDead
            : action == CareAction.Touch && !stored.Life.IsFirstTouch(visit.Plant, visit.PendingCare, now, _world.Environment) ? CareOutcome.TouchNotRecorded
            : CareOutcome.Recorded;

        if (outcome == CareOutcome.Recorded)
        {
            await InsertCareAsync(work, stored, action, now, requestId, cancellationToken);
            await NoticeWriter.CancelCareAsync(work, stored.PlantId, cancellationToken);
            visit = Look(stored, visit.Plant, [.. visit.PendingCare, new CareEvent(now, action)], visit.NewEvents, now);
        }

        // New care changes what happens next, even when the plant hasn't moved on.
        if (outcome == CareOutcome.Recorded || visit.Plant.AsOf != stored.Checkpoint.AsOf)
        {
            await SaveCheckpointAsync(work, stored, visit, cancellationToken);
        }

        await CommitAsync(work, cancellationToken);
        return new CareResult(outcome, visit);
    }

    private async Task CommitAsync(Work work, CancellationToken cancellationToken)
    {
        await work.CommitAsync(cancellationToken);
        foreach (var delivery in work.Deliveries)
        {
            _deliveries?.TryWrite(delivery);
        }
    }

    // The database keeps milliseconds. Cutting off the rest, not rounding, keeps a time in its own step.
    private DateTimeOffset Now()
    {
        var now = _clock.GetUtcNow();
        return now.AddTicks(-(now.UtcTicks % TimeSpan.TicksPerMillisecond));
    }

    // A clock that was set back must not put care behind what is already saved.
    private static DateTimeOffset NoEarlierThanSaved(DateTimeOffset now, StoredPlant stored)
    {
        var saved = stored.Care.Count > 0 ? stored.Care[^1].OccurredAt : DateTimeOffset.MinValue;
        if (!stored.IsAtStart && stored.Checkpoint.AsOf > saved)
        {
            saved = stored.Checkpoint.AsOf;
        }

        return now > saved ? now : saved;
    }

    private async Task<StoredPlant?> LockAsync(Work work, Guid publicId, CancellationToken cancellationToken)
    {
        long plantId, gardenerId;
        string? name;
        byte[] rowVersion;
        PlantLife life;
        PlantCheckpoint checkpoint;
        Genome genome;
        DateTimeOffset plantedAt;
        await using (var select = work.Command("""
            SELECT p.plant_id, p.row_version, p.random_seed, p.planted_at, p.stage, p.is_alive, p.biological_age_s,
                   p.state_as_of, p.state_format_version, CAST(p.state AS nvarchar(max)), p.has_sport,
                   g.sequence, g.catalogue_version, p.gardener_id, p.name
            FROM dbo.plant AS p WITH (UPDLOCK, ROWLOCK)
            JOIN dbo.genome AS g ON g.genome_id = p.genome_id
            WHERE p.public_id = @public_id;
            """))
        {
            select.Parameters.Add("@public_id", SqlDbType.UniqueIdentifier).Value = publicId;
            await using var reader = await select.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            plantId = reader.GetInt64(0);
            gardenerId = reader.GetInt64(13);
            name = Work.TextOrNull(reader, 14);
            rowVersion = reader.GetFieldValue<byte[]>(1);
            plantedAt = reader.GetDateTimeOffset(3);
            checkpoint = new PlantCheckpoint
            {
                Stage = LifeStageCodes.FromCode(reader.GetString(4)),
                IsAlive = reader.GetBoolean(5),
                BiologicalAgeSeconds = checked((long)reader.GetDouble(6)),
                AsOf = reader.GetDateTimeOffset(7),
                State = PlantState.Read(reader.GetInt16(8), reader.GetString(9)),
                HasSport = reader.GetBoolean(10),
            };
            genome = Genome.Parse(reader.GetString(11), _world.GetCatalogue(reader.GetInt32(12)));
            life = _world.CreateLife(genome, reader.GetInt64(2), plantedAt, checkpoint.State.Development.LifeRulesVersion);
        }

        // A separate statement, so that it sees all care saved before this transaction got the lock.
        var isAtStart = checkpoint.AsOf == plantedAt;
        var care = await ReadCareAsync(work, plantId, isAtStart ? DateTimeOffset.MinValue : checkpoint.AsOf, cancellationToken);
        return new StoredPlant(plantId, gardenerId, name, rowVersion, genome, life, checkpoint, isAtStart, care);
    }

    // At or after the checkpoint: care on the boundary itself belongs to the step still to be lived. A plant at its
    // start also has care from the hour before.
    private static async Task<List<CareEvent>> ReadCareAsync(Work work, long plantId, DateTimeOffset from, CancellationToken cancellationToken)
    {
        await using var select = work.Command("""
            SELECT occurred_at, action, CAST(parameters AS nvarchar(max))
            FROM dbo.care_event
            WHERE plant_id = @plant_id AND occurred_at >= @from
            ORDER BY occurred_at, care_event_id;
            """);
        select.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
        Work.AddTime(select, "@from", from);

        var care = new List<CareEvent>();
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var parameters = await reader.IsDBNullAsync(2, cancellationToken) ? null : reader.GetString(2);
            care.Add(new CareEvent(reader.GetDateTimeOffset(0), CareCodes.Read(reader.GetString(1), parameters)));
        }

        return care;
    }

    /// <summary>Ages the plant to the last step boundary and logs what happened, with the notices it leads to. The caller saves the checkpoint.</summary>
    private async Task<PlantVisit> LiveAsync(Work work, StoredPlant stored, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var from = stored.Checkpoint;
        var boundary = StepGrid.AtOrBefore(now);
        var advance = stored.Life.Advance(from, boundary > from.AsOf ? boundary : from.AsOf, stored.Care, _world.Environment);

        foreach (var item in advance.Events)
        {
            await using var insert = work.Command("""
                INSERT dbo.plant_event (plant_id, kind, detail, occurred_at)
                OUTPUT inserted.plant_event_id
                VALUES (@plant_id, @kind, @detail, @occurred_at);
                """);
            insert.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = stored.PlantId;
            insert.Parameters.Add("@kind", SqlDbType.VarChar, 32).Value = item.Kind;
            insert.Parameters.Add("@detail", SqlDbType.NVarChar, -1).Value = (object?)item.Detail ?? DBNull.Value;
            Work.AddTime(insert, "@occurred_at", item.OccurredAt);
            var eventId = (long)(await insert.ExecuteScalarAsync(cancellationToken))!;

            if (NoticeText.Create(item, stored.Name, _world.NameTrait) is { } notice)
            {
                var canPush = item == advance.Events.Last(other => other.Kind == item.Kind)
                    && NoticeWriter.IsCurrent(item, advance.Checkpoint, _world.CurrentRules);
                work.Deliveries.AddRange(await NoticeWriter.WriteAsync(
                    work, stored.GardenerId, (stored.PlantId, eventId), item.OccurredAt, notice, canPush, now, cancellationToken));
            }
        }

        if (advance.NewSport is { } sport)
        {
            await InsertSportAsync(work, stored.PlantId, sport, cancellationToken);
        }

        var hasMoved = advance.Checkpoint.AsOf != from.AsOf;
        CareEvent[] pending = hasMoved ? [.. stored.Care.Where(item => item.OccurredAt >= advance.Checkpoint.AsOf)] : [.. stored.Care];
        return Look(stored, advance.Checkpoint, pending, advance.Events, now);
    }

    private PlantVisit Look(
        StoredPlant stored, PlantCheckpoint plant, IReadOnlyList<CareEvent> pending, IReadOnlyList<PlantEvent> newEvents, DateTimeOffset now)
    {
        var seen = stored.Life.Project(plant, now, pending, _world.Environment);
        return new PlantVisit(
            plant,
            pending,
            newEvents,
            seen,
            stored.Life.PredictNeeds(plant, pending, _world.Environment),
            stored.Life.Look(seen, now, _world.Environment));
    }

    // Locks the gardener's row, so that two requests can't both find no living plant.
    private async Task<bool> HasLivingPlantAsync(Work work, long gardenerId, CancellationToken cancellationToken)
    {
        await using var select = work.Command("""
            SELECT gardener_id FROM dbo.gardener WITH (UPDLOCK, ROWLOCK) WHERE gardener_id = @gardener_id;
            SELECT public_id FROM dbo.plant WHERE gardener_id = @gardener_id AND is_alive = 1;
            """);
        select.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;

        var living = new List<Guid>();
        await using (var reader = await select.ExecuteReaderAsync(cancellationToken))
        {
            await reader.NextResultAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                living.Add(reader.GetGuid(0));
            }
        }

        foreach (var publicId in living)
        {
            var stored = (await LockAsync(work, publicId, cancellationToken))!;
            var visit = await LiveAsync(work, stored, Now(), cancellationToken);
            if (visit.Plant.IsAlive)
            {
                return true;
            }

            // Another request may have saved the death between the query and the lock.
            if (visit.Plant.AsOf != stored.Checkpoint.AsOf)
            {
                await SaveCheckpointAsync(work, stored, visit, cancellationToken);
            }
        }

        return false;
    }

    // Two plants can grow the same branch genome at the same moment, so looking and adding are one locked step.
    private static async Task InsertSportAsync(Work work, long plantId, SportBranch sport, CancellationToken cancellationToken)
    {
        await using var insert = work.Command("""
            INSERT dbo.genome (hash, format_version, sequence, catalogue_version)
            SELECT @hash, @format_version, @sequence, @catalogue_version
            WHERE NOT EXISTS (SELECT 1 FROM dbo.genome WITH (UPDLOCK, HOLDLOCK) WHERE hash = @hash);

            INSERT dbo.plant_sport (plant_id, branch_key, genome_id, arose_at)
            SELECT @plant_id, @branch_key, genome_id, @arose_at
            FROM dbo.genome
            WHERE hash = @hash;
            """);
        insert.Parameters.Add("@hash", SqlDbType.Binary, 32).Value = sport.Genome.Hash.ToArray();
        insert.Parameters.Add("@format_version", SqlDbType.SmallInt).Value = (short)Genome.FormatVersion;
        insert.Parameters.Add("@sequence", SqlDbType.NVarChar, -1).Value = sport.Genome.CanonicalText;
        insert.Parameters.Add("@catalogue_version", SqlDbType.Int).Value = sport.Genome.Catalogue.Version;
        insert.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
        insert.Parameters.Add("@branch_key", SqlDbType.VarChar, 32).Value = sport.Key;
        Work.AddTime(insert, "@arose_at", sport.AroseAt);
        await insert.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<bool> IsRecordedAsync(Work work, StoredPlant stored, Guid requestId, CancellationToken cancellationToken)
    {
        await using var select = work.Command(
            "SELECT 1 FROM dbo.care_event WHERE plant_id = @plant_id AND client_request_id = @client_request_id;");
        select.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = stored.PlantId;
        select.Parameters.Add("@client_request_id", SqlDbType.UniqueIdentifier).Value = requestId;
        return await select.ExecuteScalarAsync(cancellationToken) is not null;
    }

    private static async Task InsertCareAsync(
        Work work, StoredPlant stored, CareAction action, DateTimeOffset occurredAt, Guid requestId, CancellationToken cancellationToken)
    {
        var (code, parameters) = CareCodes.Write(action);
        await using var insert = work.Command("""
            INSERT dbo.care_event (plant_id, action, parameters, occurred_at, client_request_id)
            VALUES (@plant_id, @action, @parameters, @occurred_at, @client_request_id);
            """);
        insert.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = stored.PlantId;
        insert.Parameters.Add("@action", SqlDbType.VarChar, 32).Value = code;
        insert.Parameters.Add("@parameters", SqlDbType.NVarChar, -1).Value = (object?)parameters ?? DBNull.Value;
        Work.AddTime(insert, "@occurred_at", occurredAt);
        insert.Parameters.Add("@client_request_id", SqlDbType.UniqueIdentifier).Value = requestId;
        await insert.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task SaveCheckpointAsync(Work work, StoredPlant stored, PlantVisit visit, CancellationToken cancellationToken)
    {
        await using var update = work.Command("""
            UPDATE dbo.plant
            SET stage = @stage, is_alive = @is_alive, biological_age_s = @biological_age_s, state_as_of = @state_as_of,
                state_format_version = @state_format_version, state = @state, next_event_at = @next_event_at,
                next_event_kind = @next_event_kind, has_sport = @has_sport, rules_version = @rules_version,
                compression_factor = @compression_factor
            WHERE plant_id = @plant_id AND row_version = @row_version;
            """);
        update.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = stored.PlantId;
        update.Parameters.Add("@row_version", SqlDbType.Timestamp).Value = stored.RowVersion;
        AddCheckpoint(update, visit.Plant, stored.Life.PredictNext(visit.Plant, visit.PendingCare, _world.Environment), stored.Genome);
        if (await update.ExecuteNonQueryAsync(cancellationToken) != 1)
        {
            throw new DBConcurrencyException("The plant changed while it was locked, so something writes to it without the lock.");
        }
    }

    private void AddCheckpoint(SqlCommand command, PlantCheckpoint plant, PredictedEvent? next, Genome genome)
    {
        command.Parameters.Add("@stage", SqlDbType.VarChar, 32).Value = LifeStageCodes.ToCode(plant.Stage);
        command.Parameters.Add("@is_alive", SqlDbType.Bit).Value = plant.IsAlive;
        command.Parameters.Add("@biological_age_s", SqlDbType.Float).Value = (double)plant.BiologicalAgeSeconds;
        Work.AddTime(command, "@state_as_of", plant.AsOf);
        command.Parameters.Add("@state_format_version", SqlDbType.SmallInt).Value = (short)PlantState.FormatVersion;
        command.Parameters.Add("@state", SqlDbType.NVarChar, -1).Value = plant.State.Write();

        // When the event can be produced, not when it is dated, or the notice job would come an hour early (ADR 0022).
        Work.AddTime(command, "@next_event_at", next?.ReadyAt);
        command.Parameters.Add("@next_event_kind", SqlDbType.VarChar, 32).Value = (object?)next?.Event.Kind ?? DBNull.Value;
        command.Parameters.Add("@has_sport", SqlDbType.Bit).Value = plant.HasSport;
        command.Parameters.Add("@rules_version", SqlDbType.VarChar, 32).Value = _world.DescribeVersions(genome);
        command.Parameters.Add("@compression_factor", SqlDbType.Float).Value = _world.CompressionFactor;
    }

    /// <summary>A plant as read under the lock.</summary>
    private sealed record StoredPlant(
        long PlantId,
        long GardenerId,
        string? Name,
        byte[] RowVersion,
        Genome Genome,
        PlantLife Life,
        PlantCheckpoint Checkpoint,
        bool IsAtStart,
        List<CareEvent> Care);
}
