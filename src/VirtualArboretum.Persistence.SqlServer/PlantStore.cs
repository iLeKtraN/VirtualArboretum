using System.Data;
using System.Globalization;
using System.Text.Json.Nodes;
using System.Threading.Channels;
using Microsoft.Data.SqlClient;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Rules;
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
public sealed partial class PlantStore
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
    /// Plants a founder seed in a free place, whose life starts at the next step boundary.
    /// </summary>
    /// <param name="gardenerId">Whose plant it is.</param>
    /// <param name="founderCode">Which founder, such as <c>annual-01</c>.</param>
    /// <param name="randomSeed">The plant's own seed for chance, which must be different for every plant.</param>
    /// <param name="name">What the gardener calls it, or null.</param>
    /// <param name="spot">Where to plant it. Outdoors needs a place.</param>
    /// <param name="isFromDrawer">Whether it uses up a seed that the gardener has taken (docs/spec/phase-2.md, R28). The oldest goes first.</param>
    /// <param name="number">Which place in the spot, or null for the first free one.</param>
    /// <param name="start">Whether it is a seed or a sapling (F30).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public Task<PlantingResult> PlantFounderAsync(
        long gardenerId, string founderCode, long randomSeed, string? name = null, Spot spot = Spot.Greenhouse, bool isFromDrawer = false,
        int? number = null, PlantStart start = PlantStart.Seed, CancellationToken cancellationToken = default) =>
        PlantAsync(gardenerId, new Seed(founderCode, Pod: null, isFromDrawer, start), randomSeed, name, spot, number, cancellationToken);

    /// <summary>Sows a seed that the gardener bred, which uses it up (ADR 0036, B8). The first left of its pod is taken.</summary>
    /// <param name="gardenerId">Whose plant it is.</param>
    /// <param name="podId">The pod it came from.</param>
    /// <param name="randomSeed">The plant's own seed for chance, which must be different for every plant.</param>
    /// <param name="name">What the gardener calls it, or null.</param>
    /// <param name="spot">Where to plant it. Outdoors needs a place.</param>
    /// <param name="number">Which place in the spot, or null for the first free one.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public Task<PlantingResult> PlantBredAsync(
        long gardenerId, Guid podId, long randomSeed, string? name = null, Spot spot = Spot.Greenhouse, int? number = null,
        CancellationToken cancellationToken = default) =>
        PlantAsync(gardenerId, new Seed(FounderCode: null, podId, IsFromDrawer: true, PlantStart.Seed), randomSeed, name, spot, number, cancellationToken);

    /// <summary>Sows a seed that the gardener found in the wild, which uses it up (ADR 0046).</summary>
    /// <param name="gardenerId">Whose plant it is.</param>
    /// <param name="findId">The find.</param>
    /// <param name="randomSeed">The plant's own seed for chance, which must be different for every plant.</param>
    /// <param name="name">What the gardener calls it, or null.</param>
    /// <param name="spot">Where to plant it. Outdoors needs a place.</param>
    /// <param name="number">Which place in the spot, or null for the first free one.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public Task<PlantingResult> PlantFoundAsync(
        long gardenerId, Guid findId, long randomSeed, string? name = null, Spot spot = Spot.Greenhouse, int? number = null,
        CancellationToken cancellationToken = default) =>
        PlantAsync(gardenerId, new Seed(FounderCode: null, Pod: null, IsFromDrawer: true, PlantStart.Seed, findId), randomSeed, name, spot, number, cancellationToken);

    /// <summary>Sows a seed that somebody gave the gardener, which uses it up (ADR 0048). The first left of the gift is taken.</summary>
    /// <param name="gardenerId">Whose plant it is.</param>
    /// <param name="giftId">The gift.</param>
    /// <param name="randomSeed">The plant's own seed for chance, which must be different for every plant.</param>
    /// <param name="name">What the gardener calls it, or null.</param>
    /// <param name="spot">Where to plant it. Outdoors needs a place.</param>
    /// <param name="number">Which place in the spot, or null for the first free one.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public Task<PlantingResult> PlantGivenAsync(
        long gardenerId, Guid giftId, long randomSeed, string? name = null, Spot spot = Spot.Greenhouse, int? number = null,
        CancellationToken cancellationToken = default) =>
        PlantAsync(gardenerId, new Seed(FounderCode: null, Pod: null, IsFromDrawer: true, PlantStart.Seed, Gift: giftId), randomSeed, name, spot, number, cancellationToken);

    private async Task<PlantingResult> PlantAsync(
        long gardenerId, Seed seed, long randomSeed, string? name, Spot spot, int? number, CancellationToken cancellationToken)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        var garden = await LockGardenAsync(work, gardenerId, cancellationToken);
        await TurnDaysAsync(work, gardenerId, garden, Now(), cancellationToken);
        var home = spot == Spot.Outdoors ? await PlaceStore.ReadPlaceOfAsync(work, gardenerId, cancellationToken) : null;
        if (spot == Spot.Outdoors && home is null)
        {
            return new PlantingResult(PlantingOutcome.NoPlace, null);
        }

        if (FindPlace(garden, spot, number) is not { } place || garden.ContainsKey(place))
        {
            return new PlantingResult(PlantingOutcome.PlaceIsTaken, null);
        }

        long genomeId;
        Genome genome;
        long? bredSeedId, pollinationId, varietyId, wildFindId;
        (long Gift, byte Number)? given;
        await using (var find = work.Command(seed.Gift is not null
            ? """
            SELECT TOP (1) g.genome_id, g.sequence, g.catalogue_version, NULL, NULL, t.variety_id, NULL, t.seed_gift_id, s.seed_number
            FROM dbo.seed_gift AS t
            JOIN dbo.given_seed AS s WITH (FORCESEEK) ON s.seed_gift_id = t.seed_gift_id
            JOIN dbo.genome AS g ON g.genome_id = s.genome_id
            WHERE t.public_id = @gift AND t.gardener_id = @gardener_id AND s.plant_id IS NULL AND s.gone_at IS NULL
            ORDER BY s.seed_number;
            """
            : seed.Find is not null
            ? """
            SELECT g.genome_id, g.sequence, g.catalogue_version, NULL, NULL, NULL, w.wild_find_id, NULL, NULL
            FROM dbo.wild_find AS w
            JOIN dbo.genome AS g ON g.genome_id = w.genome_id
            WHERE w.public_id = @find AND w.gardener_id = @gardener_id AND w.gone_at IS NULL
                AND NOT EXISTS (SELECT 1 FROM dbo.plant AS p WITH (FORCESEEK) WHERE p.wild_find_id = w.wild_find_id);
            """
            : seed.Pod is null
            ? """
            SELECT g.genome_id, g.sequence, g.catalogue_version, NULL, NULL, NULL, NULL, NULL, NULL
            FROM dbo.founder AS f
            JOIN dbo.genome AS g ON g.genome_id = f.genome_id
            WHERE f.code = @code;
            """
            : $"""
            SELECT TOP (1) g.genome_id, g.sequence, g.catalogue_version, b.bred_seed_id, o.pollination_id, {PlantKind.VarietyOf("o", "p", "giver")}, NULL, NULL, NULL
            FROM dbo.pollination AS o
            JOIN dbo.plant AS p ON p.plant_id = o.plant_id
            LEFT JOIN dbo.plant AS giver WITH (FORCESEEK) ON giver.plant_id = o.pollen_plant_id
            JOIN dbo.bred_seed AS b WITH (FORCESEEK) ON b.pollination_id = o.pollination_id
            JOIN dbo.genome AS g ON g.genome_id = b.genome_id
            WHERE o.public_id = @pod AND p.gardener_id = @gardener_id AND b.plant_id IS NULL AND b.gone_at IS NULL
            ORDER BY b.seed_number;
            """))
        {
            find.Parameters.Add("@code", SqlDbType.VarChar, 32).Value = (object?)seed.FounderCode ?? DBNull.Value;
            find.Parameters.Add("@pod", SqlDbType.UniqueIdentifier).Value = (object?)seed.Pod ?? DBNull.Value;
            find.Parameters.Add("@find", SqlDbType.UniqueIdentifier).Value = (object?)seed.Find ?? DBNull.Value;
            find.Parameters.Add("@gift", SqlDbType.UniqueIdentifier).Value = (object?)seed.Gift ?? DBNull.Value;
            find.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
            await using var reader = await find.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return new PlantingResult(seed.FounderCode is not null ? PlantingOutcome.UnknownFounder : PlantingOutcome.NotInDrawer, null);
            }

            genomeId = reader.GetInt64(0);
            genome = Genome.Parse(reader.GetString(1), _world.GetCatalogue(reader.GetInt32(2)));
            (bredSeedId, pollinationId) = reader.IsDBNull(3) ? ((long?)null, (long?)null) : (reader.GetInt64(3), reader.GetInt64(4));
            varietyId = reader.IsDBNull(5) ? null : Convert.ToInt64(reader.GetValue(5), null);
            wildFindId = reader.IsDBNull(6) ? null : reader.GetInt64(6);
            given = reader.IsDBNull(7) ? null : (reader.GetInt64(7), reader.GetByte(8));
        }

        var now = Now();
        await EnsureGardenAsync(work, gardenerId, now, cancellationToken);
        var plantedAt = StepGrid.AtOrAfter(now);
        var (publicId, plantId) = await InsertPlantAsync(
            work, new NewPlant(gardenerId, place, genomeId, genome, name, randomSeed, plantedAt, seed.Start, pollinationId, varietyId, WildFindId: wildFindId, SeedGiftId: given?.Gift), cancellationToken);

        // Without a seed nothing is committed, so the plant above was never there.
        if (seed is { IsFromDrawer: true, FounderCode: { } code } && !await UseTakenSeedAsync(work, gardenerId, code, plantId, cancellationToken))
        {
            return new PlantingResult(PlantingOutcome.NotInDrawer, null);
        }

        // The garden is locked, so nobody else can sow the same one.
        if (bredSeedId is { } bred)
        {
            await Pods.UseSeedAsync(work, bred, plantId, cancellationToken);
        }

        if (given is var (gift, seedNumber))
        {
            await using var use = work.Command("UPDATE dbo.given_seed SET plant_id = @plant_id WHERE seed_gift_id = @gift AND seed_number = @number;");
            use.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
            use.Parameters.Add("@gift", SqlDbType.BigInt).Value = gift;
            use.Parameters.Add("@number", SqlDbType.TinyInt).Value = seedNumber;
            await use.ExecuteNonQueryAsync(cancellationToken);
        }

        if (home is not null)
        {
            await PutAsync(work, plantId, plantedAt, home.Hexagon.Code, now, cancellationToken);
        }

        // What happens next depends on the spot, which needs the plant's row first.
        var stored = (await LockAsync(work, publicId, cancellationToken))!;
        await SaveCheckpointAsync(work, stored, await LiveAsync(work, stored, now, cancellationToken), cancellationToken);
        await CommitAsync(work, cancellationToken);
        return new PlantingResult(PlantingOutcome.Planted, publicId);
    }

    // At the start of its life. The caller lives it on and saves it.
    private async Task<(Guid PublicId, long PlantId)> InsertPlantAsync(Work work, NewPlant plant, CancellationToken cancellationToken)
    {
        var life = _world.CreateLife(plant.Genome, plant.RandomSeed, plant.PlantedAt, _world.CurrentRules.Version, plant.Start, plant.StartWater);
        var start = life.Start();

        await using var insert = work.Command("""
            INSERT dbo.plant
                (gardener_id, genome_id, name, random_seed, planted_at, stage, is_alive, biological_age_s, state_as_of,
                 state_format_version, state, next_event_at, next_event_kind, has_sport, rules_version, compression_factor, place_code, pollination_id, variety_id,
                 start_code, flowering, woke_at, size_share, pruned_heads, new_heads, height_seconds, node_seconds, start_moisture, wild_find_id, seed_gift_id)
            OUTPUT inserted.public_id, inserted.plant_id
            VALUES
                (@gardener_id, @genome_id, @name, @random_seed, @planted_at, @stage, @is_alive, @biological_age_s, @state_as_of,
                 @state_format_version, @state, @next_event_at, @next_event_kind, @has_sport, @rules_version, @compression_factor, @place_code, @pollination_id, @variety_id,
                 @start_code, @flowering, @woke_at, @size_share, @pruned_heads, @new_heads, @height_seconds, @node_seconds, @start_moisture, @wild_find_id, @seed_gift_id);
            """);
        insert.Parameters.Add("@start_code", SqlDbType.VarChar, 32).Value = StartCodes.ToCode(plant.Start);
        insert.Parameters.Add("@place_code", SqlDbType.VarChar, 32).Value = plant.Place.Code;
        insert.Parameters.Add("@pollination_id", SqlDbType.BigInt).Value = (object?)plant.PollinationId ?? DBNull.Value;
        insert.Parameters.Add("@variety_id", SqlDbType.BigInt).Value = (object?)plant.VarietyId ?? DBNull.Value;
        insert.Parameters.Add("@wild_find_id", SqlDbType.BigInt).Value = (object?)plant.WildFindId ?? DBNull.Value;
        insert.Parameters.Add("@seed_gift_id", SqlDbType.BigInt).Value = (object?)plant.SeedGiftId ?? DBNull.Value;
        insert.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = plant.GardenerId;
        insert.Parameters.Add("@genome_id", SqlDbType.BigInt).Value = plant.GenomeId;
        insert.Parameters.Add("@name", SqlDbType.NVarChar, 40).Value = (object?)plant.Name ?? DBNull.Value;
        insert.Parameters.Add("@random_seed", SqlDbType.BigInt).Value = plant.RandomSeed;
        Work.AddTime(insert, "@planted_at", plant.PlantedAt);
        AddCheckpoint(insert, start, next: null, plant.Genome);
        var water = insert.Parameters.Add("@start_moisture", SqlDbType.Decimal);
        (water.Precision, water.Scale) = (9, PlantState.Decimals);
        water.Value = plant.StartWater is { } level ? (decimal)level : DBNull.Value;
        await using var reader = await insert.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return (reader.GetGuid(0), reader.GetInt64(1));
    }

    /// <summary>Brings a plant up to the current step and saves it, and then what happened between it and others. Null if there is no such plant in a garden.</summary>
    public async Task<PlantVisit?> CatchUpAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        await TurnDaysOfAsync(publicId, cancellationToken);
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        if (await LockAsync(work, publicId, cancellationToken) is not { Place: not null } stored)
        {
            return null;
        }

        var visit = await LiveAsync(work, stored, Now(), cancellationToken);
        if (visit.Plant.AsOf != stored.Checkpoint.AsOf)
        {
            await SaveCheckpointAsync(work, stored, visit, cancellationToken);
        }

        await CommitAsync(work, cancellationToken);
        await SettleGardenAsync(stored.GardenerId, cancellationToken);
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
        var surroundings = await Surroundings.LoadAsync(
            work, _world, stored.PlantId, from: stored.Life.Start().AsOf, to: saved.AsOf, rests: stored.Life.Rest is not null, cancellationToken);
        var (moments, end) = stored.Life.Replay(saved.AsOf, care, surroundings.Environment);
        saved = saved.SizeShare is null ? KeepGrowth(saved, end) : saved; // what was never saved can't differ
        saved = saved with { HeightSeconds = saved.HeightSeconds ?? end.HeightSeconds };
        var isExact = end with { State = saved.State } == saved && end.State.Write() == saved.State.Write();
        return new ReplayedLife(moments, isExact);
    }

    /// <summary>
    /// The living plants with something to tell: catching them up now would produce their next event (ADR 0001). One
    /// outdoors is also looked at every hour, for frost to come and because the weather ahead can change.
    /// </summary>
    public Task<List<Guid>> FindDuePlantsAsync(CancellationToken cancellationToken = default) => Work.ReadAsync(
        _connectionString,
        """
        SELECT p.public_id
        FROM dbo.plant AS p
        WHERE p.is_alive = 1 AND p.place_code IS NOT NULL AND p.place_code NOT LIKE 'park[_]%' -- nobody is told anything of those
            AND (p.next_event_at <= @now
                OR (p.state_as_of <= @hour_ago
                    AND (SELECT TOP (1) s.spot_code FROM dbo.plant_spot AS s WHERE s.plant_id = p.plant_id ORDER BY s.since DESC) = 'outdoors'))
        ORDER BY p.next_event_at;
        """,
        reader => reader.GetGuid(0),
        cancellationToken,
        ("@now", Now()),
        ("@hour_ago", Now() - StepGrid.Step));

    /// <summary>Catches a plant up, then records care given now. Null if there is no such plant in a garden.</summary>
    /// <param name="publicId">The plant.</param>
    /// <param name="action">What the gardener did.</param>
    /// <param name="requestId">Names this request, so that sending it again doesn't count twice.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public Task<CareResult?> RecordCareAsync(Guid publicId, CareAction action, Guid requestId, CancellationToken cancellationToken = default) =>
        RecordCareAsync(publicId, action, requestId, onlyIfRoom: false, cancellationToken);

    /// <summary>
    /// Waters or feeds every plant in the garden that has room for it, not only the thirsty and hungry ones, so that they
    /// stay in step (docs/spec/phase-3.md, F5). Returns how many got some.
    /// </summary>
    /// <remarks>
    /// Each plant is a transaction of its own. If it stops halfway, sending the same request again does the rest and
    /// counts them all.
    /// </remarks>
    /// <param name="gardenerId">Whose garden.</param>
    /// <param name="action">To water or to feed.</param>
    /// <param name="requestId">Names this request, so that sending it again doesn't count twice.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<int> CareForAllAsync(long gardenerId, CareAction action, Guid requestId, CancellationToken cancellationToken = default)
    {
        await TurnDaysAsync(gardenerId, cancellationToken); // a seed that came up since anyone looked gets some too
        var plants = await Work.ReadAsync(
            _connectionString,
            $"SELECT public_id FROM dbo.plant {OfGardener} WHERE gardener_id = @gardener_id AND place_code IS NOT NULL AND is_alive = 1 ORDER BY plant_id;",
            reader => reader.GetGuid(0),
            cancellationToken,
            ("@gardener_id", gardenerId));

        var caredFor = 0;
        foreach (var plant in plants)
        {
            var result = await RecordCareAsync(plant, action, requestId, onlyIfRoom: true, cancellationToken);
            caredFor += result?.Outcome is CareOutcome.Recorded or CareOutcome.AlreadyRecorded ? 1 : 0;
        }

        return caredFor;
    }

    private async Task<CareResult?> RecordCareAsync(
        Guid publicId, CareAction action, Guid requestId, bool onlyIfRoom, CancellationToken cancellationToken)
    {
        await TurnDaysOfAsync(publicId, cancellationToken);
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        if (action == CareAction.PruneSpentFlowers)
        {
            await SettleForCutAsync(work, publicId, cancellationToken);
        }

        if (await LockAsync(work, publicId, cancellationToken) is not { Place: not null } stored)
        {
            return null;
        }

        var now = NoEarlierThanSaved(Now(), stored);
        var visit = await LiveAsync(work, stored, now, cancellationToken);
        var outcome =
            await IsRecordedAsync(work, stored, requestId, cancellationToken) ? CareOutcome.AlreadyRecorded
            : !visit.Plant.IsAlive ? CareOutcome.PlantIsDead
            : visit.Spot.IsResting ? CareOutcome.PlantIsResting
            : onlyIfRoom && (visit.IsAsleep || !HasRoom(visit.Seen.State.Needs, action)) ? CareOutcome.NoRoom
            : action == CareAction.Touch && !stored.Life.IsFirstTouch(visit.Plant, visit.PendingCare, now, stored.Surroundings.Environment) ? CareOutcome.TouchNotRecorded
            : CareOutcome.Recorded;

        if (outcome == CareOutcome.Recorded)
        {
            await InsertCareAsync(work, stored, action, now, requestId, cancellationToken);
            await NoticeWriter.CancelCareAsync(work, stored.PlantId, isMove: false, cancellationToken);
            var given = (await ReadCareAsync(work, stored.PlantId, now, cancellationToken))[^1]; // with the pods that a cut leaves
            visit = Look(stored, visit.Plant, [.. visit.PendingCare, given], visit.NewEvents, now);
        }

        // New care changes what happens next, even when the plant hasn't moved on.
        if (outcome == CareOutcome.Recorded || visit.Plant.AsOf != stored.Checkpoint.AsOf)
        {
            await SaveCheckpointAsync(work, stored, visit, cancellationToken);
        }

        await CommitAsync(work, cancellationToken);
        await SettleGardenAsync(stored.GardenerId, cancellationToken);
        return new CareResult(outcome, visit);
    }

    // A cut leaves the flowers with a pod, so all pods of the hours before have to be there first: those that insects made, and the one that the
    // plant made by itself (ADR 0041).
    private async Task SettleForCutAsync(Work work, Guid publicId, CancellationToken cancellationToken)
    {
        await using var select = work.Command("SELECT gardener_id FROM dbo.plant WHERE public_id = @public_id;");
        select.Parameters.Add("@public_id", SqlDbType.UniqueIdentifier).Value = publicId;
        if (await select.ExecuteScalarAsync(cancellationToken) is not long gardenerId)
        {
            return;
        }

        var garden = await LockGardenAsync(work, gardenerId, cancellationToken);
        if (await LockAsync(work, publicId, cancellationToken) is not { Place: not null } stored)
        {
            return;
        }

        var now = NoEarlierThanSaved(Now(), stored);
        var visit = await LiveAsync(work, stored, now, cancellationToken);
        if (visit.Plant.AsOf != stored.Checkpoint.AsOf)
        {
            await SaveCheckpointAsync(work, stored, visit, cancellationToken);
        }

        await SettleGardenAsync(work, gardenerId, garden, now, cancellationToken);
    }

    // Up to the line where water starts to overflow, and as much food as one feed gives without becoming too much.
    private bool HasRoom(PlantNeeds needs, CareAction action)
    {
        var rules = _world.CurrentRules.Needs;
        return action switch
        {
            CareAction.Water => needs.Hydration <= rules.Water.MoistLine,
            CareAction.Feed => needs.Nutrients + rules.Feed.Amount <= 1,
            _ => throw new ArgumentOutOfRangeException(nameof(action), action, "Only water and food are for all plants."),
        };
    }

    /// <summary>
    /// Moves a plant to another place (F6). If a living plant is there, the two change places. Between the greenhouse and
    /// outdoors it counts from the start of the hour it is made in, as care does (R5). Nothing moves if one of them is too tall for the greenhouse.
    /// </summary>
    /// <param name="publicId">The plant.</param>
    /// <param name="spot">Where to. Outdoors needs a place on the map.</param>
    /// <param name="number">Which place there, or null for the first free one, which is its own if it is there already.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<MoveResult> MoveAsync(Guid publicId, Spot spot, int? number = null, CancellationToken cancellationToken = default)
    {
        var owner = await Work.ReadAsync(
            _connectionString,
            "SELECT gardener_id FROM dbo.plant WHERE public_id = @public_id;",
            reader => reader.GetInt64(0),
            cancellationToken,
            ("@public_id", publicId));
        if (owner.Count == 0)
        {
            return new MoveResult(MoveOutcome.NoSuchPlant, null);
        }

        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        var garden = await LockGardenAsync(work, owner[0], cancellationToken);
        await TurnDaysAsync(work, owner[0], garden, Now(), cancellationToken);
        if (await LockAsync(work, publicId, cancellationToken) is not { Place: { } from } stored)
        {
            return new MoveResult(MoveOutcome.NoSuchPlant, null);
        }

        var home = await PlaceStore.ReadPlaceOfAsync(work, stored.GardenerId, cancellationToken);
        if (spot == Spot.Outdoors && home is null)
        {
            return new MoveResult(MoveOutcome.NoPlace, null);
        }

        if ((number is null && from.Spot == spot ? from : FindPlace(garden, spot, number)) is not { } to)
        {
            return new MoveResult(MoveOutcome.PlaceIsTaken, null);
        }

        // Nothing is saved until both are known to be alive. A plant found dead here is saved the next time it is looked at.
        var other = to != from && garden.TryGetValue(to, out var otherId) ? await LockAsync(work, otherId, cancellationToken) : null;
        var otherVisit = other is null ? null : await MoveAsync(work, other, ZoneOf(from), cancellationToken);
        if (otherVisit is { Plant.IsAlive: false })
        {
            return new MoveResult(MoveOutcome.PlaceIsTaken, null);
        }

        var visit = await MoveAsync(work, stored, ZoneOf(to), cancellationToken);
        if ((visit.Plant.IsAlive && IsTooTall(visit, from, to)) || (otherVisit is not null && IsTooTall(otherVisit, to, from)))
        {
            return new MoveResult(MoveOutcome.TooTall, null);
        }

        if (!visit.Plant.IsAlive && other is not null)
        {
            return new MoveResult(MoveOutcome.PlantIsDead, visit);
        }

        if (visit.Plant.IsAlive && to != from)
        {
            if (other is null)
            {
                await LeavePlaceAsync(work, stored, visit.Plant, cancellationToken);
            }

            await using var update = work.Command("""
                UPDATE dbo.plant
                SET place_code = IIF(plant_id = @plant_id, @to, @from)
                WHERE plant_id IN (@plant_id, @other_id);
                """);
            update.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = stored.PlantId;
            update.Parameters.Add("@other_id", SqlDbType.BigInt).Value = (object?)other?.PlantId ?? DBNull.Value;
            update.Parameters.Add("@to", SqlDbType.VarChar, 32).Value = to.Code;
            update.Parameters.Add("@from", SqlDbType.VarChar, 32).Value = from.Code;
            await update.ExecuteNonQueryAsync(cancellationToken);
        }

        await CommitAsync(work, cancellationToken);
        return new MoveResult(visit.Plant.IsAlive ? MoveOutcome.Moved : MoveOutcome.PlantIsDead, visit);

        bool IsTooTall(PlantVisit moved, GardenPlace before, GardenPlace after) =>
            before.Spot == Spot.Outdoors && after.Spot == Spot.Greenhouse && moved.Looks.HeightCm > _world.GardenRules.Greenhouse.CeilingCm;

        string? ZoneOf(GardenPlace place) => place.Spot == Spot.Outdoors ? home?.Hexagon.Code : null;
    }

    /// <summary>
    /// Clears a plant from its place for good, dead or alive (F7, F8). A living one is caught up first and then lives no
    /// further. False if there is no such plant in a garden.
    /// </summary>
    public async Task<bool> ClearAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        var owner = await Work.ReadAsync(
            _connectionString, "SELECT gardener_id FROM dbo.plant WHERE public_id = @public_id;", reader => reader.GetInt64(0), cancellationToken, ("@public_id", publicId));
        if (owner.Count == 0)
        {
            return false;
        }

        // The soil stays behind, so the garden is locked, and as always before its plants.
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        var garden = await LockGardenAsync(work, owner[0], cancellationToken);
        var clock = Now();
        await SettleGardenAsync(work, owner[0], garden, clock, cancellationToken); // its pods have to be there before they fall
        if (await LockAsync(work, publicId, cancellationToken) is not { Place: { } place } stored)
        {
            return false;
        }

        var now = NoEarlierThanSaved(clock, stored);
        var visit = await LiveAsync(work, stored, now, cancellationToken);
        await SaveCheckpointAsync(work, stored, visit, cancellationToken);
        await LeavePlaceAsync(work, stored, visit.Plant, cancellationToken);
        if (place.Spot == Spot.Outdoors)
        {
            await LetSeedsFallAsync(work, stored.GardenerId, stored.PlantId, visit.Plant, now, cancellationToken);
        }

        await TakeAwayAsync(work, stored.PlantId, now, hasRotted: false, cancellationToken);
        await CommitAsync(work, cancellationToken);
        return true;
    }

    private static async Task TakeAwayAsync(Work work, long plantId, DateTimeOffset at, bool hasRotted, CancellationToken cancellationToken)
    {
        await using var clear = work.Command("""
            UPDATE dbo.plant SET place_code = NULL, cleared_at = @at, has_rotted = @has_rotted WHERE plant_id = @plant_id;

            UPDATE d
            SET status_code = 'cancelled', next_attempt_at = NULL
            FROM dbo.notice_delivery AS d
            JOIN dbo.notice AS n ON n.notice_id = d.notice_id
            WHERE d.status_code = 'pending' AND n.plant_id = @plant_id;
            """);
        clear.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
        clear.Parameters.Add("@has_rotted", SqlDbType.Bit).Value = hasRotted;
        Work.AddTime(clear, "@at", at);
        await clear.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>
    /// Sets a gardener's place. Their plants outdoors go with it from this hour (R4). The hexagon's
    /// climate must be there already.
    /// </summary>
    public async Task SetPlaceAsync(long gardenerId, Hexagon hexagon, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(hexagon);
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        var garden = await LockGardenAsync(work, gardenerId, cancellationToken);
        var clock = Now();
        await TurnDaysAsync(work, gardenerId, garden, clock, cancellationToken);
        if (await PlaceStore.ReadPlaceOfAsync(work, gardenerId, cancellationToken) is { } before && before.Hexagon != hexagon)
        {
            await MoveSoilAsync(work, gardenerId, garden, before.Hexagon, hexagon, clock, cancellationToken);
        }

        foreach (var (_, publicId) in garden.Where(entry => entry.Key.Spot == Spot.Outdoors))
        {
            await MoveAsync(work, (await LockAsync(work, publicId, cancellationToken))!, hexagon.Code, cancellationToken);
        }

        // Last, because a plant that is being caught up elsewhere may have a notice to write for this gardener.
        await using (var update = work.Command("UPDATE dbo.gardener SET zone_code = @zone WHERE gardener_id = @gardener_id;"))
        {
            PlaceStore.AddZone(update, hexagon.Code);
            update.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
            await update.ExecuteNonQueryAsync(cancellationToken);
        }

        await CommitAsync(work, cancellationToken);
    }

    // Lives up to now where it was, puts it in its new spot and looks at it there.
    private async Task<PlantVisit> MoveAsync(Work work, StoredPlant stored, string? zone, CancellationToken cancellationToken)
    {
        var now = NoEarlierThanSaved(Now(), stored);
        var visit = await LiveAsync(work, stored, now, cancellationToken);
        var isMoved = visit.Plant.IsAlive && stored.Surroundings.ZoneCode != zone;
        if (isMoved)
        {
            await PutAsync(work, stored.PlantId, visit.Plant.AsOf, zone, now, cancellationToken);
            stored.Surroundings = await LoadSurroundingsAsync(work, stored, visit.Plant.AsOf, visit.Plant.AsOf, cancellationToken);
            await NoticeWriter.CancelCareAsync(work, stored.PlantId, isMove: true, cancellationToken);
            visit = Look(stored, visit.Plant, visit.PendingCare, visit.NewEvents, now);
            await TellFrostAsync(work, stored, visit, now, cancellationToken);
        }

        if (isMoved || visit.Plant.AsOf != stored.Checkpoint.AsOf)
        {
            await SaveCheckpointAsync(work, stored, visit, cancellationToken);
        }

        return visit;
    }

    // A second move in the same hour takes the first one's place.
    private static async Task PutAsync(Work work, long plantId, DateTimeOffset since, string? zone, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var put = work.Command("""
            UPDATE dbo.plant_spot SET spot_code = @spot, zone_code = @zone, moved_at = @now WHERE plant_id = @plant_id AND since = @since;
            IF @@ROWCOUNT = 0
                INSERT dbo.plant_spot (plant_id, since, spot_code, zone_code, moved_at) VALUES (@plant_id, @since, @spot, @zone, @now);

            -- Back where it was before this hour: it never moved.
            DELETE dbo.plant_spot
            WHERE plant_id = @plant_id AND since = @since
                AND ISNULL(@zone, '') = ISNULL((
                    SELECT TOP (1) before.zone_code FROM dbo.plant_spot AS before
                    WHERE before.plant_id = @plant_id AND before.since < @since ORDER BY before.since DESC), '');
            """);
        put.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
        put.Parameters.Add("@spot", SqlDbType.VarChar, 32).Value = SpotCodes.ToCode(zone is null ? Spot.Greenhouse : Spot.Outdoors);
        PlaceStore.AddZone(put, zone);
        Work.AddTime(put, "@since", since);
        Work.AddTime(put, "@now", now);
        await put.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task TellFrostAsync(Work work, StoredPlant stored, PlantVisit visit, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!stored.IsWild && !stored.IsInPark && visit.Spot.FrostAt is { } frostAt && !stored.Surroundings.HasFrozenLately(now))
        {
            work.Deliveries.AddRange(await NoticeWriter.TellFrostAsync(
                work, stored.GardenerId, stored.PlantId, stored.Name, frostAt, _world, now, cancellationToken));
        }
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

    private Task<StoredPlant?> LockAsync(Work work, Guid publicId, CancellationToken cancellationToken) =>
        ReadPlantAsync(work, publicId, isVisited: false, cancellationToken);

    // A visited one is read as it was at the moment the visit began, without a lock.
    private async Task<StoredPlant?> ReadPlantAsync(Work work, Guid publicId, bool isVisited, CancellationToken cancellationToken)
    {
        long plantId, gardenerId;
        string? name;
        GardenPlace? place;
        byte[] rowVersion;
        PlantLife life;
        PlantCheckpoint checkpoint;
        Genome genome;
        DateTimeOffset plantedAt;
        VarietyLooks? variety;
        DateTimeOffset? nextDayAt;
        bool isSelfSown, isWild;
        await using (var select = work.Command($"""
            SELECT p.plant_id, p.row_version, p.random_seed, p.planted_at, p.stage, p.is_alive, p.biological_age_s,
                   p.state_as_of, p.state_format_version, CAST(p.state AS nvarchar(max)), p.has_sport,
                   g.sequence, g.catalogue_version, p.gardener_id, p.name, p.rested_hours, p.place_code, p_variety.looks, p.woke_at, p.start_code,
                   p.size_share, p.pruned_heads, p.new_heads, p.height_seconds, p.node_seconds,
                   -- Whoever holds the lock on a plant outdoors is the only one who could change this, so nobody has to be waited for.
                   (SELECT g.next_day_at FROM dbo.garden AS g WITH ({(isVisited ? "" : "READUNCOMMITTED, ")}FORCESEEK) WHERE g.gardener_id = p.gardener_id),
                   p.start_moisture,
                   IIF(p.start_moisture IS NULL OR p.name IS NOT NULL OR EXISTS (SELECT 1 FROM dbo.care_event AS c WITH (FORCESEEK) WHERE c.plant_id = p.plant_id), 0, 1),
                   {PlantKind.ColumnsOf("p")}
            FROM dbo.plant AS p {(isVisited ? "" : "WITH (UPDLOCK, ROWLOCK)")}
            JOIN dbo.genome AS g ON g.genome_id = p.genome_id
            {PlantKind.JoinsOf("p")}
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
            name = Work.TextOrNull(reader, 14) ?? PlantKind.Read(reader, 28).Name;
            variety = Work.TextOrNull(reader, 17) is { } looks ? VarietyLooks.Parse(looks) : null;
            place = Work.TextOrNull(reader, 16) is { } code ? GardenPlace.FromCode(code) : null;
            nextDayAt = reader.IsDBNull(25) ? null : reader.GetDateTimeOffset(25);
            (isSelfSown, isWild) = (!reader.IsDBNull(26), reader.GetInt32(27) == 1);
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
                RestedSteps = reader.GetInt32(15),
                WokeAt = reader.IsDBNull(18) ? null : reader.GetDateTimeOffset(18),
                SizeShare = reader.IsDBNull(20) ? null : PlantState.Round((double)reader.GetDecimal(20)),
                PrunedHeads = reader.GetInt16(21),
                NewHeads = PlantState.Round((double)reader.GetDecimal(22)),
                HeightSeconds = reader.IsDBNull(23) ? null : reader.GetInt64(23),
                NodeSeconds = reader.GetInt64(24),
            };
            genome = Genome.Parse(reader.GetString(11), _world.GetCatalogue(reader.GetInt32(12)));
            life = _world.CreateLife(
                genome, reader.GetInt64(2), plantedAt, checkpoint.State.Development.LifeRulesVersion, StartCodes.FromCode(reader.GetString(19)),
                reader.IsDBNull(26) ? null : PlantState.Round((double)reader.GetDecimal(26)));
        }

        // A separate statement, so that it sees all care saved before this transaction got the lock.
        var isAtStart = checkpoint.AsOf == plantedAt;
        var care = await ReadCareAsync(work, plantId, isAtStart ? DateTimeOffset.MinValue : checkpoint.AsOf, cancellationToken);
        return new StoredPlant(plantId, gardenerId, name, place, rowVersion, genome, life, checkpoint, isAtStart, care, variety, nextDayAt, isSelfSown, isWild, isVisited);
    }

    // At or after the checkpoint: care on the boundary itself belongs to the step still to be lived. A plant at its
    // start also has care from the hour before.
    private static async Task<List<CareEvent>> ReadCareAsync(Work work, long plantId, DateTimeOffset from, CancellationToken cancellationToken)
    {
        await using var select = work.Command("""
            SELECT c.occurred_at, c.action, CAST(c.parameters AS nvarchar(max)), IIF(c.action = 'prune', (
                -- The pod that it makes by itself comes when the hour is over in which its flowers end.
                SELECT STRING_AGG(CONCAT(o.flowering, ':', o.head_number), ',') FROM dbo.pollination AS o WITH (FORCESEEK)
                WHERE o.plant_id = c.plant_id AND o.pod_number IS NOT NULL AND o.head_number IS NOT NULL AND o.branch_key IS NULL
                    AND o.pollinated_at <= c.occurred_at AND (o.way_code <> 'by_itself' OR o.pollinated_at < DATETRUNC(HOUR, c.occurred_at))), NULL)
            FROM dbo.care_event AS c WITH (FORCESEEK)
            WHERE c.plant_id = @plant_id AND c.occurred_at >= @from
            ORDER BY c.occurred_at, c.care_event_id;
            """);
        select.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
        Work.AddTime(select, "@from", from);

        var care = new List<CareEvent>();
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var parameters = await reader.IsDBNullAsync(2, cancellationToken) ? null : reader.GetString(2);
            var pods = Work.TextOrNull(reader, 3)?.Split(',').Select(pod => pod.Split(':').Select(number => int.Parse(number, CultureInfo.InvariantCulture)).ToArray());
            care.Add(new CareEvent(reader.GetDateTimeOffset(0), CareCodes.Read(reader.GetString(1), parameters))
            {
                Pods = pods is null ? [] : [.. pods.Select(pod => new PodHead(pod[0], pod[1]))],
            });
        }

        return care;
    }

    /// <summary>Ages the plant to the last step boundary and logs what happened, with the notices it leads to. The caller saves the checkpoint.</summary>
    // A plant saved before its growth was kept (ADR 0040) lives its life again once, to find it. If the rules have changed since, its average must do.
    private async Task<PlantCheckpoint> FindGrowthAsync(Work work, StoredPlant stored, CancellationToken cancellationToken)
    {
        var saved = stored.Checkpoint;
        var start = stored.Life.Start();
        var care = await ReadCareAsync(work, stored.PlantId, DateTimeOffset.MinValue, cancellationToken);
        var surroundings = await Surroundings.LoadAsync(
            work, _world, stored.PlantId, from: start.AsOf, to: saved.AsOf, rests: stored.Life.Rest is not null, cancellationToken,
            keepsWeather: !stored.IsVisited);
        var lived = stored.Life.Advance(start, saved.AsOf, care, surroundings.Environment).Checkpoint;
        return lived.State.Write() == saved.State.Write() ? KeepGrowth(saved, lived) : saved;
    }

    private static PlantCheckpoint KeepGrowth(PlantCheckpoint saved, PlantCheckpoint lived) =>
        saved with { SizeShare = lived.SizeShare, PrunedHeads = lived.PrunedHeads, NewHeads = lived.NewHeads };

    private async Task<PlantCheckpoint> ReadyToLiveAsync(Work work, StoredPlant stored, CancellationToken cancellationToken) =>
        stored.Checkpoint is { SizeShare: null, IsAlive: true } ? await FindGrowthAsync(work, stored, cancellationToken) : stored.Checkpoint;

    private Task<Surroundings> LoadSurroundingsAsync(Work work, StoredPlant stored, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken) =>
        Surroundings.LoadAsync(work, _world, stored.PlantId, from, to, rests: stored.Life.Rest is not null, cancellationToken, stored.NextDayAt,
            keepsWeather: !stored.IsVisited);

    private async Task<PlantVisit> LiveAsync(Work work, StoredPlant stored, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var (from, advance) = await AdvanceAsync(work, stored, now, cancellationToken);
        return await TellAsync(work, stored, from, advance, now, cancellationToken);
    }

    // Lives the hours since it was saved, and keeps nothing of it.
    private async Task<(PlantCheckpoint From, PlantAdvance Advance)> AdvanceAsync(Work work, StoredPlant stored, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var from = await ReadyToLiveAsync(work, stored, cancellationToken);
        var boundary = StepGrid.AtOrBefore(now);

        // If a day has begun since the garden was settled a moment ago, the plant waits for it. The next look at the garden takes it on.
        boundary = stored.Place is { Spot: Spot.Outdoors } && boundary > stored.NextDayAt ? stored.NextDayAt.Value : boundary;
        var to = boundary > from.AsOf ? boundary : from.AsOf;
        stored.Surroundings = await LoadSurroundingsAsync(work, stored, from.AsOf, from.IsAlive ? to : from.AsOf, cancellationToken);
        return (from, stored.Life.Advance(from, to, stored.Care, stored.Surroundings.Environment));
    }

    // Keeps what happened in the hours that a plant has lived, tells its gardener and looks at it now, or when it has got to if the rest is still to
    // come. What is long over goes into the list only, and what comes up by itself doesn't call the gardener until they have taken to it
    // (ADR 0044, E8).
    private async Task<PlantVisit> TellAsync(
        Work work, StoredPlant stored, PlantCheckpoint from, PlantAdvance advance, DateTimeOffset now, CancellationToken cancellationToken, DateTimeOffset? until = null)
    {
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

            if (!stored.IsInPark && NoticeText.Create(item, stored.Name, _world.NameTrait, stored.IsSelfSown) is { } notice)
            {
                var canPush = now - until is not { TotalDays: > 1 } && !stored.IsWild && item == advance.Events.Last(other => other.Kind == item.Kind)
                    && NoticeWriter.IsCurrent(item, advance.Checkpoint, _world.CurrentRules);
                work.Deliveries.AddRange(await NoticeWriter.WriteAsync(
                    work, stored.GardenerId, (stored.PlantId, eventId), item.OccurredAt, notice, canPush, now, cancellationToken));
            }
        }

        if (advance.NewSport is { } sport)
        {
            await InsertSportAsync(work, stored.PlantId, sport, cancellationToken);
        }

        var pending = PendingAfter(stored, from, advance);
        var visit = Look(stored, advance.Checkpoint, pending, advance.Events, until ?? now);
        if (until is null)
        {
            await TellFrostAsync(work, stored, visit, now, cancellationToken);
        }

        return visit;
    }

    // The care that the plant hasn't lived yet.
    private static CareEvent[] PendingAfter(StoredPlant stored, PlantCheckpoint from, PlantAdvance advance) =>
        advance.Checkpoint.AsOf != from.AsOf ? [.. stored.Care.Where(item => item.OccurredAt >= advance.Checkpoint.AsOf)] : [.. stored.Care];

    private PlantVisit Look(
        StoredPlant stored, PlantCheckpoint plant, IReadOnlyList<CareEvent> pending, IReadOnlyList<PlantEvent> newEvents, DateTimeOffset now)
    {
        var (environment, spot, _, outdoors, climate) = stored.Surroundings;
        var seen = stored.Life.Project(plant, now, pending, environment);

        // A seed planted just now is looked at before its life starts.
        var weather = environment.Sample(now > plant.AsOf ? now : plant.AsOf);
        var isResting = seen is { IsAlive: true, Stage: LifeStage.Seed } && !weather.SeedsMaySprout;
        var canFreeze = seen.IsAlive && !isResting && seen.State.Dormancy is null;
        var looks = stored.Life.Look(seen, now, environment);
        return new PlantVisit(
            plant,
            pending,
            newEvents,
            seen,
            stored.Life.PredictNeeds(plant, pending, environment),
            looks,
            stored.Life.ReadDna(seen, looks, environment),
            new SpotVisit(
                spot,
                canFreeze && weather.IsFreezing,
                canFreeze ? stored.Surroundings.NextFrost(now) : null,
                isResting,
                isResting ? climate!.NextGrowingSeason(outdoors!.LocalDate(now), _world.CurrentRules.Outdoors!.SeasonFrom) : null,
                outdoors?.WeatherAt(now),
                outdoors?.IsForecast(StepGrid.AtOrBefore(now)) == true,
                seen.IsAlive && stored.Life.Rest is { } rest ? FindWinter(rest) : null));

        WinterRest FindWinter(RestRules rest) =>
            outdoors is not null && climate!.UsualRest(outdoors.LocalDate(now), rest.SleepsBelow, rest.WakesAbove) is var (sleeps, wakes)
                ? new WinterRest(sleeps, wakes)
                : new WinterRest(null, null);
    }

    // Reads a gardener's plants by an index that no change to a plant touches. Any other way could wait for a plant while holding what the one
    // who changes it needs next, or wait for other gardeners' plants.
    internal const string OfGardener = "WITH (FORCESEEK(ix_plant_gardener (gardener_id)))";

    // Locks a garden before anything else, and reads what stands where. What it needs to know of its region's living park is settled before that, since
    // nobody may wait for a park who has a garden locked.
    private async Task<Dictionary<GardenPlace, Guid>> LockGardenAsync(Work work, long gardenerId, CancellationToken cancellationToken)
    {
        await ReadyParksOfAsync(gardenerId, cancellationToken);
        return await LockPlacesAsync(work, gardenerId, cancellationToken);
    }

    // The gardener's row stays locked, so that two requests can't both find the same place free.
    private static async Task<Dictionary<GardenPlace, Guid>> LockPlacesAsync(Work work, long gardenerId, CancellationToken cancellationToken)
    {
        await using var select = work.Command($"""
            SELECT gardener_id FROM dbo.gardener WITH (UPDLOCK, ROWLOCK) WHERE gardener_id = @gardener_id;
            SELECT place_code, public_id FROM dbo.plant {OfGardener} WHERE gardener_id = @gardener_id AND place_code IS NOT NULL;
            """);
        select.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;

        var garden = new Dictionary<GardenPlace, Guid>();
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        await reader.NextResultAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            garden.Add(GardenPlace.FromCode(reader.GetString(0)), reader.GetGuid(1));
        }

        return garden;
    }

    // The place asked for, whatever is there, or the first free one in the spot. Null if there is none.
    private static GardenPlace? FindPlace(Dictionary<GardenPlace, Guid> garden, Spot spot, int? number) =>
        GardenPlace.All
            .Where(place => place.Spot == spot && (number is null ? !garden.ContainsKey(place) : place.Number == number))
            .Cast<GardenPlace?>()
            .FirstOrDefault();

    private static async Task<bool> UseTakenSeedAsync(Work work, long gardenerId, string founderCode, long plantId, CancellationToken cancellationToken)
    {
        await using var update = work.Command("""
            WITH oldest AS
            (
                SELECT TOP (1) plant_id
                FROM dbo.taken_seed WITH (UPDLOCK, HOLDLOCK)
                WHERE gardener_id = @gardener_id AND founder_code = @founder_code AND plant_id IS NULL AND gone_at IS NULL
                ORDER BY taken_seed_id
            )
            UPDATE oldest SET plant_id = @plant_id;
            """);
        update.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        update.Parameters.Add("@founder_code", SqlDbType.VarChar, 32).Value = founderCode;
        update.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
        return await update.ExecuteNonQueryAsync(cancellationToken) == 1;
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
                next_event_kind = @next_event_kind, has_sport = @has_sport, rested_hours = @rested_hours, flowering = @flowering, woke_at = @woke_at,
                size_share = @size_share, pruned_heads = @pruned_heads, new_heads = @new_heads,
                height_seconds = @height_seconds, node_seconds = @node_seconds, rules_version = @rules_version,
                compression_factor = @compression_factor, variety_id = IIF(@is_true = 1, variety_id, NULL)
            WHERE plant_id = @plant_id AND row_version = @row_version;
            """);
        update.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = stored.PlantId;
        update.Parameters.Add("@row_version", SqlDbType.Timestamp).Value = stored.RowVersion;

        // A seedling that turns out to look different doesn't carry its variety's name (F27).
        update.Parameters.Add("@is_true", SqlDbType.Bit).Value = stored.Variety?.CanBe(Phenotype.Express(stored.Genome), visit.Plant) ?? true;
        AddCheckpoint(update, visit.Plant, stored.Life.PredictNext(visit.Plant, visit.PendingCare, stored.Surroundings.Environment), stored.Genome);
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
        command.Parameters.Add("@rested_hours", SqlDbType.Int).Value = plant.RestedSteps;
        command.Parameters.Add("@flowering", SqlDbType.SmallInt).Value = (short)plant.State.Development.Cycle;
        Work.AddTime(command, "@woke_at", plant.WokeAt);
        var share = command.Parameters.Add("@size_share", SqlDbType.Decimal);
        (share.Precision, share.Scale) = (7, PlantState.Decimals);
        share.Value = plant.SizeShare is { } kept ? (decimal)kept : DBNull.Value;
        command.Parameters.Add("@pruned_heads", SqlDbType.SmallInt).Value = (short)plant.PrunedHeads;
        var heads = command.Parameters.Add("@new_heads", SqlDbType.Decimal);
        (heads.Precision, heads.Scale) = (11, PlantState.Decimals);
        heads.Value = (decimal)plant.NewHeads;
        command.Parameters.Add("@height_seconds", SqlDbType.BigInt).Value = (object?)plant.HeightSeconds ?? DBNull.Value;
        command.Parameters.Add("@node_seconds", SqlDbType.BigInt).Value = plant.NodeSeconds;
        command.Parameters.Add("@has_sport", SqlDbType.Bit).Value = plant.HasSport;
        command.Parameters.Add("@rules_version", SqlDbType.VarChar, 32).Value = _world.DescribeVersions(genome);
        command.Parameters.Add("@compression_factor", SqlDbType.Float).Value = _world.CompressionFactor;
    }

    /// <summary>What to plant: a founder's seed or sapling, a seed from a pod, a find, or a gift.</summary>
    private sealed record Seed(string? FounderCode, Guid? Pod, bool IsFromDrawer, PlantStart Start, Guid? Find = null, Guid? Gift = null);

    /// <summary>A plant whose life begins. It has water of its own to start with only if it came up by itself.</summary>
    private sealed record NewPlant(
        long GardenerId, GardenPlace Place, long GenomeId, Genome Genome, string? Name, long RandomSeed, DateTimeOffset PlantedAt, PlantStart Start,
        long? PollinationId, long? VarietyId, double? StartWater = null, long? WildFindId = null, long? SeedGiftId = null);

    /// <summary>
    /// A plant as read under the lock. Its name is that of its kind if the gardener gave it none. Without a place it was cleared. The variety
    /// is how that looks, if it carries the name of one. The garden is next settled at the time given. A wild one came up by itself,
    /// and the gardener has neither named it nor cared for it yet. A visited one is read for somebody else, without the lock, and never saved.
    /// </summary>
    private sealed record StoredPlant(
        long PlantId,
        long GardenerId,
        string? Name,
        GardenPlace? Place,
        byte[] RowVersion,
        Genome Genome,
        PlantLife Life,
        PlantCheckpoint Checkpoint,
        bool IsAtStart,
        List<CareEvent> Care,
        VarietyLooks? Variety,
        DateTimeOffset? NextDayAt,
        bool IsSelfSown,
        bool IsWild,
        bool IsVisited)
    {
        public bool IsInPark => Place is { Bed: > 0 };

        /// <summary>The world around it, once it has been looked up for some moment.</summary>
        public Surroundings Surroundings
        {
            get => field ?? throw new InvalidOperationException("The plant's surroundings haven't been read.");
            set;
        }
    }
}
