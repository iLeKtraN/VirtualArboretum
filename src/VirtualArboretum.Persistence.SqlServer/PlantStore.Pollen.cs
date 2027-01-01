using System.Data;
using System.Security.Cryptography;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

// Pollen, pods and the seeds in them (docs/spec/phase-3.md, F14 to F23; ADR 0036).
public sealed partial class PlantStore
{
    /// <summary>How many pods a plant bears from one flowering (F16).</summary>
    public const int MostPods = Pods.Most;

    /// <summary>Puts pollen on one of the gardener's plants by hand (F14). Both plants are caught up first.</summary>
    /// <param name="gardenerId">Whose garden.</param>
    /// <param name="to">The flower that gets it.</param>
    /// <param name="from">The flower it comes from, which may be the same one.</param>
    /// <param name="requestId">Names this request, so that sending it again doesn't count twice.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<PollinationOutcome> PollinateAsync(
        long gardenerId, FlowerChoice to, FlowerChoice from, Guid requestId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(to);
        ArgumentNullException.ThrowIfNull(from);
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);

        // The garden is locked first, as for a move, so that two requests about the same two plants can't wait for each other.
        var garden = await LockGardenAsync(work, gardenerId, cancellationToken);
        if (!garden.ContainsValue(to.Plant) || !garden.ContainsValue(from.Plant))
        {
            return PollinationOutcome.NoSuchPlant;
        }

        var bearer = (await LockAsync(work, to.Plant, cancellationToken))!;
        var giver = from.Plant == to.Plant ? bearer : (await LockAsync(work, from.Plant, cancellationToken))!;
        if (await FindEarlierAsync() is { } earlier)
        {
            return earlier;
        }

        // The insects of the hours before come first. That can move both plants on, so they are read again.
        var clock = Now();
        await SettleGardenAsync(work, gardenerId, garden, clock, cancellationToken);
        bearer = (await LockAsync(work, to.Plant, cancellationToken))!;
        giver = from.Plant == to.Plant ? bearer : (await LockAsync(work, from.Plant, cancellationToken))!;
        var now = NoEarlierThanSaved(NoEarlierThanSaved(clock, bearer), giver);
        var bearing = await CatchUpAsync(bearer);
        var giving = giver == bearer ? bearing : await CatchUpAsync(giver);

        var pollen = new Flower(giver.PlantId, KeyOf(from));
        var flowering = bearing.Flowering;
        var pods = await Pods.ReadSitesAsync(work, bearer.PlantId, flowering, cancellationToken);
        var free = bearing.FlowersForPollen(to.IsOnBranch, pods);
        var seed = new Flower(bearer.PlantId, KeyOf(to), to.Head ?? (free.Count > 0 ? free[0] : null));
        var isFree = seed.Head is { } head && free.Contains(head);
        var outcome = !HasOpen(bearing, to) || to.Flowering is { } meant && meant != flowering ? PollinationOutcome.NoOpenFlower
            : !HasOpen(giving, from) ? PollinationOutcome.NoPollen
            : pods.Count >= Pods.Most ? PollinationOutcome.PodsAreFull
            : !isFree ? to.Head is null || pods.Contains(new PodSite(to.IsOnBranch, to.Head)) ? PollinationOutcome.FlowerHasPod : PollinationOutcome.NoOpenFlower
            : !Phenotype.Express(bearer.Genome).CanCrossWith(Phenotype.Express(giver.Genome)) ? PollinationOutcome.NotRelated
            : giver == bearer && !await AcceptsOwnPollenAsync(work, seed, cancellationToken) ? PollinationOutcome.OwnPollenRejected
            : PollinationOutcome.Pollinated;
        if (outcome is PollinationOutcome.Pollinated or PollinationOutcome.OwnPollenRejected or PollinationOutcome.NotRelated)
        {
            await Pods.AddAsync(
                work, seed, flowering, pollen, PollinationWay.ByHand, now, outcome == PollinationOutcome.Pollinated ? pods.Count + 1 : null, NewPodSeed(), requestId, cancellationToken);
        }

        await CommitAsync(work, cancellationToken);
        return outcome;

        static string? KeyOf(FlowerChoice flower) => flower.IsOnBranch ? SportBranch.OnlyKey : null;

        static bool HasOpen(PlantVisit visit, FlowerChoice flower) => flower.IsOnBranch ? visit.HasOpenFlowerOnBranch : visit.HasOpenFlower;

        async Task<PlantVisit> CatchUpAsync(StoredPlant stored)
        {
            var visit = await LiveAsync(work, stored, now, cancellationToken);
            if (visit.Plant.AsOf != stored.Checkpoint.AsOf)
            {
                await SaveCheckpointAsync(work, stored, visit, cancellationToken);
            }

            return visit;
        }

        async Task<PollinationOutcome?> FindEarlierAsync()
        {
            await using var select = work.Command(
                """
                SELECT CASE WHEN pod_number IS NOT NULL THEN 'pod' WHEN pollen_plant_id = plant_id THEN 'own' ELSE 'other' END
                FROM dbo.pollination WITH (FORCESEEK) WHERE plant_id = @plant_id AND client_request_id = @request_id;
                """);
            select.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = bearer.PlantId;
            select.Parameters.Add("@request_id", SqlDbType.UniqueIdentifier).Value = requestId;
            return await select.ExecuteScalarAsync(cancellationToken) switch
            {
                "pod" => PollinationOutcome.Pollinated,
                "own" => PollinationOutcome.OwnPollenRejected,
                "other" => PollinationOutcome.NotRelated,
                _ => null,
            };
        }
    }

    /// <summary>Puts seeds of a ripe pod in the drawer (F20). Keeping one again changes nothing.</summary>
    /// <param name="gardenerId">Whose garden.</param>
    /// <param name="plantId">The plant that bears the pod. It has to stand in its place, dead or alive.</param>
    /// <param name="podId">The pod.</param>
    /// <param name="numbers">Which seeds, from 1 to 3. The others stay in the pod.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<KeepingOutcome> KeepSeedsAsync(
        long gardenerId, Guid plantId, Guid podId, IReadOnlyCollection<int> numbers, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(numbers);
        if (numbers.Any(number => number is < 1 or > Pods.SeedsInEach))
        {
            throw new ArgumentOutOfRangeException(nameof(numbers), $"A pod has seeds 1 to {Pods.SeedsInEach}.");
        }

        // One pod of a garden at a time, because writing several new genomes takes several locks.
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await TurnDaysAsync(work, gardenerId, await LockGardenAsync(work, gardenerId, cancellationToken), Now(), cancellationToken);
        if (await LockAsync(work, plantId, cancellationToken) is not { Place: not null } stored || stored.GardenerId != gardenerId)
        {
            return KeepingOutcome.NoSuchPod;
        }

        var now = NoEarlierThanSaved(Now(), stored);
        var visit = await LiveAsync(work, stored, now, cancellationToken);
        if (visit.Plant.AsOf != stored.Checkpoint.AsOf)
        {
            await SaveCheckpointAsync(work, stored, visit, cancellationToken);
        }

        await using var select = work.Command(
            "SELECT pollination_id, flowering FROM dbo.pollination WHERE plant_id = @plant_id AND public_id = @pod_id AND pod_number IS NOT NULL;");
        select.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = stored.PlantId;
        select.Parameters.Add("@pod_id", SqlDbType.UniqueIdentifier).Value = podId;
        (long Id, int Flowering)? pod;
        await using (var reader = await select.ExecuteReaderAsync(cancellationToken))
        {
            pod = await reader.ReadAsync(cancellationToken) ? (reader.GetInt64(0), reader.GetInt16(1)) : null;
        }

        var outcome = pod is null ? KeepingOutcome.NoSuchPod : visit.HasRipePods(pod.Value.Flowering) ? KeepingOutcome.Kept : KeepingOutcome.NotRipe;
        if (outcome == KeepingOutcome.Kept)
        {
            await Pods.KeepAsync(work, pod!.Value.Id, numbers, _world, now, cancellationToken);
        }

        await CommitAsync(work, cancellationToken);
        return outcome;
    }

    /// <summary>
    /// Gives every plant that reached its seeding stage before there were pods one of its own, straight into the drawer (F23). Called
    /// when the program starts. After the first time there is nothing left to do.
    /// </summary>
    public async Task GiveEarlierPlantsTheirPodAsync(CancellationToken cancellationToken = default)
    {
        // A garden that has its own row was worked out by a program that knows of pods, and its plants get theirs as they go.
        const string HasNone = """
            p.stage IN ('seeding', 'senescent') AND NOT EXISTS (SELECT 1 FROM dbo.pollination AS o WHERE o.plant_id = p.plant_id)
            AND NOT EXISTS (SELECT 1 FROM dbo.garden AS g WHERE g.gardener_id = p.gardener_id)
            """;
        var plants = await Work.ReadAsync(
            _connectionString, $"SELECT p.public_id FROM dbo.plant AS p WHERE {HasNone} ORDER BY p.plant_id;", reader => reader.GetGuid(0), cancellationToken);
        foreach (var plant in plants)
        {
            await using var work = await Work.StartAsync(_connectionString, cancellationToken);
            await using var select = work.Command($"""
                SELECT p.plant_id, (
                    SELECT MIN(e.occurred_at) FROM dbo.plant_event AS e
                    WHERE e.plant_id = p.plant_id AND e.kind = '{PlantEventKinds.StageChanged}' AND JSON_VALUE(e.detail, '$.to') = 'seeding')
                FROM dbo.plant AS p WITH (UPDLOCK, ROWLOCK)
                WHERE p.public_id = @public_id AND {HasNone};
                """);
            select.Parameters.Add("@public_id", SqlDbType.UniqueIdentifier).Value = plant;
            long plantId;
            DateTimeOffset at;
            await using (var reader = await select.ExecuteReaderAsync(cancellationToken))
            {
                if (!await reader.ReadAsync(cancellationToken))
                {
                    continue;
                }

                (plantId, at) = (reader.GetInt64(0), reader.IsDBNull(1) ? Now() : reader.GetDateTimeOffset(1));
            }

            if (await PollinateItselfAsync(work, new Flower(plantId), flowering: 1, at, NewPodSeed(), cancellationToken) is { } pod)
            {
                await Pods.KeepAsync(work, pod, Enumerable.Range(1, Pods.SeedsInEach), _world, Now(), cancellationToken);
            }

            await CommitAsync(work, cancellationToken);
        }
    }

    // A plant whose flowers end without a pod uses its own pollen, or notes that it rejects it (F16). Null without a new pod.
    private async Task<long?> PollinateItselfAsync(
        Work work, Flower flower, int flowering, DateTimeOffset at, long podSeed, CancellationToken cancellationToken)
    {
        if ((await Pods.ReadSitesAsync(work, flower.PlantId, flowering, cancellationToken)).Count > 0)
        {
            return null;
        }

        var isAccepted = await AcceptsOwnPollenAsync(work, flower, cancellationToken);
        var pollination = await Pods.AddAsync(
            work, flower, flowering, flower, PollinationWay.ByItself, at, isAccepted ? 1 : null, podSeed, requestId: null, cancellationToken);
        return isAccepted ? pollination : null;
    }

    private static long NewPodSeed() => BitConverter.ToInt64(RandomNumberGenerator.GetBytes(sizeof(long)));

    private async Task<bool> AcceptsOwnPollenAsync(Work work, Flower flower, CancellationToken cancellationToken) =>
        Phenotype.Express(await Pods.ReadGenomeAsync(work, flower, _world, cancellationToken)).AcceptsOwnPollen;
}

/// <summary>A flower that the gardener chose.</summary>
/// <param name="Plant">On which plant.</param>
/// <param name="IsOnBranch">Whether it is on the mutated branch (F18).</param>
/// <param name="Head">Its number, for one that gets pollen, or null for the oldest that can (ADR 0041).</param>
/// <param name="Flowering">In which of the plant's flowerings it was seen, so that a flower of the next one isn't taken for it. Null to not check.</param>
public sealed record FlowerChoice(Guid Plant, bool IsOnBranch = false, int? Head = null, int? Flowering = null);

/// <summary>What came of putting pollen on a flower.</summary>
public enum PollinationOutcome
{
    /// <summary>There is a new pod, or was when the same request came before.</summary>
    Pollinated,

    /// <summary>It was the plant's own pollen, which it doesn't take (ADR 0036, B9).</summary>
    OwnPollenRejected,

    /// <summary>The two are of different genera, which never cross (ADR 0037, S6).</summary>
    NotRelated,

    /// <summary>The plant, or its branch, has no open flower, or the one that was chosen isn't open any more or is withered.</summary>
    NoOpenFlower,

    /// <summary>The flower that was chosen bears a pod already, or all that are open do.</summary>
    FlowerHasPod,

    /// <summary>The flower it was to come from isn't open.</summary>
    NoPollen,

    /// <summary>The plant bears as many pods as it can.</summary>
    PodsAreFull,

    /// <summary>One of the two doesn't stand in the gardener's garden.</summary>
    NoSuchPlant,
}

/// <summary>Whether seeds went into the drawer, and why not.</summary>
public enum KeepingOutcome
{
    /// <summary>They are in the drawer, or were kept before.</summary>
    Kept,

    /// <summary>The pod isn't ripe.</summary>
    NotRipe,

    /// <summary>There is no such pod in the gardener's garden.</summary>
    NoSuchPod,
}
