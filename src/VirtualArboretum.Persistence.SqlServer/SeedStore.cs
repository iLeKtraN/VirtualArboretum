using System.Data;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// The seed shelf and the gardener's drawer (docs/spec/phase-2.md, R25 to R30). Planting is in <see cref="PlantStore"/>.
/// </summary>
public sealed class SeedStore
{
    private readonly string _connectionString;
    private readonly PlantWorld _world;
    private readonly SeedShelf _shelf;
    private readonly TimeProvider _clock;
    private readonly PlaceStore _places;

    /// <param name="connectionString">The project's database.</param>
    /// <param name="world">What packets are worked out from.</param>
    /// <param name="shelf">What is on the shelf when.</param>
    /// <param name="clock">World time.</param>
    public SeedStore(string connectionString, PlantWorld world, SeedShelf shelf, TimeProvider clock)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(shelf);
        ArgumentNullException.ThrowIfNull(clock);
        (_connectionString, _world, _shelf, _clock, _places) = (connectionString, world, shelf, clock, new PlaceStore(connectionString));
    }

    /// <summary>Stops a host whose shelf doesn't fit the database.</summary>
    /// <exception cref="InvalidOperationException">There is no drawer, or a founder on the shelf isn't loaded.</exception>
    public async Task CheckDatabaseAsync(CancellationToken cancellationToken = default)
    {
        if ((await Work.ReadAsync(_connectionString, "SELECT OBJECT_ID('dbo.taken_seed');", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database has no table for seeds in the drawer. Has every migration been applied?");
        }

        var catalogues = await Work.ReadAsync(
            _connectionString, "SELECT MAX(catalogue_version) FROM dbo.catalogue_version;", reader => reader.IsDBNull(0) ? 0 : reader.GetInt32(0), cancellationToken);
        if (_world.NewestCatalogue is var newest && (newest.SeedMutations is null || newest.Version != catalogues[0]))
        {
            throw new InvalidOperationException(
                $"Seeds are bred under version {newest.Version} of the gene catalogue, but the database has version {catalogues[0]}. Has the migration runner loaded it?");
        }

        var loaded = await Work.ReadAsync(_connectionString, "SELECT code FROM dbo.founder;", reader => reader.GetString(0), cancellationToken);
        var missing = _shelf.Entries.Select(entry => entry.Founder).Except(loaded).ToList();
        if (missing.Count > 0)
        {
            throw new InvalidOperationException($"The database lacks founders on the seed shelf: {string.Join(", ", missing)}. Has the migration runner loaded them?");
        }
    }

    /// <summary>
    /// Every seed of the year, and which are there now for this gardener. What founders' descriptions say is left out: they are notes
    /// for designers and give away hidden traits. The packet is worked out from what shows instead.
    /// </summary>
    public async Task<IReadOnlyList<ShelfSeed>> ListAsync(long gardenerId, CancellationToken cancellationToken = default)
    {
        var calendar = await FindCalendarAsync(gardenerId, cancellationToken);
        var now = calendar.On(await TodayAsync(gardenerId, cancellationToken));
        var rows = await Work.ReadAsync(
            _connectionString,
            """
            SELECT f.code, f.name, g.sequence, g.catalogue_version, t.season_start, IIF(t.taken_seed_id IS NOT NULL AND t.plant_id IS NULL AND t.gone_at IS NULL, 1, 0)
            FROM dbo.founder AS f
            JOIN dbo.genome AS g ON g.genome_id = f.genome_id
            LEFT JOIN dbo.taken_seed AS t ON t.founder_code = f.code AND t.gardener_id = @gardener_id
            ORDER BY f.sort_order;
            """,
            reader => (
                Code: reader.GetString(0), Name: reader.GetString(1), Genome: reader.GetString(2), Catalogue: reader.GetInt32(3),
                TakenIn: reader.IsDBNull(4) ? (DateOnly?)null : DateOnly.FromDateTime(reader.GetDateTime(4)), InDrawer: reader.GetInt32(5)),
            cancellationToken,
            ("@gardener_id", gardenerId));

        return [.. from row in rows
                   group row by row.Code into taken
                   let entry = _shelf.Find(taken.Key)
                   where entry is not null
                   let seed = taken.First()
                   let dates = entry.Season is { } season ? NextOf(calendar, now, season) : null
                   let isOnShelf = dates is null || dates == now
                   select new ShelfSeed(
                       seed.Code,
                       seed.Name,
                       entry.LatinName,
                       _world.DescribeSeed(Genome.Parse(seed.Genome, _world.GetCatalogue(seed.Catalogue))),
                       entry.Season,
                       isOnShelf,
                       isOnShelf ? null : dates!.Start,
                       isOnShelf ? dates?.End.AddDays(-1) : null,
                       dates == now && taken.Any(row => row.TakenIn == now.Start),
                       taken.Sum(row => row.InDrawer),
                       entry.SaplingSeason is { } saplings ? OfferSapling(NextOf(calendar, now, saplings)) : null)];

        SaplingOffer OfferSapling(SeasonDates dates) =>
            dates == now ? new SaplingOffer(null, dates.End.AddDays(-1)) : new SaplingOffer(dates.Start, null);
    }

    /// <summary>Whether there is a sapling of a founder on this gardener's shelf now (F30). Any number can be planted.</summary>
    public async Task<bool> HasSaplingAsync(long gardenerId, string founderCode, CancellationToken cancellationToken = default) =>
        _shelf.Find(founderCode)?.SaplingSeason is { } season && (await FindCalendarAsync(gardenerId, cancellationToken)).On(await TodayAsync(gardenerId, cancellationToken)).Season == season;

    /// <summary>The bred seeds in the drawer, by the pod they came from, the newest first (F20, F21).</summary>
    public async Task<IReadOnlyList<BredSeeds>> ListBredAsync(long gardenerId, CancellationToken cancellationToken = default)
    {
        const string InDrawer = "SELECT COUNT(*) FROM dbo.bred_seed AS b WHERE b.pollination_id = o_pod.pollination_id AND b.plant_id IS NULL AND b.gone_at IS NULL";
        var counts = await Work.ReadAsync(
            _connectionString,
            $"SELECT o_pod.public_id, ({InDrawer}) FROM dbo.pollination AS o_pod JOIN dbo.plant AS p ON p.plant_id = o_pod.plant_id WHERE p.gardener_id = @gardener_id;",
            reader => (Pod: reader.GetGuid(0), InDrawer: reader.GetInt32(1)),
            cancellationToken,
            ("@gardener_id", gardenerId));
        var inDrawer = counts.Where(count => count.InDrawer > 0).ToDictionary(count => count.Pod, count => count.InDrawer);
        var origins = await GardenStore.ReadOriginsAsync(
            _connectionString,
            $"WHERE bearer.gardener_id = @gardener_id AND ({InDrawer}) > 0 ORDER BY o_pod.pollinated_at DESC, o_pod.pollination_id DESC",
            cancellationToken,
            ("@gardener_id", gardenerId));

        // A seed that was sown between the two questions is in neither.
        return [.. origins.Where(origin => inDrawer.ContainsKey(origin.Pod)).Select(origin => new BredSeeds(origin, inDrawer[origin.Pod]))];
    }

    /// <summary>The bred seeds that lie on the ground outdoors, by the pod they fell from, the newest first (ADR 0044, Decision 9).</summary>
    public async Task<IReadOnlyList<FallenSeeds>> ListOnGroundAsync(long gardenerId, CancellationToken cancellationToken = default)
    {
        const string OnGround = "dbo.ground_seed AS s WITH (FORCESEEK(ix_ground_seed_garden (gardener_id))) WHERE s.gardener_id = @gardener_id AND s.gone_at IS NULL";
        var rows = await Work.ReadAsync(
            _connectionString,
            $"""
            SELECT (SELECT o.public_id FROM dbo.pollination AS o WHERE o.pollination_id = s.pollination_id), s.seed_number, s.fell_at FROM {OnGround};
            """,
            reader => (Pod: reader.GetGuid(0), Number: (int)reader.GetByte(1), FellAt: reader.GetDateTimeOffset(2)),
            cancellationToken,
            ("@gardener_id", gardenerId));
        var fallen = rows.ToLookup(row => row.Pod);
        var origins = await GardenStore.ReadOriginsAsync(
            _connectionString, $"WHERE o_pod.pollination_id IN (SELECT s.pollination_id FROM {OnGround})", cancellationToken, ("@gardener_id", gardenerId));

        // A seed that came up between the two questions is in neither.
        return [.. from origin in origins
                   let seeds = fallen[origin.Pod].ToList()
                   where seeds.Count > 0
                   orderby seeds[0].FellAt descending, origin.PollinatedAt descending, origin.Pod
                   select new FallenSeeds(origin, [.. seeds.Select(seed => seed.Number).Order()], seeds[0].FellAt, seeds[0].FellAt.AddDays(_world.GardenRules.Seedlings.SeedLastsDays))];
    }

    /// <summary>Takes a seed of this season for the drawer (R28). Taking it again in the same season changes nothing.</summary>
    public async Task<TakingOutcome> TakeAsync(long gardenerId, string founderCode, CancellationToken cancellationToken = default)
    {
        if (_shelf.Find(founderCode) is not { } entry)
        {
            return TakingOutcome.UnknownSeed;
        }

        var now = (await FindCalendarAsync(gardenerId, cancellationToken)).On(await TodayAsync(gardenerId, cancellationToken));
        if (entry.Season is null)
        {
            return TakingOutcome.AlwaysThere;
        }

        if (entry.Season != now.Season)
        {
            return TakingOutcome.OutOfSeason;
        }

        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var insert = work.Command("""
            INSERT dbo.taken_seed (gardener_id, founder_code, season_start, taken_at)
            SELECT @gardener_id, @founder_code, @season_start, @taken_at
            WHERE NOT EXISTS (
                SELECT 1 FROM dbo.taken_seed WITH (UPDLOCK, HOLDLOCK)
                WHERE gardener_id = @gardener_id AND founder_code = @founder_code AND season_start = @season_start);
            """);
        insert.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        insert.Parameters.Add("@founder_code", SqlDbType.VarChar, 32).Value = founderCode;
        insert.Parameters.Add("@season_start", SqlDbType.Date).Value = now.Start;
        Work.AddTime(insert, "@taken_at", _clock.GetUtcNow());
        await insert.ExecuteNonQueryAsync(cancellationToken);
        await work.CommitAsync(cancellationToken);
        return TakingOutcome.Taken;
    }

    /// <summary>Tells the gardener once that a new season's seed is on the shelf, in the list only (R29). Not if they have taken it already.</summary>
    public async Task TellNewSeedAsync(long gardenerId, CancellationToken cancellationToken = default)
    {
        var now = (await FindCalendarAsync(gardenerId, cancellationToken)).On(await TodayAsync(gardenerId, cancellationToken));
        var founder = _shelf.Entries.Single(entry => entry.Season == now.Season).Founder;
        var midnight = now.Start.ToDateTime(TimeOnly.MinValue);
        var since = new DateTimeOffset(midnight, (await _places.FindClockAsync(gardenerId, _world, cancellationToken)).GetUtcOffset(midnight)).ToUniversalTime();

        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        string name;
        await using (var find = work.Command("""
            SELECT name FROM dbo.founder
            WHERE code = @founder_code
                AND NOT EXISTS (SELECT 1 FROM dbo.taken_seed WHERE gardener_id = @gardener_id AND founder_code = @founder_code AND season_start = @season_start)
                AND NOT EXISTS (SELECT 1 FROM dbo.notice WHERE gardener_id = @gardener_id AND kind_code = @kind_code
                    AND occurred_at > DATEADD(DAY, -2, @since) AND occurred_at < DATEADD(DAY, 2, @since)); -- midnight comes at another moment after a change of place
            """))
        {
            find.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
            find.Parameters.Add("@founder_code", SqlDbType.VarChar, 32).Value = founder;
            find.Parameters.Add("@season_start", SqlDbType.Date).Value = now.Start;
            find.Parameters.Add("@kind_code", SqlDbType.VarChar, 32).Value = NoticeText.NewSeed;
            Work.AddTime(find, "@since", since);
            if (await find.ExecuteScalarAsync(cancellationToken) is not string found)
            {
                return;
            }

            name = found;
        }

        await NoticeWriter.WriteAsync(
            work, gardenerId, source: null, since, NoticeText.SeedOnShelf(name, now.End.AddDays(-1)), canPush: false, _clock.GetUtcNow(), cancellationToken);
        await work.CommitAsync(cancellationToken);
    }

    private async Task<DateOnly> TodayAsync(long gardenerId, CancellationToken cancellationToken) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(_clock.GetUtcNow(), await _places.FindClockAsync(gardenerId, _world, cancellationToken)).Date);

    private async Task<SeedCalendar> FindCalendarAsync(long gardenerId, CancellationToken cancellationToken) =>
        await _places.FindAsync(gardenerId, cancellationToken) is { } place ? SeedCalendar.For(place.Hexagon, place.Climate) : SeedCalendar.Usual;

    private static SeasonDates NextOf(SeedCalendar calendar, SeasonDates from, Season season)
    {
        while (from.Season != season)
        {
            from = calendar.On(from.End);
        }

        return from;
    }
}

/// <summary>A seed on the shelf, now or later in the year.</summary>
/// <param name="Code">The founder's code.</param>
/// <param name="Name">Its common name.</param>
/// <param name="LatinName">Its Latin name.</param>
/// <param name="Packet">What the packet shows.</param>
/// <param name="Season">Its season, or null if it is always there.</param>
/// <param name="IsOnShelf">Whether it is there now.</param>
/// <param name="ComesOn">The day it comes back, or null if it is there.</param>
/// <param name="LeavesAfter">The last day it is there, or null if it isn't there or always is.</param>
/// <param name="IsTaken">Whether the gardener has taken this season's.</param>
/// <param name="InDrawer">How many the gardener has in the drawer.</param>
/// <param name="Sapling">When there is a sapling of it too, or null for never.</param>
public sealed record ShelfSeed(
    string Code, string Name, string LatinName, SeedPacket Packet, Season? Season, bool IsOnShelf, DateOnly? ComesOn, DateOnly? LeavesAfter, bool IsTaken, int InDrawer,
    SaplingOffer? Sapling);

/// <summary>A young plant on the shelf for one season, planted straight from there.</summary>
/// <param name="ComesOn">The day it comes back, or null if it is there now.</param>
/// <param name="LeavesAfter">The last day it is there, or null if it isn't there.</param>
public sealed record SaplingOffer(DateOnly? ComesOn, DateOnly? LeavesAfter);

/// <summary>The seeds of one pod that are in the drawer.</summary>
/// <param name="Origin">Where they come from.</param>
/// <param name="InDrawer">How many are left.</param>
public sealed record BredSeeds(Origin Origin, int InDrawer);

/// <summary>The seeds of one pod that lie on the ground.</summary>
/// <param name="Origin">Where they come from.</param>
/// <param name="Seeds">Their numbers, from 1 to 3.</param>
/// <param name="FellAt">When they fell.</param>
/// <param name="RotsAt">When those that are left rot.</param>
public sealed record FallenSeeds(Origin Origin, IReadOnlyList<int> Seeds, DateTimeOffset FellAt, DateTimeOffset RotsAt);

/// <summary>Whether a seed was taken, and why not.</summary>
public enum TakingOutcome
{
    /// <summary>It is in the drawer, or was taken earlier this season.</summary>
    Taken,

    /// <summary>It is another season's.</summary>
    OutOfSeason,

    /// <summary>A common seed needs no taking.</summary>
    AlwaysThere,

    /// <summary>There is no such seed.</summary>
    UnknownSeed,
}
