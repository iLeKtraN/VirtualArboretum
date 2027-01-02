using System.Data;
using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;
using VirtualArboretum.Plant.Core;

using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>What is around the plant: the gardener, the seeds on offer, past plants and their history. Changes no plant.</summary>
public sealed class GardenStore
{
    private readonly string _connectionString;

    /// <param name="connectionString">The project's database.</param>
    public GardenStore(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
    }

    /// <summary>Stops a host that doesn't fit the database, such as when a migration is missing: the codes must match the lookup tables
    /// (ADR 0011).</summary>
    /// <exception cref="InvalidOperationException">It doesn't fit.</exception>
    public async Task CheckDatabaseAsync(CancellationToken cancellationToken = default)
    {
        await CheckAsync("SELECT code FROM dbo.life_stage;", "life stages", Enum.GetValues<LifeStage>().Select(LifeStageCodes.ToCode));
        await CheckAsync("SELECT code FROM dbo.care_action;", "care actions", CareCodes.All);
        await CheckAsync("SELECT code FROM dbo.notice_kind;", "notice kinds", NoticeText.Kinds);

        if ((await Work.ReadAsync(_connectionString, "SELECT COL_LENGTH('dbo.plant', 'name');", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database's plants have no name column. Has every migration been applied?");
        }

        if ((await Work.ReadAsync(
            _connectionString, "SELECT IIF(OBJECT_ID('dbo.plant_note') IS NULL OR OBJECT_ID('dbo.guess_kind') IS NULL, NULL, 1);", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database has no tables for notes or guesses about plants. Has every migration been applied?");
        }

        if ((await Work.ReadAsync(_connectionString, "SELECT OBJECT_ID('dbo.plant_spot');", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database has no table for where plants are. Has every migration been applied?");
        }

        if ((await Work.ReadAsync(_connectionString, "SELECT OBJECT_ID('dbo.garden_place');", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database has no table for the places in a garden. Has every migration been applied?");
        }

        if ((await Work.ReadAsync(_connectionString, "SELECT IIF(OBJECT_ID('dbo.bred_seed') IS NULL OR OBJECT_ID('dbo.bred_cross') IS NULL, NULL, 1);", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database has no tables for pods, seeds and crosses. Has every migration been applied?");
        }

        if ((await Work.ReadAsync(_connectionString, "SELECT OBJECT_ID('dbo.garden');", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database has no table for gardens. Has every migration been applied?");
        }

        if ((await Work.ReadAsync(_connectionString, "SELECT OBJECT_ID('dbo.variety');", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database has no table for varieties. Has every migration been applied?");
        }

        if ((await Work.ReadAsync(_connectionString, "SELECT OBJECT_ID('dbo.plant_start');", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database has no table for how plants start. Has every migration been applied?");
        }

        if ((await Work.ReadAsync(_connectionString, "SELECT COL_LENGTH('dbo.plant', 'size_share');", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database's plants have no columns for their growth. Has every migration been applied?");
        }

        if ((await Work.ReadAsync(_connectionString, "SELECT OBJECT_ID('dbo.ground_seed');", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database has no table for seeds on the ground. Has every migration been applied?");
        }

        if ((await Work.ReadAsync(_connectionString, "SELECT COL_LENGTH('dbo.plant_day', 'stressed_neighbour_id');", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database keeps no neighbours with a plant's days. Has every migration been applied?");
        }

        if ((await Work.ReadAsync(_connectionString, "SELECT OBJECT_ID('dbo.remove_gardener');", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database has no way to remove somebody who leaves. Has every migration been applied?");
        }

        if ((await Work.ReadAsync(_connectionString, "SELECT OBJECT_ID('dbo.seed_gift');", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database has no table for gifts. Has every migration been applied?");
        }

        await CheckAsync("SELECT code FROM dbo.plant_start;", "ways to start", StartCodes.All);
        await CheckAsync("SELECT code FROM dbo.pollination_way;", "ways of pollination", Pods.Ways);
        await CheckAsync("SELECT code FROM dbo.flower_colour;", "colours of flowers", GuessStore.ColourCodes);
        await CheckAsync("SELECT code FROM dbo.garden_place;", "places in a garden", GardenPlace.All.Concat(GardenPlace.InPark).Select(place => place.Code));
        await CheckAsync("SELECT code FROM dbo.guess_kind;", "kinds of guesses", GuessStore.KindCodes);
        if ((await Work.ReadAsync(_connectionString, "SELECT OBJECT_ID('dbo.outside_pollen');", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database has no table for pollen from outside. Has every migration been applied?");
        }

        if ((await Work.ReadAsync(_connectionString, "SELECT OBJECT_ID('dbo.wild_child');", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database has no table for what a living park gives back. Has every migration been applied?");
        }

        if ((await Work.ReadAsync(_connectionString, "SELECT COL_LENGTH('dbo.wild_find', 'brought_from');", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database has no column for where a bird came from. Has every migration been applied?");
        }

        await CheckAsync("SELECT code FROM dbo.gift_source;", "sources of gifts", GiftStore.SourceCodes);
        await CheckAsync("SELECT code FROM dbo.spot;", "spots", SpotCodes.All);

        async Task CheckAsync(string sql, string what, IEnumerable<string> expected)
        {
            var stored = await Work.ReadAsync(_connectionString, sql, reader => reader.GetString(0), cancellationToken);
            if (!expected.ToHashSet().SetEquals(stored))
            {
                throw new InvalidOperationException(
                    $"The database's {what} are {string.Join(", ", stored)}, but the program expects {string.Join(", ", expected)}. Has every migration been applied?");
            }
        }
    }

    /// <summary>Fails if the database can't be reached or read.</summary>
    public Task PingAsync(CancellationToken cancellationToken = default) =>
        Work.ReadAsync(_connectionString, "SELECT MIN(gardener_id) FROM dbo.gardener;", _ => 0, cancellationToken);

    /// <summary>The one gardener of Phase 1, added the first time.</summary>
    public async Task<long> GetOrAddGardenerAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var command = work.Command("""
            INSERT dbo.gardener (display_name)
            SELECT N'Gardener'
            WHERE NOT EXISTS (SELECT 1 FROM dbo.gardener WITH (UPDLOCK, HOLDLOCK));

            SELECT MIN(gardener_id) FROM dbo.gardener;
            """);
        var gardenerId = (long)(await command.ExecuteScalarAsync(cancellationToken))!;
        await work.CommitAsync(cancellationToken);
        return gardenerId;
    }


    /// <summary>The plants in the garden, alive or dead, as last saved.</summary>
    public Task<List<PlantSummary>> ListGardenAsync(long gardenerId, CancellationToken cancellationToken = default) =>
        ReadSummariesAsync("p.gardener_id = @gardener_id AND p.place_code IS NOT NULL", cancellationToken, ("@gardener_id", gardenerId));

    /// <summary>The plants that were cleared from the garden, the last to have lived first.</summary>
    public Task<List<PlantSummary>> ListPastPlantsAsync(long gardenerId, CancellationToken cancellationToken = default) =>
        ReadSummariesAsync("p.gardener_id = @gardener_id AND p.cleared_at IS NOT NULL", cancellationToken, ("@gardener_id", gardenerId));

    /// <summary>Every plant the gardener ever planted, as last saved.</summary>
    public Task<List<PlantSummary>> ListAllAsync(long gardenerId, CancellationToken cancellationToken = default) =>
        ReadSummariesAsync("p.gardener_id = @gardener_id", cancellationToken, ("@gardener_id", gardenerId));

    /// <summary>One of the gardener's plants as last saved, or null if they have no such plant.</summary>
    public async Task<PlantSummary?> FindPlantAsync(long gardenerId, Guid publicId, CancellationToken cancellationToken = default) =>
        (await ReadSummariesAsync(
            "p.gardener_id = @gardener_id AND p.public_id = @public_id", cancellationToken, ("@gardener_id", gardenerId), ("@public_id", publicId)))
        .FirstOrDefault();

    /// <summary>Names one of the gardener's plants, or takes its name away. False if they have no such plant.</summary>
    /// <remarks>A name changes nothing about how the plant lives, so there is nothing to catch up first.</remarks>
    public async Task<bool> RenamePlantAsync(long gardenerId, Guid publicId, string? name, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var update = work.Command("UPDATE dbo.plant SET name = @name WHERE gardener_id = @gardener_id AND public_id = @public_id;");
        update.Parameters.Add("@name", SqlDbType.NVarChar, 40).Value = (object?)name ?? DBNull.Value;
        update.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        update.Parameters.Add("@public_id", SqlDbType.UniqueIdentifier).Value = publicId;
        var isFound = await update.ExecuteNonQueryAsync(cancellationToken) == 1;
        await work.CommitAsync(cancellationToken);
        return isFound;
    }

    /// <summary>
    /// What happened to a plant and what was done for it, newest first. Null if the gardener has no such plant.
    /// </summary>
    /// <remarks>
    /// Care counts from the start of its hour, where events are dated, so within an hour care comes before what it led to.
    /// </remarks>
    public async Task<IReadOnlyList<HistoryEntry>?> ReadHistoryAsync(long gardenerId, Guid publicId, CancellationToken cancellationToken = default)
    {
        if (await FindPlantAsync(gardenerId, publicId, cancellationToken) is not { } plant)
        {
            return null;
        }

        var events = await Work.ReadAsync(
            _connectionString,
            """
            SELECT e.occurred_at, e.kind, CAST(e.detail AS nvarchar(max))
            FROM dbo.plant_event AS e WITH (FORCESEEK) JOIN dbo.plant AS p ON p.plant_id = e.plant_id
            WHERE p.public_id = @public_id
            ORDER BY e.occurred_at, e.plant_event_id;
            """,
            reader => new HistoryEntry(reader.GetDateTimeOffset(0), new PlantEvent(reader.GetDateTimeOffset(0), reader.GetString(1), Work.TextOrNull(reader, 2)), null),
            cancellationToken,
            ("@public_id", publicId));
        var care = await Work.ReadAsync(
            _connectionString,
            """
            SELECT c.occurred_at, c.action, CAST(c.parameters AS nvarchar(max))
            FROM dbo.care_event AS c JOIN dbo.plant AS p ON p.plant_id = c.plant_id
            WHERE p.public_id = @public_id
            ORDER BY c.occurred_at, c.care_event_id;
            """,
            reader => new HistoryEntry(reader.GetDateTimeOffset(0), null, CareCodes.Read(reader.GetString(1), Work.TextOrNull(reader, 2))),
            cancellationToken,
            ("@public_id", publicId));

        var pollen = await ReadPollenAsync(publicId, cancellationToken);
        var warnings = await ReadWarningsAsync(publicId, cancellationToken);
        if (warnings.Find(warning => warning.IsWarner) is { } own)
        {
            events = [.. events.Select(entry => entry.OccurredAt == own.At && IsWarning(entry.Event!) ? entry with { Event = own.AddTo(entry.Event!) } : entry)];
        }

        var heard = warnings.Where(warning => !warning.IsWarner)
            .Select(warning => new HistoryEntry(warning.At, warning.AddTo(new PlantEvent(warning.At, HistoryEntry.NeighbourWarned)), null));

        // Outdoors to outdoors is a change of place. Which hexagon isn't told.
        var moves = await Work.ReadAsync(
            _connectionString,
            """
            SELECT s.moved_at, s.spot_code, LAG(s.spot_code) OVER (ORDER BY s.since), IIF(s.since = p.planted_at, 1, 0)
            FROM dbo.plant_spot AS s JOIN dbo.plant AS p ON p.plant_id = s.plant_id
            WHERE p.public_id = @public_id
            ORDER BY s.since;
            """,
            reader =>
            {
                var (at, to) = (reader.GetDateTimeOffset(0), reader.GetString(1));
                var kind = Work.TextOrNull(reader, 2) == to ? HistoryEntry.PlaceChanged
                    : reader.GetInt32(3) == 1 ? HistoryEntry.PlantedIn
                    : HistoryEntry.Moved;
                var start = kind != HistoryEntry.PlantedIn ? "" : plant.IsSelfSown ? ""","start":"self_sown" """.TrimEnd() : plant.Start == PlantStart.Sapling ? ""","start":"sapling" """.TrimEnd() : "";
                return new HistoryEntry(at, new PlantEvent(at, kind, $$"""{"to":"{{to}}"{{start}}}"""), null);
            },
            cancellationToken,
            ("@public_id", publicId));

        // A seed in the greenhouse has no line, since that it sprouted says enough. A sapling never sprouts.
        if (plant.Start == PlantStart.Sapling && !moves.Exists(entry => entry.Event!.Kind == HistoryEntry.PlantedIn))
        {
            moves.Insert(0, new HistoryEntry(
                plant.PlantedAt, new PlantEvent(plant.PlantedAt, HistoryEntry.PlantedIn, """{"to":"greenhouse","start":"sapling"}"""), null));
        }

        HistoryEntry[] end = plant.TakenOutAt is { } takenOutAt ? [new HistoryEntry(takenOutAt, new PlantEvent(takenOutAt, HistoryEntry.TakenOut), null)] : [];

        // OrderBy keeps the order of equals, so each log stays in its own order.
        return [.. moves.Concat(care).Concat(pollen).Concat(events).Concat(heard).Concat(end).OrderBy(entry => StepGrid.AtOrBefore(entry.OccurredAt)).Reverse()];
    }

    /// <summary>
    /// The pods on the plants in a garden, or on one of them, by plant and in the order the pollen came. Pollen that made no pod, the plant's
    /// own or that of another genus, has an entry without a number.
    /// </summary>
    public async Task<ILookup<Guid, PlantPod>> ListPodsAsync(long gardenerId, Guid? plantId = null, CancellationToken cancellationToken = default)
    {
        var rows = await Work.ReadAsync(
            _connectionString,
            $"""
            SELECT {PlantKind.ColumnsOf("other")}, p.public_id, o_pod.public_id, o_pod.pod_number, o_pod.branch_key, other.public_id, other.name, o_pod.pollen_branch_key,
                   o_pod.way_code, o_pod.pollinated_at,
                   (SELECT STRING_AGG(b.seed_number, ',') WITHIN GROUP (ORDER BY b.seed_number) FROM dbo.bred_seed AS b WHERE b.pollination_id = o_pod.pollination_id),
                   o_pod.flowering, (SELECT STRING_AGG(b.seed_number, ',') WITHIN GROUP (ORDER BY b.seed_number) FROM dbo.bred_seed AS b WHERE b.pollination_id = o_pod.pollination_id AND b.was_given = 1), {PlantKind.ColumnsOfSeeds("o")}, {PlantKind.ColumnsOfOutside("o")}, o_pod.head_number
            FROM dbo.plant AS p {PlantStore.OfGardener}
            CROSS APPLY
            (
                -- Two indexes share the work, and reading by them waits for nobody else's garden.
                SELECT * FROM dbo.pollination WITH (FORCESEEK) WHERE plant_id = p.plant_id AND pod_number IS NOT NULL
                UNION ALL
                SELECT * FROM dbo.pollination WITH (FORCESEEK) WHERE plant_id = p.plant_id AND pod_number IS NULL
            ) AS o_pod
            LEFT JOIN dbo.plant AS other WITH (FORCESEEK) ON other.plant_id = o_pod.pollen_plant_id
            {PlantKind.JoinOfOutside("o")}
            {PlantKind.JoinsOf("other")}
            {PlantKind.JoinsOfSeeds("o")}
            WHERE p.gardener_id = @gardener_id AND p.place_code IS NOT NULL {(plantId is null ? "" : "AND p.public_id = @plant_id")}
            ORDER BY o_pod.pollination_id;
            """,
            reader =>
            {
                var (plant, pollen, seeds) = (reader.GetGuid(K), reader.IsDBNull(K + 4) ? (Guid?)null : reader.GetGuid(K + 4), PlantKind.Read(reader, K + 12));
                var headAt = reader.FieldCount - 1;
                var isHidden = pollen is not { } giver || seeds.HidesPollenOf(giver, plant);
                return (Plant: plant, Pod: new PlantPod(
                    reader.GetGuid(K + 1),
                    reader.GetInt16(K + 10),
                    reader.IsDBNull(K + 2) ? null : reader.GetByte(K + 2),
                    new PodSite(!reader.IsDBNull(K + 3), reader.IsDBNull(headAt) ? null : reader.GetInt16(headAt)),
                    isHidden ? null : new PlantLabel(pollen!.Value, Work.TextOrNull(reader, K + 5) ?? PlantKind.Read(reader, 0).Name),
                    !isHidden && !reader.IsDBNull(K + 6),
                    Pods.WayOf(reader.GetString(K + 7)),
                    reader.GetDateTimeOffset(K + 8),
                    ReadNumbers(reader, K + 9),
                    ReadNumbers(reader, K + 11),
                    seeds,
                    seeds.ReadOutside(reader, headAt - PlantKind.OutsideColumns)));
            },
            cancellationToken,
            plantId is { } id ? [("@gardener_id", gardenerId), ("@plant_id", id)] : [("@gardener_id", gardenerId)]);
        return rows.ToLookup(row => row.Plant, row => row.Pod);

        static List<int> ReadNumbers(SqlDataReader reader, int column) =>
            Work.TextOrNull(reader, column)?.Split(',').Select(number => int.Parse(number, CultureInfo.InvariantCulture)).ToList() ?? [];
    }

    /// <summary>Where the pods of a plant grew and since when, in the garden or past, for its replay. None if it isn't the gardener's.</summary>
    public async Task<IReadOnlyList<PodThen>> ListPodsThenAsync(long gardenerId, Guid plantId, CancellationToken cancellationToken = default) =>
        await Work.ReadAsync(
            _connectionString,
            """
            SELECT o.flowering, o.pollinated_at, o.branch_key, o.head_number
            FROM dbo.pollination AS o
            JOIN dbo.plant AS p ON p.plant_id = o.plant_id
            WHERE p.gardener_id = @gardener_id AND p.public_id = @plant_id AND o.pod_number IS NOT NULL
            ORDER BY o.pollination_id;
            """,
            reader => new PodThen(reader.GetInt16(0), reader.GetDateTimeOffset(1), new PodSite(!reader.IsDBNull(2), reader.IsDBNull(3) ? null : reader.GetInt16(3))),
            cancellationToken, ("@gardener_id", gardenerId), ("@plant_id", plantId));

    /// <summary>The parents of a plant that was bred, or null for one from the seed shelf.</summary>
    public async Task<Origin?> FindOriginAsync(Guid publicId, CancellationToken cancellationToken = default) => (await ReadOriginsAsync(
        _connectionString,
        "JOIN dbo.plant AS p ON p.pollination_id = o_pod.pollination_id WHERE p.public_id = @public_id",
        cancellationToken,
        ("@public_id", publicId))).FirstOrDefault();

    /// <summary>Reads pollinations as origins. What follows the join has the pollination as <c>o_pod</c> and the seed parent as <c>bearer</c>.</summary>
    internal static Task<List<Origin>> ReadOriginsAsync(
        string connectionString, string where, CancellationToken cancellationToken, params (string Name, object Value)[] parameters) =>
        Work.ReadAsync(
            connectionString,
            $"""
            SELECT o_pod.public_id, {PlantKind.ColumnsOfSeeds("o")}, o_pod.pollinated_at,
                   bearer.public_id, bearer.name, {PlantKind.ColumnsOf("bearer")},
                   giver.public_id, giver.name, {PlantKind.ColumnsOf("giver")}, {PlantKind.ColumnsOfOutside("o")}
            FROM dbo.pollination AS o_pod
            {PlantKind.JoinsOfSeeds("o")}
            JOIN dbo.plant AS bearer ON bearer.plant_id = o_pod.plant_id
            {PlantKind.JoinsOf("bearer")}
            LEFT JOIN dbo.plant AS giver ON giver.plant_id = o_pod.pollen_plant_id
            {PlantKind.JoinOfOutside("o")}
            {PlantKind.JoinsOf("giver")}
            {where};
            """,
            reader =>
            {
                var (kind, bearer, giver) = (PlantKind.Read(reader, 1), reader.GetGuid(K + 2), reader.IsDBNull((2 * K) + 4) ? (Guid?)null : reader.GetGuid((2 * K) + 4));
                return new Origin(
                    reader.GetGuid(0),
                    kind,
                    new PlantLabel(bearer, Work.TextOrNull(reader, K + 3) ?? PlantKind.Read(reader, K + 4).Name),
                    giver is not { } other || kind.HidesPollenOf(other, bearer) ? null : new PlantLabel(other, Work.TextOrNull(reader, (2 * K) + 5) ?? PlantKind.Read(reader, (2 * K) + 6).Name),
                    reader.GetDateTimeOffset(K + 1),
                    kind.ReadOutside(reader, (3 * K) + 6));
            },
            cancellationToken,
            parameters);

    private const int K = PlantKind.Columns; // the columns behind those of a kind

    private const string WarningTrait = "WRN";

    private static bool IsWarning(PlantEvent item) =>
        item.Kind == PlantEventKinds.TraitDiscovered && JsonNode.Parse(item.Detail!)!["trait"]!.GetValue<string>() == WarningTrait;

    // When a plant was found to warn its neighbours, and which of them was stressed then. It stands in both journals (F40).
    private Task<List<Warning>> ReadWarningsAsync(Guid publicId, CancellationToken cancellationToken) => Work.ReadAsync(
        _connectionString,
        $"""
        SELECT {PlantKind.ColumnsOf("other")}, d.since, IIF(d.warner_id = p.plant_id, 1, 0), other.name
        FROM dbo.plant AS p
        CROSS APPLY
        (
            SELECT stressed_neighbour_id AS other_id, plant_id AS warner_id, since FROM dbo.plant_day WITH (FORCESEEK)
            WHERE plant_id = p.plant_id AND stressed_neighbour_id IS NOT NULL
            UNION ALL
            SELECT plant_id, plant_id, since FROM dbo.plant_day WITH (FORCESEEK)
            WHERE stressed_neighbour_id = p.plant_id AND stressed_neighbour_id IS NOT NULL
        ) AS d
        JOIN dbo.plant_event AS e WITH (FORCESEEK) ON e.plant_id = d.warner_id AND e.occurred_at = d.since
            AND e.kind = '{PlantEventKinds.TraitDiscovered}' AND JSON_VALUE(e.detail, '$.trait') = '{WarningTrait}'
        JOIN dbo.plant AS other ON other.plant_id = d.other_id
        {PlantKind.JoinsOf("other")}
        WHERE p.public_id = @public_id
        ORDER BY d.since;
        """,
        reader => new Warning(reader.GetDateTimeOffset(K), reader.GetInt32(K + 1) == 1, Work.TextOrNull(reader, K + 2) ?? PlantKind.Read(reader, 0).Name),
        cancellationToken,
        ("@public_id", publicId));

    private sealed record Warning(DateTimeOffset At, bool IsWarner, string? Other)
    {
        public PlantEvent AddTo(PlantEvent item)
        {
            var detail = item.Detail is null ? [] : JsonNode.Parse(item.Detail)!.AsObject();
            if (Other is not null)
            {
                detail["other"] = Other;
            }

            return item with { Detail = detail.ToJsonString() };
        }
    }

    // It stands in both journals (F14). While a cross isn't identified, only in that of the plant that bears it, and without the other's name.
    private Task<List<HistoryEntry>> ReadPollenAsync(Guid publicId, CancellationToken cancellationToken) => Work.ReadAsync(
        _connectionString,
        $"""
        SELECT {PlantKind.ColumnsOf("other")}, o.pollinated_at, o.way_code, IIF(o.pod_number IS NULL, 0, 1), IIF(o.plant_id = p.plant_id, 1, 0),
               IIF(o.plant_id = o.pollen_plant_id, 1, 0), other.name, IIF(o.plant_id = p.plant_id, o.branch_key, o.pollen_branch_key),
               IIF((o.pollen_plant_id IS NULL OR o.plant_id <> o.pollen_plant_id) AND o.bred_cross_id IS NOT NULL AND c.identified_at IS NULL, 1, 0), {PlantKind.ColumnsOfOutside("o")}
        FROM dbo.plant AS p
        JOIN dbo.pollination AS o ON p.plant_id IN (o.plant_id, o.pollen_plant_id)
        {PlantKind.JoinOfOutside("o", "o")}
        LEFT JOIN dbo.plant AS other ON other.plant_id = IIF(o.plant_id = p.plant_id, o.pollen_plant_id, o.plant_id)
        LEFT JOIN dbo.bred_cross AS c ON c.bred_cross_id = o.bred_cross_id
        {PlantKind.JoinsOf("other")}
        WHERE p.public_id = @public_id
          AND (o.plant_id = p.plant_id OR o.bred_cross_id IS NULL OR c.identified_at IS NOT NULL)
        ORDER BY o.pollinated_at, o.pollination_id;
        """,
        reader =>
        {
            var at = reader.GetDateTimeOffset(K);
            var (isOwn, isHidden) = (reader.GetInt32(K + 4) == 1, reader.GetInt32(K + 7) == 1);
            var outside = OutsidePollen.Read(reader, K + 8, isHidden);
            var detail = new JsonObject
            {
                ["way"] = reader.GetString(K + 1),
                ["result"] = reader.GetInt32(K + 2) == 1 ? "pod" : isOwn ? "rejected" : "not_related",
                ["side"] = isOwn ? "own" : outside is not null ? "outside" : isHidden ? "unknown" : reader.GetInt32(K + 3) == 1 ? "received" : "gave",
            };
            if (outside is not null && !isHidden)
            {
                (detail["other"], detail["region"]) = (outside.Name, outside.Region);
                if (outside.IsFromPark)
                {
                    detail["from_park"] = true;
                }
            }
            else if (!isOwn && !isHidden && (Work.TextOrNull(reader, K + 5) ?? PlantKind.Read(reader, 0).Name) is { } other)
            {
                detail["other"] = other;
            }

            if (!reader.IsDBNull(K + 6))
            {
                detail["flower"] = "branch";
            }

            return new HistoryEntry(at, new PlantEvent(at, HistoryEntry.Pollinated, detail.ToJsonString()), null);
        },
        cancellationToken,
        ("@public_id", publicId));

    // FORCESEEK on plant_event here and in the other reads without a lock: a scan holds a page of it while it waits for a plant that is being saved,
    // and that save waits for the page.
    private Task<List<PlantSummary>> ReadSummariesAsync(string where, CancellationToken cancellationToken, params (string Name, object Value)[] parameters) =>
        Work.ReadAsync(
            _connectionString,
            $"""
            SELECT p.public_id, p.planted_at, p.stage, p.is_alive, died.occurred_at, JSON_VALUE(died.detail, '$.cause'), p.name,
                   p.place_code, p.cleared_at, p.start_code, p.has_rotted, IIF(p.start_moisture IS NULL, 0, 1), {PlantKind.ColumnsOf("p")},
                   ISNULL(p_find.region_name, p_gift.region_name), ISNULL(p_find.park_name, p_gift.park_name), ISNULL(p_find.found_at, p_gift.found_at),
                   p_gift.public_id,
                   (SELECT giver.name FROM dbo.account AS giver WITH (FORCESEEK)
                    WHERE giver.gardener_id = p_gift.giver_id AND giver.access_ended_at IS NULL AND giver.leaving_since IS NULL
                        AND NOT EXISTS (SELECT 1 FROM dbo.shown_flower AS f WHERE f.plant_id = p.plant_id)
                        AND EXISTS (SELECT 1 FROM dbo.plant_event AS e WITH (FORCESEEK)
                                    WHERE e.plant_id = p.plant_id AND e.kind = '{PlantEventKinds.StageChanged}' AND JSON_VALUE(e.detail, '$.to') = 'flowering')),
                   ISNULL(p_find.brought_from, p_gift.brought_from)
            FROM dbo.plant AS p {PlantStore.OfGardener}
            {PlantKind.JoinsOf("p")}
            LEFT JOIN dbo.plant_event AS died WITH (FORCESEEK) ON died.plant_id = p.plant_id AND died.kind = '{PlantEventKinds.Died}'
            WHERE {where}
            ORDER BY ISNULL(died.occurred_at, p.cleared_at) DESC, p.plant_id DESC;
            """,
            reader => new PlantSummary(
                reader.GetGuid(0),
                reader.GetDateTimeOffset(1),
                LifeStageCodes.FromCode(reader.GetString(2)),
                reader.GetBoolean(3),
                reader.IsDBNull(4) ? null : reader.GetDateTimeOffset(4),
                Work.TextOrNull(reader, 5),
                Work.TextOrNull(reader, 6),
                PlantKind.Read(reader, 12),
                Work.TextOrNull(reader, 7) is { } place ? GardenPlace.FromCode(place) : null,
                reader.IsDBNull(8) ? null : reader.GetDateTimeOffset(8),
                StartCodes.FromCode(reader.GetString(9)),
                reader.GetBoolean(10),
                reader.GetInt32(11) == 1,
                reader.IsDBNull(K + 12) ? null : new FoundAt(reader.GetString(K + 12), Work.TextOrNull(reader, K + 13), reader.GetDateTimeOffset(K + 14), Work.TextOrNull(reader, K + 17)),
                reader.IsDBNull(K + 15) ? null : reader.GetGuid(K + 15),
                Work.TextOrNull(reader, K + 16)),
            cancellationToken,
            parameters);
}

/// <summary>A plant in a list, as last saved.</summary>
/// <param name="PublicId">Names the plant outside the database.</param>
/// <param name="PlantedAt">When its life started.</param>
/// <param name="Stage">How far it is, or got.</param>
/// <param name="IsAlive">False once dead.</param>
/// <param name="DiedAt">When it died, if it did.</param>
/// <param name="CauseOfDeath"><c>neglect</c>, <c>frost</c> or <c>old_age</c>, if it died.</param>
/// <param name="Name">What the gardener calls it, or null.</param>
/// <param name="Kind">What kind of plant it is.</param>
/// <param name="Place">Where it stands, or null once it was cleared.</param>
/// <param name="ClearedAt">When it was, or null.</param>
/// <param name="Start">Whether it was planted as a seed or a sapling.</param>
/// <param name="HasRotted">Whether it was dead for so long that it went away by itself (ADR 0044).</param>
/// <param name="IsSelfSown">Whether it came up by itself.</param>
/// <param name="Found">Where its seed was found in the wild, by the gardener or by whoever gave it to them, or null.</param>
/// <param name="Gift">The gift that its seed came with, or null.</param>
/// <param name="CanShowTo">Who gave its seed, once it has flowered and until it was shown to them (M29a). Otherwise null.</param>
public sealed record PlantSummary(
    Guid PublicId, DateTimeOffset PlantedAt, LifeStage Stage, bool IsAlive, DateTimeOffset? DiedAt, string? CauseOfDeath, string? Name,
    PlantKind Kind, GardenPlace? Place, DateTimeOffset? ClearedAt, PlantStart Start, bool HasRotted, bool IsSelfSown, FoundAt? Found, Guid? Gift = null,
    string? CanShowTo = null)
{
    /// <summary>Whether its packet showed its flowers. Those of a plant that was bred or found are a surprise.</summary>
    public bool IsFromShelf => Kind.Generation == 0 && Found is null;

    /// <summary>When it was taken out alive, or null.</summary>
    public DateTimeOffset? TakenOutAt => IsAlive ? ClearedAt : null;
}

/// <summary>Where a pod grew and since when.</summary>
/// <param name="Flowering">In which of the plant's flowerings, from 1.</param>
/// <param name="PollinatedAt">Since when.</param>
/// <param name="Site">On which flower.</param>
public sealed record PodThen(int Flowering, DateTimeOffset PollinatedAt, PodSite Site);

/// <summary>Pollen that reached a plant in the garden.</summary>
/// <param name="Id">Names it outside the database.</param>
/// <param name="Flowering">In which of the plant's flowerings, from 1.</param>
/// <param name="Number">Which of that flowering's pods it became, from 1, or null if it became none.</param>
/// <param name="Site">On which flower the pod grows.</param>
/// <param name="Pollen">The plant the pollen came from, which can be the same one. Null while an insects' cross isn't identified.</param>
/// <param name="IsPollenFromBranch">Whether it came from that plant's mutated branch.</param>
/// <param name="Way">How it got there.</param>
/// <param name="PollinatedAt">When.</param>
/// <param name="Kept">The numbers of the seeds that were kept.</param>
/// <param name="Given">Those of them that were given to somebody else since.</param>
/// <param name="Seeds">What kind of plant its seeds are.</param>
/// <param name="Outside">Where the pollen came from, if from outside the garden. Then <c>Pollen</c> is null.</param>
public sealed record PlantPod(
    Guid Id, int Flowering, int? Number, PodSite Site, PlantLabel? Pollen, bool IsPollenFromBranch, PollinationWay Way, DateTimeOffset PollinatedAt, IReadOnlyList<int> Kept,
    IReadOnlyList<int> Given, PlantKind Seeds, OutsidePollen? Outside);

/// <summary>Where a bred seed comes from (F21). All of it was known to the gardener before the seed was.</summary>
/// <param name="Pod">Names the pod outside the database.</param>
/// <param name="Kind">What a plant from it is called after.</param>
/// <param name="SeedParent">The plant that bore the pod.</param>
/// <param name="PollenParent">The plant that the pollen came from. Null while an insects' cross isn't identified.</param>
/// <param name="PollinatedAt">When.</param>
/// <param name="Outside">As for a pod.</param>
public sealed record Origin(Guid Pod, PlantKind Kind, PlantLabel SeedParent, PlantLabel? PollenParent, DateTimeOffset PollinatedAt, OutsidePollen? Outside);

/// <summary>One line of a plant's history: something that happened, or something the gardener did.</summary>
public sealed record HistoryEntry(DateTimeOffset OccurredAt, PlantEvent? Event, CareAction? Care)
{
    /// <summary>The seed or sapling was planted in the spot in the detail, or came up there by itself. Not in the log of events, like those below.</summary>
    public const string PlantedIn = "planted_in";

    /// <summary>A plant beside it warned its neighbours of its stress, by which that plant's trait was found; the detail says which.</summary>
    public const string NeighbourWarned = "neighbour_warned";

    /// <summary>The gardener moved the plant; the detail says to which spot.</summary>
    public const string Moved = "moved";

    /// <summary>The gardener changed their place, and the plant outdoors went with it.</summary>
    public const string PlaceChanged = "place_changed";

    /// <summary>Pollen came to the plant, or was taken from it. The detail says how, and what came of it.</summary>
    public const string Pollinated = "pollinated";

    /// <summary>The gardener took the plant out alive.</summary>
    public const string TakenOut = "taken_out";
}
