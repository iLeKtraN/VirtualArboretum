using System.Data;
using Microsoft.Data.SqlClient;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.State;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>Who a plant descends from and what came of it, and the lines that have come true (docs/spec/phase-3.md, F25 to F28).</summary>
/// <remarks>
/// Only what was seen of the plants counts: the genes are looked at for the traits that have shown, never for the others (C7). A plant that
/// insects brought the pollen for keeps its other parent to itself until its cross is identified (ADR 0036, B19), on both sides.
/// </remarks>
public sealed class Families
{
    /// <summary>How far a family tree goes each way.</summary>
    private const int Generations = 3;

    /// <summary>How many plants each of the two generations of a line needs (F26).</summary>
    public const int Enough = 5;

    private readonly string _connectionString;
    private readonly GardenStore _garden;
    private readonly Herbarium _herbarium;
    private readonly PlantWorld _world;
    private readonly TimeProvider _clock;

    /// <param name="connectionString">The project's database.</param>
    /// <param name="garden">Whose plants there were.</param>
    /// <param name="herbarium">How they looked in flower.</param>
    /// <param name="world">What reads their genes.</param>
    /// <param name="clock">World time.</param>
    public Families(string connectionString, GardenStore garden, Herbarium herbarium, PlantWorld world, TimeProvider clock)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentNullException.ThrowIfNull(garden);
        ArgumentNullException.ThrowIfNull(herbarium);
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(clock);
        (_connectionString, _garden, _herbarium, _world, _clock) = (connectionString, garden, herbarium, world, clock);
    }

    /// <summary>A plant's family and its line. Null if the gardener has no such plant.</summary>
    public async Task<Family?> ReadAsync(long gardenerId, Guid plantId, CancellationToken cancellationToken = default)
    {
        var members = await ReadMembersAsync(gardenerId, cancellationToken);
        if (members.Values.FirstOrDefault(member => member.PublicId == plantId) is not { } self)
        {
            return null;
        }

        var tree = FindTree(members, self);
        var summaries = (await _garden.ListAllAsync(gardenerId, cancellationToken)).ToDictionary(plant => plant.PublicId);
        var relatives = new List<Relative>();
        foreach (var member in tree)
        {
            var summary = summaries[member.PublicId];
            var (flowering, traits) = await _herbarium.ReadInFlowerAsync(summary, cancellationToken);
            relatives.Add(new Relative(summary, member.Pollen is null ? null : new Parents(
                LabelOf(member.Pollen.Bearer)!, member.Pollen.IsGiverHidden ? null : LabelOf(member.Pollen.Giver), member.Pollen.IsGiverHidden, member.Pollen.Outside), flowering, traits));
        }

        var line = summaries[plantId].Kind.Variety is null ? FindLine(members, self) : null;
        return new Family(relatives, line is null ? null : await DescribeAsync(gardenerId, summaries[plantId].Kind, line, cancellationToken));

        PlantLabel? LabelOf(long plant) => members.TryGetValue(plant, out var member) && summaries[member.PublicId] is var summary
            ? new PlantLabel(summary.PublicId, summary.Name ?? summary.Kind.Name)
            : null;
    }

    /// <summary>Names the line of a plant, if it has come true and looks like nothing else (F26). All its plants then carry the name.</summary>
    public async Task<VarietyOutcome> NameLineAsync(long gardenerId, Guid plantId, string name, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var outcome = await TryNameLineAsync(gardenerId, plantId, name, cancellationToken);

        // The same request may have come twice at once, and the other one named it meanwhile.
        return outcome is VarietyOutcome.NotReady or VarietyOutcome.NameIsTaken
            && (await _garden.FindPlantAsync(gardenerId, plantId, cancellationToken))?.Kind.Variety?.Name == name
            ? VarietyOutcome.Named
            : outcome;
    }

    private async Task<VarietyOutcome> TryNameLineAsync(long gardenerId, Guid plantId, string name, CancellationToken cancellationToken)
    {
        var members = await ReadMembersAsync(gardenerId, cancellationToken);
        if (members.Values.FirstOrDefault(member => member.PublicId == plantId) is not { } self)
        {
            return VarietyOutcome.NoSuchPlant;
        }

        var kind = (await _garden.FindPlantAsync(gardenerId, plantId, cancellationToken))!.Kind;
        if (kind.Variety is not null)
        {
            // The first answer got lost, or it was named somewhere else.
            return kind.Variety.Name == name ? VarietyOutcome.Named : VarietyOutcome.NotReady;
        }

        if (FindLine(members, self) is not { Looks: { } looks } line || (await DescribeAsync(gardenerId, kind, line, cancellationToken)).State != LineState.Ready)
        {
            return VarietyOutcome.NotReady;
        }

        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await LockAsync(work, gardenerId, cancellationToken);
        if (await IsTakenAsync(work, gardenerId, name, except: null, cancellationToken))
        {
            return VarietyOutcome.NameIsTaken;
        }

        await using var insert = work.Command("""
            INSERT dbo.variety (gardener_id, name, looks, named_at)
            SELECT @gardener_id, @name, @looks, @now
            WHERE NOT EXISTS (SELECT 1 FROM dbo.variety WHERE gardener_id = @gardener_id AND looks = @looks);

            SELECT IIF(@@ROWCOUNT = 1, CAST(SCOPE_IDENTITY() AS bigint), NULL);
            """);
        insert.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        insert.Parameters.Add("@name", SqlDbType.NVarChar, 40).Value = name;
        insert.Parameters.Add("@looks", SqlDbType.VarChar, 400).Value = looks.Write();
        Work.AddTime(insert, "@now", _clock.GetUtcNow());
        if (await insert.ExecuteScalarAsync(cancellationToken) is not long variety)
        {
            return VarietyOutcome.NotReady;
        }

        foreach (var plant in FindCarriers(members, line, looks).Order())
        {
            await using var update = work.Command("UPDATE dbo.plant SET variety_id = @variety_id WHERE plant_id = @plant_id;");
            update.Parameters.Add("@variety_id", SqlDbType.BigInt).Value = variety;
            update.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plant;
            await update.ExecuteNonQueryAsync(cancellationToken);
        }

        await work.CommitAsync(cancellationToken);
        return VarietyOutcome.Named;
    }

    /// <summary>Gives a variety another name, at any time.</summary>
    public async Task<VarietyOutcome> RenameAsync(long gardenerId, Guid varietyId, string name, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await LockAsync(work, gardenerId, cancellationToken);
        if (await IsTakenAsync(work, gardenerId, name, varietyId, cancellationToken))
        {
            return VarietyOutcome.NameIsTaken;
        }

        await using var update = work.Command("""
            UPDATE dbo.variety SET name = @name WHERE public_id = @public_id AND gardener_id = @gardener_id AND origin_id IS NULL;
            SELECT @@ROWCOUNT, (SELECT COUNT(*) FROM dbo.variety WHERE public_id = @public_id AND gardener_id = @gardener_id);
            """);
        update.Parameters.Add("@name", SqlDbType.NVarChar, 40).Value = name;
        update.Parameters.Add("@public_id", SqlDbType.UniqueIdentifier).Value = varietyId;
        update.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        bool isRenamed, isThere;
        await using (var reader = await update.ExecuteReaderAsync(cancellationToken))
        {
            await reader.ReadAsync(cancellationToken);
            (isRenamed, isThere) = (reader.GetInt32(0) == 1, reader.GetInt32(1) == 1);
        }

        await work.CommitAsync(cancellationToken);
        return isRenamed ? VarietyOutcome.Named : isThere ? VarietyOutcome.CameWithAGift : VarietyOutcome.NoSuchVariety;
    }

    // The garden is locked, as when a seed is sown, so that no seedling misses its name.
    private static async Task LockAsync(Work work, long gardenerId, CancellationToken cancellationToken)
    {
        await using var garden = work.Command("SELECT gardener_id FROM dbo.gardener WITH (UPDLOCK, ROWLOCK) WHERE gardener_id = @gardener_id;");
        garden.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        await garden.ExecuteScalarAsync(cancellationToken);
    }

    private static async Task<bool> IsTakenAsync(Work work, long gardenerId, string name, Guid? except, CancellationToken cancellationToken)
    {
        await using var select = work.Command(
            "SELECT 1 FROM dbo.variety WHERE gardener_id = @gardener_id AND name = @name AND (@except IS NULL OR public_id <> @except);");
        select.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        select.Parameters.Add("@name", SqlDbType.NVarChar, 40).Value = name;
        select.Parameters.Add("@except", SqlDbType.UniqueIdentifier).Value = (object?)except ?? DBNull.Value;
        return await select.ExecuteScalarAsync(cancellationToken) is not null;
    }

    private static List<Member> FindTree(Dictionary<long, Member> members, Member self)
    {
        var childrenOf = members.Values
            .Where(member => member.Pollen is not null)
            .SelectMany(child => child.KnownParents.Distinct().Select(parent => (Parent: parent, Child: child)))
            .ToLookup(pair => pair.Parent, pair => pair.Child);
        var tree = new Dictionary<long, Member> { [self.PlantId] = self };
        Follow(member => member.KnownParents.Where(members.ContainsKey).Select(parent => members[parent]));
        Follow(member => childrenOf[member.PlantId]);
        return [.. tree.Values.OrderBy(member => member.PlantId)];

        void Follow(Func<Member, IEnumerable<Member>> next)
        {
            List<Member> generation = [self];
            for (var i = 0; i < Generations; i++)
            {
                generation = [.. generation.SelectMany(next).DistinctBy(member => member.PlantId)];
                generation.ForEach(member => tree.TryAdd(member.PlantId, member));
            }
        }
    }

    // A line starts from one plant with its own pollen, or from two. A plant can belong to several, and the furthest one counts.
    private static Line? FindLine(Dictionary<long, Member> members, Member self)
    {
        // Those with an unknown parent are left out, or a line would tell which of them have the same one.
        var bred = members.Values.Where(member => member.Pollen is { IsGiverKnown: true }).ToList();
        var starts = new List<Start>();
        if (self.Pollen is { IsGiverKnown: true } pollen)
        {
            starts.Add(pollen.Start);
            if (WithinLine(self) is { } earlier)
            {
                starts.Add(earlier);
            }
        }

        // It can also be the plant that a line started from.
        starts.AddRange(bred.Select(member => member.Pollen!.Start).Where(start => start.Has(self.PlantId)));
        return starts.Distinct()
            .Select(Follow)
            .Where(line => line.First.Count > 0)
            .MaxBy(line => (line.IsTrue, line.IsAlike, line.Second.Count, line.First.Count));

        // Both parents came from the same start, and neither flower was on a mutated branch.
        Start? WithinLine(Member member) =>
            member.Pollen is { IsFromBranch: false, IsGiverKnown: true } own
            && members.GetValueOrDefault(own.Bearer)?.Pollen is { IsGiverKnown: true } bearers
            && members.GetValueOrDefault(own.Giver)?.Pollen?.Start == bearers.Start ? bearers.Start : null;

        Line Follow(Start start)
        {
            var first = bred.Where(member => member.Pollen!.Start == start).ToList();
            var second = bred.Where(member => WithinLine(member) == start).ToList();
            return Line.Create(start, first, second);
        }
    }

    // The plants of the line, those it started from if they look the same, and all that was bred from them since and looks the same.
    private static HashSet<long> FindCarriers(Dictionary<long, Member> members, Line line, VarietyLooks looks)
    {
        var kind = line.First[0].Kind;
        var carriers = line.All
            .Concat(line.Start.Plants.Where(members.ContainsKey).Select(plant => members[plant]).Where(plant => plant.Kind == kind && plant.IsCounted))
            .Where(plant => looks.CanBe(plant.Phenotype, plant.Checkpoint))
            .Select(plant => plant.PlantId)
            .ToHashSet();

        // A plant is always younger than its parents.
        foreach (var plant in members.Values.OrderBy(member => member.PlantId))
        {
            if (plant.Pollen is { IsFromBranch: false, Outside: null } pollen && carriers.Contains(pollen.Bearer) && carriers.Contains(pollen.Giver)
                && looks.CanBe(plant.Phenotype, plant.Checkpoint))
            {
                carriers.Add(plant.PlantId);
            }
        }

        return carriers;
    }

    private async Task<LineProgress> DescribeAsync(long gardenerId, PlantKind kind, Line line, CancellationToken cancellationToken)
    {
        var (state, like) = (LineState.Growing, (string?)null);
        if (!line.IsAlike)
        {
            state = LineState.NotAlike;
        }
        else if (line is { IsTrue: true, Looks: { } looks })
        {
            var text = looks.Write();
            var known = await Work.ReadAsync(
                _connectionString,
                """
                SELECT f.name, g.sequence, g.catalogue_version, CAST(NULL AS varchar(400)) FROM dbo.founder AS f JOIN dbo.genome AS g ON g.genome_id = f.genome_id
                UNION ALL
                SELECT v.name, NULL, NULL, v.looks FROM dbo.variety AS v WHERE v.gardener_id = @gardener_id;
                """,
                reader => (Name: reader.GetString(0), Looks: Work.TextOrNull(reader, 3) ?? VarietyLooks.Create(
                    Character.Of(Phenotype.Express(Genome.Parse(reader.GetString(1), _world.GetCatalogue(reader.GetInt32(2))))), []).Write()),
                cancellationToken,
                ("@gardener_id", gardenerId));
            like = known.Where(other => other.Looks == text).Select(other => other.Name).FirstOrDefault();
            state = like is not null ? LineState.LooksLikeAnother : kind.Cross is { IsIdentified: false } ? LineState.NotIdentified : LineState.Ready;
        }

        return new LineProgress(state, line.First.Count, line.Second.Count, like, line.CountWaiting());
    }

    private async Task<Dictionary<long, Member>> ReadMembersAsync(long gardenerId, CancellationToken cancellationToken)
    {
        var members = await Work.ReadAsync(
            _connectionString,
            $"""
            SELECT p.plant_id, p.public_id, p.stage, p.is_alive, p.biological_age_s, p.state_as_of, p.state_format_version, CAST(p.state AS nvarchar(max)),
                   p.has_sport, p.rested_hours, g.sequence, g.catalogue_version,
                   (SELECT MIN(e.occurred_at) FROM dbo.plant_event AS e WITH (FORCESEEK)
                    WHERE e.plant_id = p.plant_id AND e.kind = '{PlantEventKinds.StageChanged}' AND JSON_VALUE(e.detail, '$.to') = 'flowering'),
                   COALESCE(w.kind_code, own.code, o.kind_code, t.kind_code), ISNULL(o.bred_cross_id, t.bred_cross_id), o.plant_id, o.pollen_plant_id,
                   IIF(o.branch_key IS NULL, 0, 1), IIF(o.pollen_branch_key IS NULL, 0, 1),
                   IIF((o.pollen_plant_id IS NULL OR o.plant_id <> o.pollen_plant_id) AND o.bred_cross_id IS NOT NULL AND c.identified_at IS NULL, 1, 0), x.kind_code, wild.name, x.region_name
            FROM dbo.plant AS p
            JOIN dbo.genome AS g ON g.genome_id = p.genome_id
            LEFT JOIN dbo.pollination AS o ON o.pollination_id = p.pollination_id
            LEFT JOIN dbo.bred_cross AS c ON c.bred_cross_id = o.bred_cross_id
            LEFT JOIN dbo.outside_pollen AS x WITH (FORCESEEK) ON x.pollination_id = o.pollination_id
            LEFT JOIN dbo.founder AS wild ON wild.code = x.kind_code
            LEFT JOIN dbo.wild_find AS w WITH (FORCESEEK) ON w.wild_find_id = p.wild_find_id
            LEFT JOIN dbo.seed_gift AS t WITH (FORCESEEK) ON t.seed_gift_id = p.seed_gift_id
            LEFT JOIN dbo.founder AS own ON p.pollination_id IS NULL AND own.genome_id = p.genome_id
            WHERE p.gardener_id = @gardener_id;
            """,
            Read,
            cancellationToken,
            ("@gardener_id", gardenerId));
        return members.ToDictionary(member => member.PlantId);

        Member Read(SqlDataReader reader) => new(
            reader.GetInt64(0),
            reader.GetGuid(1),
            new PlantCheckpoint
            {
                Stage = LifeStageCodes.FromCode(reader.GetString(2)),
                IsAlive = reader.GetBoolean(3),
                BiologicalAgeSeconds = checked((long)reader.GetDouble(4)),
                AsOf = reader.GetDateTimeOffset(5),
                State = PlantState.Read(reader.GetInt16(6), reader.GetString(7)),
                HasSport = reader.GetBoolean(8),
                RestedSteps = reader.GetInt32(9),
            },
            Genome.Parse(reader.GetString(10), _world.GetCatalogue(reader.GetInt32(11))),
            reader.IsDBNull(12) ? null : reader.GetDateTimeOffset(12),
            (Work.TextOrNull(reader, 13), reader.IsDBNull(14) ? null : reader.GetInt64(14)),
            reader.IsDBNull(15) ? null : new Pollen(
                reader.GetInt64(15), reader.IsDBNull(16) ? Nobody : reader.GetInt64(16), reader.GetInt32(17) == 1, reader.GetInt32(18) == 1, reader.GetInt32(19) == 1,
                reader.IsDBNull(20) ? null
                : reader.GetInt32(19) == 1 ? new OutsidePollen(null, null)
                : new OutsidePollen(new KindName(reader.GetString(20), reader.GetString(21)), reader.GetString(22))));
    }

    private const long Nobody = 0; // no plant's row

    /// <summary>Any plant the gardener ever had, as far as families go.</summary>
    /// <param name="Kind">The code of its founder, or its cross.</param>
    /// <param name="Pollen">Where its seed came from, or null for one from the shelf, the wild or somebody else: a gift starts a line of its own (ADR 0048, G7).</param>
    private sealed record Member(
        long PlantId, Guid PublicId, PlantCheckpoint Checkpoint, Genome Genome, DateTimeOffset? FlowersFrom, (string? Founder, long? Cross) Kind, Pollen? Pollen)
    {
        private Phenotype? _phenotype;

        public Phenotype Phenotype => _phenotype ??= Phenotype.Express(Genome);

        /// <summary>Whether it has been in flower for a day, so that all of it could be seen that shows by itself.</summary>
        public bool IsCounted => Checkpoint.AsOf >= FlowersFrom?.AddDays(1);

        /// <summary>Those that may be told of.</summary>
        public IEnumerable<long> KnownParents => Pollen is null ? [] : !Pollen.IsGiverKnown ? [Pollen.Bearer] : [Pollen.Bearer, Pollen.Giver];

        /// <summary>The hidden traits it has shown itself, not only on its branch.</summary>
        public IEnumerable<string> ShownTraits => Checkpoint.State.DiscoveredTraits.Where(Phenotype.HasTrait);
    }

    /// <summary>The pollination that a plant came from.</summary>
    private sealed record Pollen(long Bearer, long Giver, bool IsBearerBranch, bool IsGiverBranch, bool IsGiverHidden, OutsidePollen? Outside)
    {
        /// <summary>Whether its other parent is a plant of the garden that may be told of.</summary>
        public bool IsGiverKnown => !IsGiverHidden && Outside is null;

        public bool IsFromBranch => IsBearerBranch || IsGiverBranch;

        /// <summary>The same whichever of the two bore the seed.</summary>
        public Start Start => (Bearer, IsBearerBranch).CompareTo((Giver, IsGiverBranch)) <= 0
            ? new Start(Bearer, IsBearerBranch, Giver, IsGiverBranch)
            : new Start(Giver, IsGiverBranch, Bearer, IsBearerBranch);
    }

    /// <summary>The two flowers that a line started from.</summary>
    private sealed record Start(long One, bool IsOneBranch, long Other, bool IsOtherBranch)
    {
        /// <summary>Those whose own flowers it started from, not a mutated branch's.</summary>
        public IEnumerable<long> Plants
        {
            get
            {
                if (!IsOneBranch)
                {
                    yield return One;
                }

                if (!IsOtherBranch && Other != One)
                {
                    yield return Other;
                }
            }
        }

        public bool Has(long plant) => plant == One || plant == Other;
    }

    /// <summary>Two generations from one start. Only plants that were seen in flower are in <c>First</c> and <c>Second</c>.</summary>
    /// <param name="Looks">What they have in common, if they look alike.</param>
    private sealed record Line(Start Start, IReadOnlyList<Member> First, IReadOnlyList<Member> Second, IReadOnlyList<Member> All, VarietyLooks? Looks)
    {
        public bool IsAlike => Looks is not null;

        public bool IsTrue => IsAlike && First.Count >= Enough && Second.Count >= Enough;

        /// <summary>How many have shown each trait that waits for something, those that most have shown first.</summary>
        public IReadOnlyList<TraitCount> CountWaiting() =>
        [
            .. First.Concat(Second).SelectMany(plant => plant.ShownTraits.Distinct()).Where(trait => !Character.ShowsByItself(trait))
                .CountBy(trait => trait)
                .Select(trait => new TraitCount(trait.Key, trait.Value))
                .OrderByDescending(trait => trait.Plants).ThenBy(trait => trait.Trait, StringComparer.Ordinal),
        ];

        public static Line Create(Start start, List<Member> first, List<Member> second)
        {
            var (one, two) = (first.Where(plant => plant.IsCounted).ToList(), second.Where(plant => plant.IsCounted).ToList());

            // What shows by itself has to be the same on all. Of the rest, what enough plants in both generations have shown belongs to it.
            var looks = one.Concat(two)
                .Select(plant => VarietyLooks.Create(Character.Of(plant.Phenotype), plant.ShownTraits.Where(Character.ShowsByItself)))
                .DistinctBy(plant => plant.Write())
                .ToList();
            var others = one.SelectMany(plant => plant.ShownTraits).Distinct()
                .Where(trait => !Character.ShowsByItself(trait) && HasEnough(one, trait) && HasEnough(two, trait));
            return new Line(start, one, two, [.. first, .. second], looks.Count == 1
                ? looks[0] with { Traits = [.. looks[0].Traits.Concat(others).Order(StringComparer.Ordinal)] }
                : null);

            static bool HasEnough(List<Member> plants, string trait) => plants.Count(plant => plant.ShownTraits.Contains(trait)) >= Enough;
        }
    }
}

/// <summary>A plant with its ancestors and offspring.</summary>
/// <param name="Plants">All of them, the plant itself included, in the order they were planted.</param>
/// <param name="Line">How far its line is, or null if it has none or already carries a variety's name.</param>
public sealed record Family(IReadOnlyList<Relative> Plants, LineProgress? Line);

/// <summary>A plant in a family tree.</summary>
/// <param name="Plant">The plant.</param>
/// <param name="Parents">Where its seed came from, or null for one from the shelf.</param>
/// <param name="InFlower">The plant at its finest while in flower, or null if it hasn't flowered.</param>
/// <param name="Traits">Codes of the hidden traits seen on it.</param>
public sealed record Relative(PlantSummary Plant, Parents? Parents, PlantMoment? InFlower, IReadOnlyList<string> Traits);

/// <summary>A plant's parents.</summary>
/// <param name="Seed">The plant that bore the seed.</param>
/// <param name="Pollen">The plant that the pollen came from, which can be the same one.</param>
/// <param name="IsPollenUnknown">Whether that isn't known, because insects brought it and the cross isn't identified.</param>
/// <param name="Outside">Where it came from, if from outside the garden. Then <c>Pollen</c> is null.</param>
public sealed record Parents(PlantLabel Seed, PlantLabel? Pollen, bool IsPollenUnknown, OutsidePollen? Outside);

/// <summary>How far a line is on its way to being a variety (F26).</summary>
/// <param name="State">What is missing, if anything.</param>
/// <param name="First">How many plants of its first generation were seen in flower.</param>
/// <param name="Second">How many of the second.</param>
/// <param name="Like">The kind or variety that it looks like, if that is in the way.</param>
/// <param name="Waiting">Hidden traits that only show when something happens to a plant, and how many of both generations have shown each (ADR 0036, 6b).</param>
public sealed record LineProgress(LineState State, int First, int Second, string? Like, IReadOnlyList<TraitCount> Waiting);

/// <summary>How many plants have shown a hidden trait.</summary>
/// <param name="Trait">Its code.</param>
/// <param name="Plants">How many plants.</param>
public sealed record TraitCount(string Trait, int Plants);

/// <summary>Whether a line can be named, and why not.</summary>
public enum LineState
{
    /// <summary>All look alike so far, but there aren't enough of them.</summary>
    Growing,

    /// <summary>They don't all look alike.</summary>
    NotAlike,

    /// <summary>It came true, but looks like one of the kinds or another variety of the gardener.</summary>
    LooksLikeAnother,

    /// <summary>It came true, but its cross has to be identified first.</summary>
    NotIdentified,

    /// <summary>It can be named.</summary>
    Ready,
}

/// <summary>Whether a variety got its name, and why not.</summary>
public enum VarietyOutcome
{
    /// <summary>It has the name.</summary>
    Named,

    /// <summary>Another variety of the gardener is called that.</summary>
    NameIsTaken,

    /// <summary>The line hasn't come true, or looks like something that has a name.</summary>
    NotReady,

    /// <summary>The gardener has no such plant.</summary>
    NoSuchPlant,

    /// <summary>The gardener has no such variety.</summary>
    NoSuchVariety,

    /// <summary>It came with a gift, and keeps the name that it came with (ADR 0048, 3A).</summary>
    CameWithAGift,
}
