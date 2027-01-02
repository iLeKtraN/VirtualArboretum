using System.Data;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Channels;
using Microsoft.Data.SqlClient;
using VirtualArboretum.Environment.World;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// Giving seeds from one drawer to another, the labels that come with them, and letting a seed go (docs/spec/phase-4.md, M23 to M27 and M29b;
/// ADR 0048). Sowing them is in <see cref="PlantStore"/>.
/// </summary>
/// <remarks>
/// A label is written as the seeds are given and points to nothing in the giver's garden, so that it stands by itself whatever becomes of that.
/// </remarks>
public sealed class GiftStore
{
    /// <summary>How many seeds of one sort can be given at once (G1).</summary>
    public const int Most = 3;

    // As the API writes its answers, since that is where the looks go. They are kept as text and not read again, so that looks that get a new
    // property later don't make an old label unreadable.
    private static readonly JsonSerializerOptions Format = new(JsonSerializerOptions.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false) },
    };

    private readonly string _connectionString;
    private readonly GardenStore _garden;
    private readonly Herbarium _herbarium;
    private readonly TimeProvider _clock;
    private readonly ChannelWriter<long>? _deliveries;

    /// <param name="connectionString">The project's database.</param>
    /// <param name="garden">Whose plants there were.</param>
    /// <param name="herbarium">How they looked in flower.</param>
    /// <param name="clock">World time.</param>
    /// <param name="deliveries">Gets the ids of what is to be sent to devices.</param>
    public GiftStore(string connectionString, GardenStore garden, Herbarium herbarium, TimeProvider clock, ChannelWriter<long>? deliveries = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentNullException.ThrowIfNull(garden);
        ArgumentNullException.ThrowIfNull(herbarium);
        ArgumentNullException.ThrowIfNull(clock);
        (_connectionString, _garden, _herbarium, _clock, _deliveries) = (connectionString, garden, herbarium, clock, deliveries);
    }

    /// <summary>Every source's code, for comparing with <c>gift_source</c>.</summary>
    internal static IEnumerable<string> SourceCodes => Enum.GetValues<GiftSource>().Select(CodeOf);

    /// <summary>Whether others can give this gardener seeds (4C). Null until they have chosen.</summary>
    public async Task<bool?> TakesGiftsAsync(long gardenerId, CancellationToken cancellationToken = default) =>
        (await Work.ReadAsync(
            _connectionString, "SELECT takes_gifts FROM dbo.garden_door WHERE gardener_id = @id;", reader => reader.IsDBNull(0) ? (bool?)null : reader.GetBoolean(0),
            cancellationToken, ("@id", gardenerId))).FirstOrDefault();

    /// <summary>Lets others give this gardener seeds, or not.</summary>
    public async Task SetTakesGiftsAsync(long gardenerId, bool takesGifts, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var update = work.Command("""
            INSERT dbo.garden_door (gardener_id)
            SELECT @id WHERE NOT EXISTS (SELECT 1 FROM dbo.garden_door WITH (UPDLOCK, HOLDLOCK) WHERE gardener_id = @id);
            UPDATE dbo.garden_door SET takes_gifts = @takes_gifts WHERE gardener_id = @id;
            """);
        update.Parameters.Add("@id", SqlDbType.BigInt).Value = gardenerId;
        update.Parameters.Add("@takes_gifts", SqlDbType.Bit).Value = takesGifts;
        await update.ExecuteNonQueryAsync(cancellationToken);
        await work.CommitAsync(cancellationToken);
    }

    /// <summary>Everybody else who can be given seeds, by name. Who doesn't take any, is leaving or has no access isn't among them (G11).</summary>
    public async Task<IReadOnlyList<SeedTaker>> ListTakersAsync(long gardenerId, CancellationToken cancellationToken = default) => await Work.ReadAsync(
        _connectionString,
        $"SELECT a.gardener_id, a.public_id, a.name {Takers} AND a.gardener_id <> @id ORDER BY a.name;",
        reader => new SeedTaker(reader.GetInt64(0), reader.GetGuid(1), reader.GetString(2)), cancellationToken, ("@id", gardenerId));

    /// <summary>Gives seeds away. They leave one drawer and are in the other at once, and it can't be undone.</summary>
    /// <param name="giver">Who gives them. They need a name.</param>
    /// <param name="to">What the other one is called in addresses.</param>
    /// <param name="seeds">Which.</param>
    /// <param name="count">How many of them, up to <see cref="Most"/>.</param>
    /// <param name="requestId">Made up for each try, so that sending it again doesn't give twice.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<GivingOutcome> GiveAsync(Account giver, Guid to, SeedSource seeds, int count, Guid requestId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(giver);
        ArgumentException.ThrowIfNullOrWhiteSpace(giver.Name);
        ArgumentNullException.ThrowIfNull(seeds);
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, Most);
        if ((await Work.ReadAsync(
            _connectionString, "SELECT 1 FROM dbo.seed_gift WITH (FORCESEEK) WHERE giver_id = @giver AND client_request_id = @request;", reader => reader.GetInt32(0),
            cancellationToken, ("@giver", giver.GardenerId), ("@request", requestId))).Count > 0)
        {
            return GivingOutcome.Given;
        }

        if ((await ListTakersAsync(giver.GardenerId, cancellationToken)).FirstOrDefault(taker => taker.Id == to) is not { } taker)
        {
            return GivingOutcome.NobodyThere;
        }

        // How the parents looked has to be worked out from their lives, which takes a while. So it comes before the locks.
        var parents = seeds.Pod is { } pod ? await DescribeParentsAsync(giver.GardenerId, pod, cancellationToken) : null;

        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await LockAsync(work, [giver.GardenerId, taker.GardenerId], cancellationToken);
        await using (var check = work.Command($"""
            SELECT IIF(EXISTS (SELECT 1 FROM dbo.seed_gift WITH (FORCESEEK) WHERE giver_id = @giver AND client_request_id = @request), 1,
                IIF(EXISTS (SELECT 1 {Takers} AND a.gardener_id = @to), 0, 2));
            """))
        {
            check.Parameters.Add("@giver", SqlDbType.BigInt).Value = giver.GardenerId;
            check.Parameters.Add("@request", SqlDbType.UniqueIdentifier).Value = requestId;
            check.Parameters.Add("@to", SqlDbType.BigInt).Value = taker.GardenerId;
            switch ((int)(await check.ExecuteScalarAsync(cancellationToken))!)
            {
                case 1: return GivingOutcome.Given; // it came twice at the same moment
                case 2: return GivingOutcome.NobodyThere;
            }
        }

        var given = (await ReadSeedsAsync(work, giver.GardenerId, seeds, cancellationToken)).Where(seed => seed.IsInDrawer).Take(count).ToList();
        if (given.Count < count || (seeds.Pod is not null && parents is null))
        {
            return GivingOutcome.NotInDrawer;
        }

        var now = _clock.GetUtcNow();
        var gift = await InsertAsync(work, giver.GardenerId, taker.GardenerId, seeds, given, parents, requestId, now, cancellationToken);
        await LeaveDrawerAsync(work, given, wasGiven: true, now, cancellationToken);
        string kind;
        await using (var name = work.Command($"SELECT {PlantKind.ColumnsOfGift("g")} FROM dbo.seed_gift AS g_gift {PlantKind.JoinsOfGift("g")} WHERE g_gift.seed_gift_id = @gift;"))
        {
            name.Parameters.Add("@gift", SqlDbType.BigInt).Value = gift;
            await using var reader = await name.ExecuteReaderAsync(cancellationToken);
            await reader.ReadAsync(cancellationToken);
            kind = PlantKind.Read(reader, 0).Name!;
        }

        var written = await NoticeWriter.WriteAsync(
            work, taker.GardenerId, source: null, now, NoticeText.Gift(giver.Name, count, kind), canPush: true, now, cancellationToken, $"{giver.PublicId}:{requestId}");
        await work.CommitAsync(cancellationToken);
        foreach (var delivery in written)
        {
            _deliveries?.TryWrite(delivery);
        }

        return GivingOutcome.Given;
    }

    /// <summary>
    /// Takes one seed from a ripe pod in a living park home (ADR 0050, 5A). One of each pod always stays, and it counts among the week's finds. It
    /// comes with a label like a gift's, only that nobody gave it. Sending it again doesn't take a second one.
    /// </summary>
    /// <param name="seen">The park, just looked at.</param>
    /// <param name="region">Its region, where the gardener lives.</param>
    /// <param name="gardenerId">Who takes it.</param>
    /// <param name="pod">From which pod.</param>
    /// <param name="requestId">Made up for each try.</param>
    /// <param name="world">What works out the seed's genes.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<ParkSeedOutcome> TakeFromParkAsync(
        SeenPark seen, RegionParks region, long gardenerId, Guid pod, Guid requestId, PlantWorld world, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(seen);
        ArgumentNullException.ThrowIfNull(region);
        ArgumentNullException.ThrowIfNull(world);
        var park = seen.Park.GardenerId;
        if ((await Work.ReadAsync(
            _connectionString, "SELECT 1 FROM dbo.seed_gift WITH (FORCESEEK) WHERE giver_id = @park AND client_request_id = @request AND gardener_id = @id;",
            reader => reader.GetInt32(0), cancellationToken, ("@park", park), ("@request", requestId), ("@id", gardenerId))).Count > 0)
        {
            return ParkSeedOutcome.Taken;
        }

        // A pod that was ripe stays so, and its plant can only rot away, which is looked at again below.
        if (!seen.Garden.Plants.Any(plant => plant.Pods.Any(each => each.Id == pod && each.Flowering <= plant.LastRipeFlowering))
            || await DescribeParentsAsync(park, pod, cancellationToken) is not { } parents)
        {
            return ParkSeedOutcome.NoSuchPod;
        }

        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await LockAsync(work, [park, gardenerId], cancellationToken);
        var (pollination, seeds) = (0L, new List<int>());
        await using (var select = work.Command("""
            SELECT o.pollination_id, b.seed_number
            FROM dbo.pollination AS o
            JOIN dbo.plant AS p WITH (FORCESEEK) ON p.plant_id = o.plant_id
            LEFT JOIN dbo.bred_seed AS b WITH (FORCESEEK) ON b.pollination_id = o.pollination_id
            WHERE o.public_id = @pod AND p.gardener_id = @park AND p.place_code IS NOT NULL
                AND NOT EXISTS (SELECT 1 FROM dbo.seed_gift WITH (FORCESEEK) WHERE giver_id = @park AND client_request_id = @request);
            """))
        {
            select.Parameters.Add("@pod", SqlDbType.UniqueIdentifier).Value = pod;
            select.Parameters.Add("@park", SqlDbType.BigInt).Value = park;
            select.Parameters.Add("@request", SqlDbType.UniqueIdentifier).Value = requestId;
            await using var reader = await select.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                pollination = reader.GetInt64(0);
                seeds.AddRange(reader.IsDBNull(1) ? [] : [reader.GetByte(1)]);
            }
        }

        if (pollination == 0)
        {
            // Either it came twice at the same moment, or the plant is gone.
            return await HasTakenAsync() ? ParkSeedOutcome.Taken : ParkSeedOutcome.NoSuchPod;
        }

        var now = _clock.GetUtcNow();
        if (Pods.SeedsInEach - seeds.Count <= 1)
        {
            return ParkSeedOutcome.LastOne;
        }

        if (await FindStore.CountFindsLeftAsync(work, gardenerId, region, now, cancellationToken) == 0)
        {
            return ParkSeedOutcome.NoneLeft;
        }

        await Pods.KeepAsync(work, pollination, [Enumerable.Range(1, Pods.SeedsInEach).Except(seeds).First()], world, now, cancellationToken);
        var source = new SeedSource(Pod: pod);
        var given = (await ReadSeedsAsync(work, park, source, cancellationToken)).Single(seed => seed.IsInDrawer);
        await InsertAsync(work, park, gardenerId, source, [given], parents, requestId, now, cancellationToken);
        await LeaveDrawerAsync(work, [given], wasGiven: true, now, cancellationToken);
        await work.CommitAsync(cancellationToken);
        return ParkSeedOutcome.Taken;

        async Task<bool> HasTakenAsync()
        {
            await using var find = work.Command("SELECT 1 FROM dbo.seed_gift WITH (FORCESEEK) WHERE giver_id = @park AND client_request_id = @request AND gardener_id = @id;");
            find.Parameters.Add("@park", SqlDbType.BigInt).Value = park;
            find.Parameters.Add("@request", SqlDbType.UniqueIdentifier).Value = requestId;
            find.Parameters.Add("@id", SqlDbType.BigInt).Value = gardenerId;
            return await find.ExecuteScalarAsync(cancellationToken) is not null;
        }
    }

    /// <summary>Lets seeds in the drawer go until only so many of them are left (8B). Doing it again changes nothing. False if there never were any.</summary>
    /// <param name="gardenerId">Whose drawer.</param>
    /// <param name="seeds">Which.</param>
    /// <param name="keep">How many stay.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<bool> LetGoAsync(long gardenerId, SeedSource seeds, int keep, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(seeds);
        ArgumentOutOfRangeException.ThrowIfNegative(keep);
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await LockAsync(work, [gardenerId], cancellationToken);
        var all = await ReadSeedsAsync(work, gardenerId, seeds, cancellationToken);
        await LeaveDrawerAsync(work, [.. all.Where(seed => seed.IsInDrawer).Skip(keep)], wasGiven: false, _clock.GetUtcNow(), cancellationToken);
        await work.CommitAsync(cancellationToken);
        return all.Count > 0;
    }

    /// <summary>
    /// Shows a flower from a given seed to whoever gave it, with a notice and its picture (7B). It can be done once, and doing it again changes nothing.
    /// </summary>
    /// <param name="owner">Whose plant it is.</param>
    /// <param name="plantId">The plant.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<ShowingOutcome> ShowFlowerAsync(Account owner, Guid plantId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(owner);
        if (await _garden.FindPlantAsync(owner.GardenerId, plantId, cancellationToken) is not { } plant)
        {
            return ShowingOutcome.NoSuchPlant;
        }

        var inFlower = plant.CanShowTo is null ? null : (await _herbarium.ReadInFlowerAsync(plant, cancellationToken)).InFlower;
        var giver = (await Work.ReadAsync(
            _connectionString, "SELECT g.giver_id FROM dbo.plant AS p WITH (FORCESEEK) JOIN dbo.seed_gift AS g ON g.seed_gift_id = p.seed_gift_id WHERE p.public_id = @plant AND g.giver_id IS NOT NULL;",
            reader => reader.GetInt64(0), cancellationToken, ("@plant", plantId))).FirstOrDefault();
        var now = _clock.GetUtcNow();
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await LockAsync(work, giver == 0 ? [owner.GardenerId] : [owner.GardenerId, giver], cancellationToken);
        await using (var find = work.Command("SELECT 1 FROM dbo.shown_flower AS f JOIN dbo.plant AS p WITH (FORCESEEK) ON p.plant_id = f.plant_id WHERE p.public_id = @plant;"))
        {
            find.Parameters.Add("@plant", SqlDbType.UniqueIdentifier).Value = plantId;
            if (await find.ExecuteScalarAsync(cancellationToken) is not null)
            {
                return ShowingOutcome.Shown;
            }
        }

        if (inFlower is null)
        {
            return ShowingOutcome.NothingToShow;
        }

        var onceFor = $"{owner.PublicId}:{plantId}";
        var written = await NoticeWriter.WriteAsync(
            work, giver, source: null, now, NoticeText.Flower(owner.Name ?? "The keeper of the arboretum", plant.Kind.Name!), canPush: true, now, cancellationToken, onceFor);
        await using (var insert = work.Command("""
            INSERT dbo.shown_flower (plant_id, shown_at, looks, notice_id)
            SELECT plant_id, @now, @looks, (SELECT notice_id FROM dbo.notice WITH (FORCESEEK) WHERE gardener_id = @giver AND dedupe_key = @key)
            FROM dbo.plant WITH (FORCESEEK) WHERE public_id = @plant;
            """))
        {
            insert.Parameters.Add("@plant", SqlDbType.UniqueIdentifier).Value = plantId;
            insert.Parameters.Add("@giver", SqlDbType.BigInt).Value = giver;
            insert.Parameters.Add("@looks", SqlDbType.NVarChar, -1).Value = JsonSerializer.Serialize(inFlower.Looks, Format);
            insert.Parameters.Add("@key", SqlDbType.VarChar, 100).Value = $"{NoticeText.FlowerShown}:{onceFor}";
            Work.AddTime(insert, "@now", now);
            await insert.ExecuteNonQueryAsync(cancellationToken);
        }

        await work.CommitAsync(cancellationToken);
        foreach (var delivery in written)
        {
            _deliveries?.TryWrite(delivery);
        }

        return ShowingOutcome.Shown;
    }

    /// <summary>Every gift the gardener ever got, the newest first, with how many of its seeds are still in the drawer.</summary>
    public async Task<IReadOnlyList<SeedGift>> ListAsync(long gardenerId, CancellationToken cancellationToken = default) => await Work.ReadAsync(
        _connectionString,
        $"""
        SELECT {PlantKind.ColumnsOfGift("g")}, g_gift.public_id, giver.name, g_gift.given_at, g_gift.source_code, breeder.name, g_gift.pollinated_at, g_gift.is_pollen_unknown,
               g_gift.seed_parent, g_gift.pollen_parent, g_gift.region_name, g_gift.park_name, g_gift.found_at,
               (SELECT COUNT(*) FROM dbo.given_seed AS s WHERE s.seed_gift_id = g_gift.seed_gift_id AND s.plant_id IS NULL AND s.gone_at IS NULL),
               park.region_name, g_gift.brought_from
        FROM dbo.seed_gift AS g_gift WITH (FORCESEEK)
        {PlantKind.JoinsOfGift("g")}
        LEFT JOIN dbo.account AS giver WITH (FORCESEEK) ON giver.gardener_id = g_gift.giver_id
        LEFT JOIN dbo.account AS breeder WITH (FORCESEEK) ON breeder.gardener_id = g_gift.bred_by_id
        LEFT JOIN dbo.park AS park WITH (FORCESEEK) ON park.gardener_id = g_gift.bred_by_id
        WHERE g_gift.gardener_id = @gardener_id
        ORDER BY g_gift.given_at DESC, g_gift.seed_gift_id DESC;
        """,
        reader =>
        {
            const int K = PlantKind.Columns;
            return new SeedGift(
                reader.GetGuid(K), PlantKind.Read(reader, 0), Work.TextOrNull(reader, K + 1), reader.GetDateTimeOffset(K + 2),
                Enum.GetValues<GiftSource>().First(source => CodeOf(source) == reader.GetString(K + 3)), Work.TextOrNull(reader, K + 4),
                reader.IsDBNull(K + 5) ? null : reader.GetDateTimeOffset(K + 5), ReadParent(reader, K + 7), ReadParent(reader, K + 8), reader.GetBoolean(K + 6),
                reader.IsDBNull(K + 9) ? null : new FoundAt(reader.GetString(K + 9), Work.TextOrNull(reader, K + 10), reader.GetDateTimeOffset(K + 11), Work.TextOrNull(reader, K + 14)),
                reader.GetInt32(K + 12), Work.TextOrNull(reader, K + 13));
        },
        cancellationToken,
        ("@gardener_id", gardenerId));

    private const string Takers = """
        FROM dbo.garden_door AS d JOIN dbo.account AS a ON a.gardener_id = d.gardener_id
        WHERE d.takes_gifts = 1 AND a.access_ended_at IS NULL AND a.leaving_since IS NULL AND a.name IS NOT NULL
        """;

    private static string CodeOf(GiftSource source) => JsonNamingPolicy.SnakeCaseLower.ConvertName(source.ToString());

    private static GiftParent? ReadParent(SqlDataReader reader, int column) =>
        Work.TextOrNull(reader, column) is { } text ? JsonSerializer.Deserialize<GiftParent>(text, Format) : null;

    // Always in the same order, so that two who give each other seeds at the same moment don't wait for each other (G2).
    private static async Task LockAsync(Work work, IEnumerable<long> gardeners, CancellationToken cancellationToken)
    {
        foreach (var gardener in gardeners.Order())
        {
            await using var garden = work.Command("SELECT gardener_id FROM dbo.gardener WITH (UPDLOCK, ROWLOCK) WHERE gardener_id = @gardener_id;");
            garden.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardener;
            await garden.ExecuteScalarAsync(cancellationToken);
        }
    }

    // As in the giver's own family tree, and so never more than the giver has seen (2A).
    private async Task<(GiftParent Seed, GiftParent? Pollen)?> DescribeParentsAsync(long gardenerId, Guid pod, CancellationToken cancellationToken)
    {
        var origins = await GardenStore.ReadOriginsAsync(
            _connectionString, "WHERE o_pod.public_id = @pod AND bearer.gardener_id = @gardener_id", cancellationToken, ("@pod", pod), ("@gardener_id", gardenerId));
        if (origins is not [var origin])
        {
            return null;
        }

        var seed = await DescribeAsync(origin.SeedParent.Id);
        if (origin.Outside is { } outside)
        {
            // Without the region, which would tell where the giver lives (ADR 0049, P6).
            return (seed, outside.Name is { } name ? new GiftParent(Guid.NewGuid(), null, name, null, [], IsWild: !outside.IsFromPark, outside.IsFromPark) : null);
        }

        return (seed, origin.PollenParent is not { } pollen ? null : pollen.Id == seed.Id ? seed : await DescribeAsync(pollen.Id));

        async Task<GiftParent> DescribeAsync(Guid plant)
        {
            var summary = await _garden.FindPlantAsync(gardenerId, plant, cancellationToken) ?? throw new InvalidOperationException("A parent is missing.");
            var (inFlower, traits) = await _herbarium.ReadInFlowerAsync(summary, cancellationToken);
            return new GiftParent(plant, summary.Name, summary.Kind.Name, inFlower is null ? null : JsonSerializer.SerializeToElement(inFlower.Looks, Format), traits);
        }
    }

    // All that there ever were, in the order in which they are sown.
    private static async Task<List<DrawerSeed>> ReadSeedsAsync(Work work, long gardenerId, SeedSource seeds, CancellationToken cancellationToken)
    {
        await using var select = work.Command(seeds switch
        {
            { Pod: not null } => """
                SELECT 'bred_seed', b.bred_seed_id, CAST(0 AS tinyint), b.genome_id, IIF(b.plant_id IS NULL AND b.gone_at IS NULL, 1, 0)
                FROM dbo.pollination AS o
                JOIN dbo.plant AS p WITH (FORCESEEK) ON p.plant_id = o.plant_id
                JOIN dbo.bred_seed AS b WITH (FORCESEEK) ON b.pollination_id = o.pollination_id
                WHERE o.public_id = @id AND p.gardener_id = @gardener_id
                ORDER BY b.seed_number;
                """,
            { Gift: not null } => """
                SELECT 'given_seed', s.seed_gift_id, s.seed_number, s.genome_id, IIF(s.plant_id IS NULL AND s.gone_at IS NULL, 1, 0)
                FROM dbo.seed_gift AS t
                JOIN dbo.given_seed AS s WITH (FORCESEEK) ON s.seed_gift_id = t.seed_gift_id
                WHERE t.public_id = @id AND t.gardener_id = @gardener_id
                ORDER BY s.seed_number;
                """,
            { Find: not null } => """
                SELECT 'wild_find', w.wild_find_id, CAST(0 AS tinyint), w.genome_id,
                       IIF(w.gone_at IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.plant AS p WITH (FORCESEEK) WHERE p.wild_find_id = w.wild_find_id), 1, 0)
                FROM dbo.wild_find AS w
                WHERE w.public_id = @id AND w.gardener_id = @gardener_id;
                """,
            _ => """
                SELECT 'taken_seed', t.taken_seed_id, CAST(0 AS tinyint), f.genome_id, IIF(t.plant_id IS NULL AND t.gone_at IS NULL, 1, 0)
                FROM dbo.taken_seed AS t WITH (FORCESEEK)
                JOIN dbo.founder AS f ON f.code = t.founder_code
                WHERE t.gardener_id = @gardener_id AND t.founder_code = @code
                ORDER BY t.taken_seed_id;
                """,
        });
        select.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        select.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = (object?)(seeds.Pod ?? seeds.Gift ?? seeds.Find) ?? DBNull.Value;
        select.Parameters.Add("@code", SqlDbType.VarChar, 32).Value = (object?)seeds.Founder ?? DBNull.Value;
        var found = new List<DrawerSeed>();
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            found.Add(new DrawerSeed(reader.GetString(0), reader.GetInt64(1), reader.GetByte(2), reader.GetInt64(3), reader.GetInt32(4) == 1));
        }

        return found;
    }

    private static async Task LeaveDrawerAsync(Work work, IReadOnlyList<DrawerSeed> seeds, bool wasGiven, DateTimeOffset now, CancellationToken cancellationToken)
    {
        foreach (var seed in seeds)
        {
            var key = seed.Table == "given_seed" ? "seed_gift_id = @id AND seed_number = @number" : $"{seed.Table}_id = @id";
            await using var update = work.Command($"UPDATE dbo.{seed.Table} SET gone_at = @now, was_given = @was_given WHERE {key};");
            update.Parameters.Add("@id", SqlDbType.BigInt).Value = seed.Id;
            update.Parameters.Add("@number", SqlDbType.TinyInt).Value = seed.Number;
            update.Parameters.Add("@was_given", SqlDbType.Bit).Value = wasGiven;
            Work.AddTime(update, "@now", now);
            await update.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static async Task<long> InsertAsync(
        Work work, long giver, long to, SeedSource seeds, List<DrawerSeed> given, (GiftParent Seed, GiftParent? Pollen)? parents, Guid requestId, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        // What the seeds are, in the giver's garden.
        long? cross, variety;
        await using (var select = work.Command(seeds switch
        {
            { Pod: not null } => $"""
                SELECT o.bred_cross_id, {PlantKind.VarietyOf("o", "p", "giver")}
                FROM dbo.pollination AS o
                JOIN dbo.plant AS p WITH (FORCESEEK) ON p.plant_id = o.plant_id
                LEFT JOIN dbo.plant AS giver WITH (FORCESEEK) ON giver.plant_id = o.pollen_plant_id
                WHERE o.public_id = @id;
                """,
            { Gift: not null } => "SELECT bred_cross_id, variety_id FROM dbo.seed_gift WHERE public_id = @id;",
            { Find: not null } => "SELECT bred_cross_id, CAST(NULL AS bigint) FROM dbo.wild_find WHERE public_id = @id;",
            _ => "SELECT CAST(NULL AS bigint), CAST(NULL AS bigint);",
        }))
        {
            select.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = (object?)(seeds.Pod ?? seeds.Gift ?? seeds.Find) ?? DBNull.Value;
            await using var reader = await select.ExecuteReaderAsync(cancellationToken);
            await reader.ReadAsync(cancellationToken);
            (cross, variety) = (reader.IsDBNull(0) ? null : reader.GetInt64(0), reader.IsDBNull(1) ? null : Convert.ToInt64(reader.GetValue(1), null));
        }

        cross = cross is { } own ? await Crosses.GiveAsync(work, own, to, cancellationToken) : null;
        variety = variety is { } line ? await Crosses.GiveVarietyAsync(work, line, to, cancellationToken) : null;

        const string Columns = """
            INSERT dbo.seed_gift
                (gardener_id, giver_id, client_request_id, given_at, bred_cross_id, variety_id, source_code, bred_by_id, kind_code, generation, pollinated_at,
                 is_pollen_unknown, seed_parent, pollen_parent, region_name, park_name, found_at, brought_from)
            SELECT @to, @giver, @request, @now, @cross, @variety,
            """;
        await using var insert = work.Command($"""
            {Columns} {seeds switch
            {
                { Pod: not null } => """
                    'bred', @giver, kind_code, generation, pollinated_at, IIF(@pollen_parent IS NULL, 1, 0), @seed_parent, @pollen_parent, NULL, NULL, NULL, NULL
                    FROM dbo.pollination WHERE public_id = @id;
                    """,
                { Gift: not null } => """
                    source_code, bred_by_id, kind_code, generation, pollinated_at, is_pollen_unknown, seed_parent, pollen_parent, region_name, park_name, found_at, brought_from
                    FROM dbo.seed_gift WHERE public_id = @id;
                    """,
                { Find: not null } => """
                    'found', @giver, kind_code, 0, NULL, 0, NULL, NULL, region_name, park_name, found_at, brought_from
                    FROM dbo.wild_find WHERE public_id = @id;
                    """,
                _ => "'shelf', NULL, @code, 0, NULL, 0, NULL, NULL, NULL, NULL, NULL, NULL;",
            }}
            SELECT CAST(SCOPE_IDENTITY() AS bigint);
            """);
        insert.Parameters.Add("@to", SqlDbType.BigInt).Value = to;
        insert.Parameters.Add("@giver", SqlDbType.BigInt).Value = giver;
        insert.Parameters.Add("@request", SqlDbType.UniqueIdentifier).Value = requestId;
        Work.AddTime(insert, "@now", now);
        insert.Parameters.Add("@cross", SqlDbType.BigInt).Value = (object?)cross ?? DBNull.Value;
        insert.Parameters.Add("@variety", SqlDbType.BigInt).Value = (object?)variety ?? DBNull.Value;
        insert.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = (object?)(seeds.Pod ?? seeds.Gift ?? seeds.Find) ?? DBNull.Value;
        insert.Parameters.Add("@code", SqlDbType.VarChar, 32).Value = (object?)seeds.Founder ?? DBNull.Value;
        insert.Parameters.Add("@seed_parent", SqlDbType.NVarChar, -1).Value = Write(parents?.Seed);
        insert.Parameters.Add("@pollen_parent", SqlDbType.NVarChar, -1).Value = Write(parents?.Pollen);
        var gift = (long)(await insert.ExecuteScalarAsync(cancellationToken))!;

        foreach (var (number, seed) in given.Index())
        {
            await using var add = work.Command("INSERT dbo.given_seed (seed_gift_id, seed_number, genome_id) VALUES (@gift, @number, @genome);");
            add.Parameters.Add("@gift", SqlDbType.BigInt).Value = gift;
            add.Parameters.Add("@number", SqlDbType.TinyInt).Value = (byte)(number + 1);
            add.Parameters.Add("@genome", SqlDbType.BigInt).Value = seed.Genome;
            await add.ExecuteNonQueryAsync(cancellationToken);
        }

        return gift;

        static object Write(GiftParent? parent) => parent is null ? DBNull.Value : JsonSerializer.Serialize(parent, Format);
    }

    private sealed record DrawerSeed(string Table, long Id, byte Number, long Genome, bool IsInDrawer);
}

/// <summary>Seeds in the drawer. Exactly one of these says which.</summary>
/// <param name="Pod">Those from a pod.</param>
/// <param name="Founder">Those of a season, by their founder.</param>
/// <param name="Find">One found in the wild.</param>
/// <param name="Gift">Those of a gift.</param>
public sealed record SeedSource(Guid? Pod = null, string? Founder = null, Guid? Find = null, Guid? Gift = null);

/// <summary>Somebody who can be given seeds.</summary>
/// <param name="GardenerId">Their row in the database.</param>
/// <param name="Id">What they are called in addresses.</param>
/// <param name="Name">Their name.</param>
public sealed record SeedTaker(long GardenerId, Guid Id, string Name);

/// <summary>Where given seeds came from first.</summary>
public enum GiftSource
{
    /// <summary>From a pod in somebody's garden.</summary>
    Bred,

    /// <summary>Found in the wild.</summary>
    Found,

    /// <summary>Of a season, taken from the seed shelf.</summary>
    Shelf,
}

/// <summary>Seeds that somebody gave, and their label. It says no more than the giver knew, and nothing of what the seeds hide (M25).</summary>
/// <param name="Id">Names the gift outside the database.</param>
/// <param name="Kind">What a plant from it is called after.</param>
/// <param name="From">Who gave it. Null once they have left.</param>
/// <param name="GivenAt">When.</param>
/// <param name="Source">Where the seeds came from first.</param>
/// <param name="By">Who bred or found them, which can be somebody else than who gave them. Null for those of a season, and once they have left.</param>
/// <param name="PollinatedAt">When they were bred, or null if they weren't.</param>
/// <param name="SeedParent">The plant that bore the pod, or null if they weren't bred.</param>
/// <param name="PollenParent">The plant that the pollen came from, which can be the same one. Null if that isn't known, or as for the other.</param>
/// <param name="IsPollenUnknown">Whether an insect brought the pollen and the giver didn't know from where.</param>
/// <param name="Found">Where they were found in the wild, or null.</param>
/// <param name="InDrawer">How many of the seeds are in the drawer still.</param>
/// <param name="LivingPark">The region in whose living park they grew, or null. <paramref name="By"/> is null then, and so is <paramref name="From"/> for who took them there.</param>
public sealed record SeedGift(
    Guid Id, PlantKind Kind, string? From, DateTimeOffset GivenAt, GiftSource Source, string? By, DateTimeOffset? PollinatedAt, GiftParent? SeedParent,
    GiftParent? PollenParent, bool IsPollenUnknown, FoundAt? Found, int InDrawer, string? LivingPark = null);

/// <summary>A parent on a label, as the giver knew it.</summary>
/// <param name="Id">The same for the same plant, and gives its picture its shape. It can't be looked up.</param>
/// <param name="Name">What its gardener called it, or null. Gone once they have left.</param>
/// <param name="Kind">What kind it was.</param>
/// <param name="Looks">How it looked at its finest in flower, as the API sends looks, or null if it hadn't flowered.</param>
/// <param name="Traits">Codes of the hidden traits that were seen on it.</param>
/// <param name="IsWild">Whether it was a wild plant, from which an insect brought the pollen. Then nobody saw it, and it has no looks.</param>
/// <param name="IsFromPark">The same for a plant of the giver's living park. In which region isn't told (ADR 0051, J8).</param>
public sealed record GiftParent(Guid Id, string? Name, string? Kind, JsonElement? Looks, IReadOnlyList<string> Traits, bool IsWild = false, bool IsFromPark = false);

/// <summary>Whether a flower was shown to whoever gave its seed, and why not.</summary>
public enum ShowingOutcome
{
    /// <summary>It was, now or before.</summary>
    Shown,

    /// <summary>It hasn't flowered, came with no gift, or there is nobody any more to show it to.</summary>
    NothingToShow,

    /// <summary>The gardener has no such plant.</summary>
    NoSuchPlant,
}

/// <summary>Whether a seed was taken from a living park, and why not.</summary>
public enum ParkSeedOutcome
{
    /// <summary>It is in the drawer.</summary>
    Taken,

    /// <summary>There is no such pod, or it isn't ripe.</summary>
    NoSuchPod,

    /// <summary>Only the seed that stays in the park is left in it.</summary>
    LastOne,

    /// <summary>The gardener has taken this week's three.</summary>
    NoneLeft,
}

/// <summary>Whether seeds were given, and why not.</summary>
public enum GivingOutcome
{
    /// <summary>They are in the other drawer.</summary>
    Given,

    /// <summary>There aren't so many of them in the drawer.</summary>
    NotInDrawer,

    /// <summary>There is nobody like that who takes seeds.</summary>
    NobodyThere,
}
