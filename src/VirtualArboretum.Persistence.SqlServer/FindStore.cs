using System.Data;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>Looks around in the gardener's region and takes seeds home (docs/spec/phase-4.md, M4 to M10). Sowing them is in <see cref="PlantStore"/>.</summary>
public sealed class FindStore
{
    /// <summary>How many a gardener can take in a week (M7). Those not taken don't add up.</summary>
    public const int PerWeek = 3;

    private readonly string _connectionString;
    private readonly PlantWorld _world;
    private readonly IReadOnlyList<WildPopulations> _populations;
    private readonly OpenRegions _regions;
    private readonly TimeProvider _clock;
    private readonly PlaceStore _places;
    private readonly PlantStore _plants;
    private IReadOnlyDictionary<string, (string Name, Genome Genome)>? _founders; // never change once loaded

    /// <param name="connectionString">The project's database.</param>
    /// <param name="world">What reads genes.</param>
    /// <param name="populations">Every version of what grows wild.</param>
    /// <param name="regions">Every open region.</param>
    /// <param name="clock">World time.</param>
    /// <param name="plants">Brings a region's living park up to date, whose children grow in the wild too.</param>
    public FindStore(
        string connectionString, PlantWorld world, IReadOnlyList<WildPopulations> populations, OpenRegions regions, TimeProvider clock, PlantStore plants)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(populations);
        ArgumentNullException.ThrowIfNull(regions);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(plants);
        (_connectionString, _world, _populations, _regions, _clock, _places, _plants) =
            (connectionString, world, populations, regions, clock, new PlaceStore(connectionString), plants);
    }

    /// <summary>Stops a host whose wild populations don't fit the database.</summary>
    /// <exception cref="InvalidOperationException">There is no table for finds, or a founder that grows wild isn't loaded.</exception>
    public async Task CheckDatabaseAsync(CancellationToken cancellationToken = default)
    {
        if ((await Work.ReadAsync(_connectionString, "SELECT IIF(OBJECT_ID('dbo.wild_find') IS NULL OR OBJECT_ID('dbo.zone_cross') IS NULL, NULL, 1);", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database has no table for finds or for the names in living parks. Has every migration been applied?");
        }

        var missing = _populations.SelectMany(version => version.Kinds).Select(kind => kind.Founder).Except((await ReadFoundersAsync(cancellationToken)).Keys).ToList();
        if (missing.Count > 0)
        {
            throw new InvalidOperationException($"The database lacks founders that grow wild: {string.Join(", ", missing)}. Has the migration runner loaded them?");
        }
    }

    /// <summary>What grows wild around the gardener this week. Null without a place, or while their region isn't open.</summary>
    public async Task<WildWeek?> LookAroundAsync(long gardenerId, CancellationToken cancellationToken = default)
    {
        if (await FindRegionAsync(gardenerId, cancellationToken) is not { } region)
        {
            return null;
        }

        var week = region.WeekAt(_clock.GetUtcNow());
        var founders = await ReadFoundersAsync(cancellationToken);
        var children = await ReadChildrenAsync(region, week, cancellationToken);
        var fromParks = (await Work.ReadAsync(
            _connectionString, $"SELECT {FromParks};", reader => reader.GetInt32(0), cancellationToken, ("@gardener_id", gardenerId), ("@week_from", region.StartOf(week))))[0];
        var taken = await Work.ReadAsync(
            _connectionString,
            "SELECT region_code, plant_number FROM dbo.wild_find WITH (FORCESEEK) WHERE gardener_id = @gardener_id AND week_start = DATEADD(DAY, @week, CAST('00010101' AS date));",
            reader => (Region: reader.GetString(0), Number: (int)reader.GetInt16(1)),
            cancellationToken,
            ("@gardener_id", gardenerId),
            ("@week", (long)week.DayNumber));
        return new WildWeek(
            region, week, Math.Max(0, PerWeek - taken.Count - fromParks),
            [.. Flora(founders).List(region, week, children).Select(plant =>
            {
                var (looks, dna) = plant.Show();
                return new SeenWild(
                    plant.Number, plant.Park, plant.Founder is { } founder ? new KindName(founder, founders[founder].Name) : null, plant.Child?.CrossName, plant.State, looks, dna,
                    taken.Any(find => find.Region == region.Region.Code && find.Number == plant.Number), plant.Child is not null, plant.BroughtFrom?.Name);
            })]);
    }

    /// <summary>Takes one seed of a wild plant home (M7). Taking it again changes nothing.</summary>
    /// <param name="gardenerId">Who takes it.</param>
    /// <param name="week">The Monday of the week that the gardener was looking at.</param>
    /// <param name="number">Which plant.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<FindingOutcome> TakeAsync(long gardenerId, DateOnly week, int number, CancellationToken cancellationToken = default)
    {
        var now = _clock.GetUtcNow();
        if (await FindRegionAsync(gardenerId, cancellationToken) is not { } region)
        {
            return FindingOutcome.NoOpenRegion;
        }

        if (region.WeekAt(now) != week)
        {
            return FindingOutcome.WeekIsOver;
        }

        var flora = Flora(await ReadFoundersAsync(cancellationToken));
        if (flora.List(region, week, await ReadChildrenAsync(region, week, cancellationToken)).FirstOrDefault(wild => wild.Number == number) is not { } plant)
        {
            return FindingOutcome.NoSuchPlant;
        }

        var genome = flora.SeedFor(plant, gardenerId);
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);

        // Two taps at once come one after the other, so that nobody gets a fourth.
        await using (var gardener = work.Command("SELECT gardener_id FROM dbo.gardener WITH (UPDLOCK, ROWLOCK) WHERE gardener_id = @gardener_id;"))
        {
            gardener.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
            await gardener.ExecuteScalarAsync(cancellationToken);
        }

        long? cross = plant.Child?.Cross is { } theirs ? await Crosses.GiveAsync(work, theirs, gardenerId, cancellationToken) : null;
        await using var insert = work.Command($"""
            DECLARE @taken int, @has_this int;
            SELECT @taken = COUNT(*), @has_this = ISNULL(SUM(IIF(region_code = @region_code AND plant_number = @plant_number, 1, 0)), 0)
            FROM dbo.wild_find WITH (FORCESEEK)
            WHERE gardener_id = @gardener_id AND week_start = @week;

            IF @has_this > 0
                SELECT 'taken';
            ELSE IF @taken + {FromParks} >= @most
                SELECT 'none_left';
            ELSE
            BEGIN
                INSERT dbo.genome (hash, format_version, sequence, catalogue_version)
                SELECT @hash, @format_version, @sequence, @catalogue_version
                WHERE NOT EXISTS (SELECT 1 FROM dbo.genome WITH (UPDLOCK, HOLDLOCK) WHERE hash = @hash);

                INSERT dbo.wild_find (gardener_id, week_start, region_code, region_name, plant_number, park_id, park_name, kind_code, bred_cross_id, genome_id, found_at,
                                      brought_from)
                SELECT @gardener_id, @week, @region_code, @region_name, @plant_number, @park_id, @park_name, @kind_code, @cross, genome_id, @now, @brought_from
                FROM dbo.genome
                WHERE hash = @hash;
                SELECT 'taken';
            END;
            """);
        insert.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        insert.Parameters.Add("@week", SqlDbType.Date).Value = week;
        insert.Parameters.Add("@most", SqlDbType.Int).Value = PerWeek;
        Work.AddTime(insert, "@week_from", region.StartOf(week));
        insert.Parameters.Add("@region_code", SqlDbType.Char, 15).Value = region.Region.Code;
        insert.Parameters.Add("@region_name", SqlDbType.NVarChar, 100).Value = region.Name;
        insert.Parameters.Add("@plant_number", SqlDbType.SmallInt).Value = (short)number;
        insert.Parameters.Add("@park_id", SqlDbType.VarChar, 32).Value = (object?)plant.Park?.Id ?? DBNull.Value;
        insert.Parameters.Add("@park_name", SqlDbType.NVarChar, 200).Value = (object?)plant.Park?.Name ?? DBNull.Value;
        insert.Parameters.Add("@kind_code", SqlDbType.VarChar, 32).Value = (object?)plant.Founder ?? DBNull.Value;
        insert.Parameters.Add("@cross", SqlDbType.BigInt).Value = (object?)cross ?? DBNull.Value;
        insert.Parameters.Add("@brought_from", SqlDbType.NVarChar, 100).Value = (object?)plant.BroughtFrom?.Name ?? DBNull.Value;
        insert.Parameters.Add("@hash", SqlDbType.Binary, 32).Value = genome.Hash.ToArray();
        insert.Parameters.Add("@format_version", SqlDbType.SmallInt).Value = (short)Genome.FormatVersion;
        insert.Parameters.Add("@sequence", SqlDbType.NVarChar, -1).Value = genome.CanonicalText;
        insert.Parameters.Add("@catalogue_version", SqlDbType.Int).Value = genome.Catalogue.Version;
        Work.AddTime(insert, "@now", now);
        var outcome = (string)(await insert.ExecuteScalarAsync(cancellationToken))!;
        await work.CommitAsync(cancellationToken);
        return outcome == "taken" ? FindingOutcome.Taken : FindingOutcome.NoneLeft;
    }

    /// <summary>The finds in the drawer, the newest first. What they will become isn't told (X3).</summary>
    public Task<List<WildFind>> ListInDrawerAsync(long gardenerId, CancellationToken cancellationToken = default) => Work.ReadAsync(
        _connectionString,
        """
        SELECT w.public_id, f.code, f.name, x.name, w.region_name, w.park_name, w.found_at, w.brought_from
        FROM dbo.wild_find AS w WITH (FORCESEEK)
        LEFT JOIN dbo.founder AS f ON f.code = w.kind_code
        LEFT JOIN dbo.bred_cross AS x WITH (FORCESEEK) ON x.bred_cross_id = w.bred_cross_id
        WHERE w.gardener_id = @gardener_id AND w.gone_at IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.plant AS p WITH (FORCESEEK) WHERE p.wild_find_id = w.wild_find_id)
        ORDER BY w.found_at DESC, w.wild_find_id DESC;
        """,
        reader => new WildFind(
            reader.GetGuid(0), reader.IsDBNull(1) ? null : new KindName(reader.GetString(1), reader.GetString(2)), Work.TextOrNull(reader, 3),
            new FoundAt(reader.GetString(4), Work.TextOrNull(reader, 5), reader.GetDateTimeOffset(6), Work.TextOrNull(reader, 7))),
        cancellationToken,
        ("@gardener_id", gardenerId));

    /// <summary>What works out how the wild looks.</summary>
    internal async Task<WildFlora> ReadFloraAsync(CancellationToken cancellationToken) => Flora(await ReadFoundersAsync(cancellationToken));

    /// <summary>What a kind is called.</summary>
    internal async Task<KindName> NameKindAsync(string founder, CancellationToken cancellationToken) =>
        new(founder, (await ReadFoundersAsync(cancellationToken))[founder].Name);

    /// <summary>The gardener's region. Null without a place, or while it isn't open.</summary>
    internal async Task<RegionParks?> FindRegionAsync(long gardenerId, CancellationToken cancellationToken) =>
        await _places.FindAsync(gardenerId, cancellationToken) is { } place ? _regions.Find(Region.Of(place.Hexagon)) : null;

    /// <summary>Seeds from living parks count too (ADR 0050, 5A). How many since <c>@week_from</c> by <c>@gardener_id</c>.</summary>
    private const string FromParks = """
        (SELECT COUNT(*) FROM dbo.seed_gift AS g WITH (FORCESEEK) JOIN dbo.park AS k WITH (FORCESEEK) ON k.gardener_id = g.giver_id
         WHERE g.gardener_id = @gardener_id AND g.given_at >= @week_from)
        """;

    /// <summary>How many seeds a gardener can still take this week, in the wild or in their region's living park.</summary>
    public async Task<int> CountFindsLeftAsync(long gardenerId, RegionParks region, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(region);
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        return await CountFindsLeftAsync(work, gardenerId, region, _clock.GetUtcNow(), cancellationToken);
    }

    /// <summary>How many seeds a gardener can still take this week, in the wild or in the park. They have to be locked.</summary>
    internal static async Task<int> CountFindsLeftAsync(Work work, long gardenerId, RegionParks region, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var week = region.WeekAt(now);
        await using var count = work.Command($"""
            SELECT (SELECT COUNT(*) FROM dbo.wild_find WITH (FORCESEEK) WHERE gardener_id = @gardener_id AND week_start = @week) + {FromParks};
            """);
        count.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        count.Parameters.Add("@week", SqlDbType.Date).Value = week;
        Work.AddTime(count, "@week_from", region.StartOf(week));
        return Math.Max(0, PerWeek - (int)(await count.ExecuteScalarAsync(cancellationToken))!);
    }

    private async Task<IReadOnlyList<WildChild>> ReadChildrenAsync(RegionParks region, DateOnly week, CancellationToken cancellationToken)
    {
        await _plants.ReadyParkAsync(region, cancellationToken);
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        return await WildChildren.ReadAsync(work, _world, region.Region.Code, week, cancellationToken);
    }

    private WildFlora Flora(IReadOnlyDictionary<string, (string Name, Genome Genome)> founders) =>
        new(_world, new WildWorld(_populations, _regions), founders.ToDictionary(founder => founder.Key, founder => founder.Value.Genome));

    private async Task<IReadOnlyDictionary<string, (string Name, Genome Genome)>> ReadFoundersAsync(CancellationToken cancellationToken) =>
        _founders ??= (await Work.ReadAsync(
            _connectionString,
            "SELECT f.code, f.name, g.sequence, g.catalogue_version FROM dbo.founder AS f JOIN dbo.genome AS g ON g.genome_id = f.genome_id;",
            reader => (Code: reader.GetString(0), Name: reader.GetString(1), Genome: Genome.Parse(reader.GetString(2), _world.GetCatalogue(reader.GetInt32(3)))),
            cancellationToken)).ToDictionary(row => row.Code, row => (row.Name, row.Genome));
}

/// <summary>What grows wild in a region in a week.</summary>
/// <param name="Region">Where.</param>
/// <param name="Week">The Monday on which the week began.</param>
/// <param name="FindsLeft">How many seeds the gardener can still take this week.</param>
/// <param name="Plants">All of them.</param>
public sealed record WildWeek(RegionParks Region, DateOnly Week, int FindsLeft, IReadOnlyList<SeenWild> Plants);

/// <summary>A wild plant as it can be seen.</summary>
/// <param name="Number">Which of the week's, from 1.</param>
/// <param name="Park">Where it grows, or null for the open country.</param>
/// <param name="Kind">What kind it is, or null for a cross from the region's living park.</param>
/// <param name="Cross">What the cross is called, or null.</param>
/// <param name="State">What it is doing.</param>
/// <param name="Looks">How it looks.</param>
/// <param name="Dna">The same in the plant language.</param>
/// <param name="IsTaken">Whether the gardener has a seed of it.</param>
/// <param name="IsFromPark">Whether its own seed came from the region's living park (ADR 0051, J5).</param>
/// <param name="BroughtFrom">The region from which a bird brought its seed (ADR 0052), or null.</param>
public sealed record SeenWild(
    int Number, Park? Park, KindName? Kind, string? Cross, GrownState State, PlantLooks Looks, PlantDna Dna, bool IsTaken, bool IsFromPark, string? BroughtFrom = null);

/// <summary>A seed from the wild in the drawer.</summary>
/// <param name="Id">Names it outside the database.</param>
/// <param name="Kind">The kind of the plant that it was taken from, or null if that was a cross.</param>
/// <param name="Cross">What the cross is called, or null.</param>
/// <param name="Found">Where and when.</param>
public sealed record WildFind(Guid Id, KindName? Kind, string? Cross, FoundAt Found);

/// <summary>Where and when a seed was found.</summary>
/// <param name="Region">What the region was called.</param>
/// <param name="Park">What the park was called, or null for the open country.</param>
/// <param name="At">When.</param>
/// <param name="BroughtFrom">What the region was called from which a bird had brought that plant's own seed (ADR 0052), or null.</param>
public sealed record FoundAt(string Region, string? Park, DateTimeOffset At, string? BroughtFrom = null);

/// <summary>Whether a find was taken, and why not.</summary>
public enum FindingOutcome
{
    /// <summary>It is in the drawer, or was taken before.</summary>
    Taken,

    /// <summary>The gardener has taken this week's three.</summary>
    NoneLeft,

    /// <summary>A new week has begun, with other plants.</summary>
    WeekIsOver,

    /// <summary>No such plant grows there this week.</summary>
    NoSuchPlant,

    /// <summary>The gardener has no place, or their region isn't open.</summary>
    NoOpenRegion,
}
