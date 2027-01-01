using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>What the gardener guesses about a plant before its first buds (ADR 0028).</summary>
public sealed class GuessStore
{
    /// <summary>The largest height or number of days that can be guessed.</summary>
    public const int LargestNumber = 999;

    private const int EarlierPlantsShown = 5;

    private static readonly (GuessKind Kind, string Code)[] Codes =
    [
        (GuessKind.FirstFlower, "first_flower"),
        (GuessKind.GreatestHeight, "greatest_height"),
        (GuessKind.DaysLived, "days_lived"),
        (GuessKind.FlowerColour, "flower_colour"),
    ];

    private static readonly (FlowerColour Colour, string Code)[] Colours =
        [.. Enum.GetValues<FlowerColour>().Select(colour => (colour, JsonNamingPolicy.SnakeCaseLower.ConvertName(colour.ToString())))];

    private readonly string _connectionString;
    private readonly PlantStore _plants;
    private readonly PlantWorld _world;
    private readonly TimeProvider _clock;

    /// <param name="connectionString">The project's database.</param>
    /// <param name="plants">Brings a plant up to now, and works out how earlier ones lived.</param>
    /// <param name="world">Describes the seed a plant came from.</param>
    /// <param name="clock">World time.</param>
    public GuessStore(string connectionString, PlantStore plants, PlantWorld world, TimeProvider clock)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentNullException.ThrowIfNull(plants);
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(clock);
        (_connectionString, _plants, _world, _clock) = (connectionString, plants, world, clock);
    }

    /// <summary>Every kind's code, for comparing with <c>guess_kind</c>.</summary>
    internal static IEnumerable<string> KindCodes => Codes.Select(entry => entry.Code);

    /// <summary>The same for <c>flower_colour</c>.</summary>
    internal static IEnumerable<string> ColourCodes => Colours.Select(entry => entry.Code);

    /// <summary>The guesses about one of the gardener's plants.</summary>
    public Task<List<PlantGuess>> ListAsync(long gardenerId, Guid plantId, CancellationToken cancellationToken = default) => Work.ReadAsync(
        _connectionString,
        """
        SELECT g.kind_code, g.guessed_date, g.guessed_number, g.guessed_colour
        FROM dbo.plant_guess AS g
        JOIN dbo.plant AS p ON p.plant_id = g.plant_id
        JOIN dbo.guess_kind AS k ON k.code = g.kind_code
        WHERE p.gardener_id = @gardener_id AND p.public_id = @plant_id
        ORDER BY k.sort_order;
        """,
        reader => new PlantGuess(
            Codes.First(entry => entry.Code == reader.GetString(0)).Kind,
            reader.IsDBNull(1) ? null : reader.GetFieldValue<DateOnly>(1),
            reader.IsDBNull(2) ? null : reader.GetInt16(2),
            Work.TextOrNull(reader, 3) is { } colour ? Colours.Single(entry => entry.Code == colour).Colour : null),
        cancellationToken,
        ("@gardener_id", gardenerId),
        ("@plant_id", plantId));

    /// <summary>
    /// What can be guessed about a plant. One from the shelf had its colour on the packet, so that is asked only about a bred one (F22), and
    /// nobody would wait for the days of one that lives for years (ADR 0037, S9). Empty if the gardener has no such plant.
    /// </summary>
    public async Task<IReadOnlyList<GuessKind>> ListQuestionsAsync(long gardenerId, Guid plantId, CancellationToken cancellationToken = default) =>
        await FindSeedAsync(gardenerId, plantId, cancellationToken) is { } seed
            ? [.. Enum.GetValues<GuessKind>().Where(kind => kind switch
                {
                    GuessKind.FlowerColour => seed.IsBred,
                    GuessKind.DaysLived => !_world.LivesForYears(seed.Genome),
                    _ => true,
                })]
            : [];

    /// <summary>
    /// Keeps a guess for good. The plant is caught up first, so that buds nobody has seen yet close the question too.
    /// </summary>
    /// <param name="gardenerId">Whose plant it is.</param>
    /// <param name="plantId">The plant.</param>
    /// <param name="guess">A date for the first flower, and a number for anything else.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<GuessOutcome> GuessAsync(long gardenerId, Guid plantId, PlantGuess guess, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(guess);
        await _plants.CatchUpAsync(plantId, cancellationToken);
        if (await ListQuestionsAsync(gardenerId, plantId, cancellationToken) is { Count: > 0 } questions && !questions.Contains(guess.Kind))
        {
            return GuessOutcome.NotAsked;
        }

        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using var command = work.Command($"""
            DECLARE @plant bigint, @is_open bit;

            SELECT @plant = p.plant_id,
                   @is_open = IIF(p.is_alive = 1 AND p.place_code IS NOT NULL AND NOT EXISTS (
                       SELECT 1 FROM dbo.plant_event AS e WITH (FORCESEEK)
                       WHERE e.plant_id = p.plant_id AND e.kind = '{PlantEventKinds.Milestone}' AND JSON_VALUE(e.detail, '$.code') = 'buds_forming'), 1, 0)
            FROM dbo.plant AS p WITH (UPDLOCK)
            WHERE p.gardener_id = @gardener_id AND p.public_id = @plant_id;

            IF @plant IS NULL
                SELECT 'no_plant';
            ELSE IF EXISTS (SELECT 1 FROM dbo.plant_guess WHERE plant_id = @plant AND kind_code = @kind)
                SELECT IIF(EXISTS (
                    SELECT guessed_date, guessed_number, guessed_colour FROM dbo.plant_guess WHERE plant_id = @plant AND kind_code = @kind
                    INTERSECT SELECT @date, @number, @colour), 'kept', 'guessed_before');
            ELSE IF @is_open = 0
                SELECT 'too_late';
            ELSE
                INSERT dbo.plant_guess (plant_id, kind_code, guessed_date, guessed_number, guessed_colour, guessed_at)
                OUTPUT 'kept'
                VALUES (@plant, @kind, @date, @number, @colour, @now);
            """);
        command.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        command.Parameters.Add("@plant_id", SqlDbType.UniqueIdentifier).Value = plantId;
        command.Parameters.Add("@kind", SqlDbType.VarChar, 32).Value = Codes.First(entry => entry.Kind == guess.Kind).Code;
        command.Parameters.Add("@date", SqlDbType.Date).Value = (object?)guess.Date ?? DBNull.Value;
        command.Parameters.Add("@number", SqlDbType.SmallInt).Value = (object?)guess.Number ?? DBNull.Value;
        command.Parameters.Add("@colour", SqlDbType.VarChar, 32).Value =
            guess.Colour is { } colour ? Colours.Single(entry => entry.Colour == colour).Code : DBNull.Value;
        Work.AddTime(command, "@now", _clock.GetUtcNow());
        var outcome = (string)(await command.ExecuteScalarAsync(cancellationToken))!;
        await work.CommitAsync(cancellationToken);
        return outcome switch
        {
            "kept" => GuessOutcome.Kept,
            "guessed_before" => GuessOutcome.GuessedBefore,
            "too_late" => GuessOutcome.TooLate,
            _ => GuessOutcome.NoSuchPlant,
        };
    }

    /// <summary>
    /// What helps with a guess: what the seed packet said, and how the gardener's own earlier plants did (P14). Null if
    /// the gardener has no such plant. A bred seed has no packet, so nothing is told of its genes (docs/spec/phase-3.md, F21).
    /// </summary>
    public async Task<GuessHelp?> ReadHelpAsync(long gardenerId, Guid plantId, CancellationToken cancellationToken = default)
    {
        if (await FindSeedAsync(gardenerId, plantId, cancellationToken) is not { } seed)
        {
            return null;
        }

        var packet = seed.IsBred ? null : _world.DescribeSeed(seed.Genome);

        var lives = await Work.ReadAsync(
            _connectionString,
            $"""
            SELECT TOP ({EarlierPlantsShown}) p.public_id, p.name, p.planted_at, died.occurred_at, flowered.occurred_at
            FROM dbo.plant AS p
            JOIN dbo.plant AS this ON this.gardener_id = p.gardener_id AND this.plant_id > p.plant_id
            JOIN dbo.plant_event AS died WITH (FORCESEEK) ON died.plant_id = p.plant_id AND died.kind = '{PlantEventKinds.Died}'
            OUTER APPLY (
                SELECT MIN(e.occurred_at) AS occurred_at FROM dbo.plant_event AS e WITH (FORCESEEK)
                WHERE e.plant_id = p.plant_id AND e.kind = '{PlantEventKinds.StageChanged}'
                  AND JSON_VALUE(e.detail, '$.to') = '{LifeStageCodes.ToCode(LifeStage.Flowering)}') AS flowered
            WHERE this.gardener_id = @gardener_id AND this.public_id = @plant_id
            ORDER BY p.plant_id DESC;
            """,
            reader => (Id: reader.GetGuid(0), Life: new EarlierLife(
                Work.TextOrNull(reader, 1), reader.GetDateTimeOffset(2), reader.GetDateTimeOffset(3), reader.IsDBNull(4) ? null : reader.GetDateTimeOffset(4), 0)),
            cancellationToken,
            ("@gardener_id", gardenerId),
            ("@plant_id", plantId));

        var earlier = new List<EarlierLife>();
        foreach (var (id, life) in lives)
        {
            var replay = await _plants.ReplayAsync(id, cancellationToken) ?? throw new InvalidOperationException("The plant has gone.");
            earlier.Add(life with { GreatestHeightCm = replay.Moments.Max(moment => moment.Looks.HeightCm) });
        }

        return new GuessHelp(packet?.GrowsToCm, packet?.LifeDays, earlier);
    }

    private async Task<(bool IsBred, Genome Genome)?> FindSeedAsync(long gardenerId, Guid plantId, CancellationToken cancellationToken)
    {
        var seeds = await Work.ReadAsync(
            _connectionString,
            """
            SELECT g.sequence, g.catalogue_version, CAST(IIF(p.pollination_id IS NULL AND p.wild_find_id IS NULL
                AND NOT EXISTS (SELECT 1 FROM dbo.seed_gift AS t WHERE t.seed_gift_id = p.seed_gift_id AND t.source_code <> 'shelf'), 0, 1) AS bigint)
            FROM dbo.plant AS p JOIN dbo.genome AS g ON g.genome_id = p.genome_id
            WHERE p.gardener_id = @gardener_id AND p.public_id = @plant_id;
            """,
            reader => (IsBred: reader.GetInt64(2) > 0, Genome: Genome.Parse(reader.GetString(0), _world.GetCatalogue(reader.GetInt32(1)))),
            cancellationToken,
            ("@gardener_id", gardenerId),
            ("@plant_id", plantId));
        return seeds.Count == 0 ? null : seeds[0];
    }
}

/// <summary>What can be guessed about a plant.</summary>
public enum GuessKind
{
    /// <summary>The day its first flower opens.</summary>
    FirstFlower,

    /// <summary>How tall it gets, in centimetres.</summary>
    GreatestHeight,

    /// <summary>How many whole days it lives. Not for one that lives for years.</summary>
    DaysLived,

    /// <summary>The colour of its flowers. Only for a plant that was bred (docs/spec/phase-3.md, F22).</summary>
    FlowerColour,
}

/// <summary>What came of a guess.</summary>
public enum GuessOutcome
{
    /// <summary>It is kept, now or since the same guess was sent before.</summary>
    Kept,

    /// <summary>The question already has another answer, which stays.</summary>
    GuessedBefore,

    /// <summary>The first buds have formed, or the plant has died or was taken out.</summary>
    TooLate,

    /// <summary>The colour of a plant from the seed shelf, which its packet shows, or the days of one that lives for years (ADR 0037, S9).</summary>
    NotAsked,

    /// <summary>The gardener has no such plant.</summary>
    NoSuchPlant,
}

/// <summary>One guess.</summary>
/// <param name="Kind">What was guessed.</param>
/// <param name="Date">The day of the first flower in the gardener's own calendar, or null for another kind.</param>
/// <param name="Number">Centimetres or days, or null for another kind.</param>
/// <param name="Colour">The colour, or null for another kind.</param>
public sealed record PlantGuess(GuessKind Kind, DateOnly? Date = null, int? Number = null, FlowerColour? Colour = null);

/// <summary>What helps with a guess.</summary>
/// <param name="GrowsToCm">How tall the seed packet said it can get, or null for a bred seed.</param>
/// <param name="LifeDays">The number of days on the seed packet, or null for a bred seed.</param>
/// <param name="Earlier">The gardener's last few plants before this one, newest first.</param>
public sealed record GuessHelp(HeightRange? GrowsToCm, double? LifeDays, IReadOnlyList<EarlierLife> Earlier);

/// <summary>How an earlier plant did.</summary>
/// <param name="Name">What the gardener called it, or null.</param>
/// <param name="PlantedAt">When its life started.</param>
/// <param name="DiedAt">When it died.</param>
/// <param name="FirstFlowerAt">When its first flower opened, or null if it never flowered.</param>
/// <param name="GreatestHeightCm">How tall it got.</param>
public sealed record EarlierLife(string? Name, DateTimeOffset PlantedAt, DateTimeOffset DiedAt, DateTimeOffset? FirstFlowerAt, double GreatestHeightCm);
