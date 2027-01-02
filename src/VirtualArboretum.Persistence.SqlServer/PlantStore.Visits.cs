using System.Data;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

// Somebody else looks at a garden (ADR 0047, 3B). It is worked out as for its owner, but in memory: nothing is locked and nothing is saved.
public sealed partial class PlantStore
{
    /// <summary>A garden may be this far behind and still be shown. Each is taken on by itself as its day begins, so more means that the program was off.</summary>
    private static readonly TimeSpan MostBehind = TimeSpan.FromDays(1);

    /// <summary>
    /// A garden as a visitor may see it, without what its owner hasn't seen yet. Null if it is still too far behind and has to be taken on first.
    /// </summary>
    /// <param name="gardenerId">Whose garden. Whether it is open is for the caller to know.</param>
    /// <param name="isDaylight">Whether it is day for the visitor, by which the whole garden is drawn (Y8).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<VisitedGarden?> VisitAsync(long gardenerId, bool isDaylight, CancellationToken cancellationToken = default)
    {
        var now = Now();
        await using var work = await Work.StartReadingAsync(_connectionString, cancellationToken);
        DateTimeOffset? seenAt = null, seenInDarkAt = null;
        var outdoorsAt = now;
        await using (var select = work.Command("""
            SELECT g.next_day_at, d.seen_at, d.seen_in_dark_at
            FROM dbo.gardener AS o
            LEFT JOIN dbo.garden AS g ON g.gardener_id = o.gardener_id
            LEFT JOIN dbo.garden_door AS d ON d.gardener_id = o.gardener_id
            WHERE o.gardener_id = @gardener_id;
            """))
        {
            select.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
            await using var reader = await select.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                if (!reader.IsDBNull(0) && reader.GetDateTimeOffset(0) + MostBehind <= now)
                {
                    return null;
                }

                // A day that has come but hasn't begun here yet: outdoors is shown as it was at the end of the last one.
                outdoorsAt = !reader.IsDBNull(0) && reader.GetDateTimeOffset(0) < now ? reader.GetDateTimeOffset(0) : now;
                seenAt = reader.IsDBNull(1) ? null : reader.GetDateTimeOffset(1);
                seenInDarkAt = reader.IsDBNull(2) ? null : reader.GetDateTimeOffset(2);
            }
        }

        var plants = new List<VisitedPlant>();
        var water = new Dictionary<GardenPlace, double>();
        foreach (var (id, name, kind) in await ListStandingAsync(work, gardenerId, cancellationToken))
        {
            if (await ReadPlantAsync(work, id, isVisited: true, cancellationToken) is { Place: { } place } stored)
            {
                var moment = place.Spot == Spot.Outdoors ? outdoorsAt : now;
                var (from, advance) = await AdvanceAsync(work, stored, moment, cancellationToken);
                var environment = stored.Surroundings.Environment;
                var seen = stored.Life.Project(advance.Checkpoint, moment, PendingAfter(stored, from, advance), environment);

                // Nobody owns a park, so nobody sees it first.
                var heldBack = HeldBack.Find(seen, [.. await ReadFirstsAsync(work, stored.PlantId, cancellationToken), .. advance.Events], stored.IsInPark ? now : seenAt, stored.IsInPark ? now : seenInDarkAt);
                var (looks, dna) = stored.Life.ShowVisitor(seen, moment, environment, isDaylight, heldBack);
                var pods = heldBack.Flowers ? [] : await ReadPodSitesAsync(work, stored.PlantId, cancellationToken);
                if (seen.IsAlive)
                {
                    water[place] = Math.Min(1, seen.State.Needs.Hydration); // what its soil holds
                }

                plants.Add(new VisitedPlant(id, name, kind, place, seen.IsAlive, looks, dna, [.. pods.Where(pod => !(heldBack.Branch && pod.Site.IsOnBranch))],
                    PlantVisit.LastRipeFlowering(seen), CanDrink(seen, IsResting(seen, environment, moment)),
                    seen is { IsAlive: true, Stage: LifeStage.Flowering } && (!PlantVisit.IsWaitingForMoon(looks.Plant) || PlantVisit.HasOpenBranch(looks))));
            }
        }

        var soil = await ReadSoilNowAsync(work, gardenerId, outdoorsAt, cancellationToken);
        return new VisitedGarden(
            [.. plants.OrderBy(plant => plant.Place.Spot).ThenBy(plant => plant.Place.Bed).ThenBy(plant => plant.Place.Number)],
            [.. soil.Select(each => each with { Moisture = water.GetValueOrDefault(each.Place, each.Moisture) })]);
    }

    private static async Task<List<(Guid Id, string? Name, PlantKind Kind)>> ListStandingAsync(Work work, long gardenerId, CancellationToken cancellationToken)
    {
        await using var select = work.Command($"""
            SELECT p.public_id, p.name, {PlantKind.ColumnsOf("p")}
            FROM dbo.plant AS p {OfGardener}
            {PlantKind.JoinsOf("p")}
            WHERE p.gardener_id = @gardener_id AND p.place_code IS NOT NULL;
            """);
        select.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        var plants = new List<(Guid, string?, PlantKind)>();
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            plants.Add((reader.GetGuid(0), Work.TextOrNull(reader, 1), PlantKind.Read(reader, 2)));
        }

        return plants;
    }

    private static async Task<List<PlantEvent>> ReadFirstsAsync(Work work, long plantId, CancellationToken cancellationToken)
    {
        await using var select = work.Command("""
            SELECT occurred_at, kind, CAST(detail AS nvarchar(max)) FROM dbo.plant_event WITH (FORCESEEK)
            WHERE plant_id = @plant_id AND kind IN ('trait_discovered', 'sport_arose', 'stage_changed');
            """);
        select.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
        var events = new List<PlantEvent>();
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            events.Add(new PlantEvent(reader.GetDateTimeOffset(0), reader.GetString(1), Work.TextOrNull(reader, 2)));
        }

        return events;
    }

    private static async Task<List<VisitedPod>> ReadPodSitesAsync(Work work, long plantId, CancellationToken cancellationToken)
    {
        await using var select = work.Command("""
            SELECT o.flowering, o.branch_key, o.head_number, o.public_id,
                   (SELECT COUNT(*) FROM dbo.bred_seed AS b WITH (FORCESEEK) WHERE b.pollination_id = o.pollination_id)
            FROM dbo.pollination AS o WITH (FORCESEEK)
            WHERE o.plant_id = @plant_id AND o.pod_number IS NOT NULL ORDER BY o.pollination_id;
            """);
        select.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
        var pods = new List<VisitedPod>();
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            pods.Add(new VisitedPod(reader.GetInt16(0), new PodSite(!reader.IsDBNull(1), reader.IsDBNull(2) ? null : reader.GetInt16(2)), reader.GetGuid(3), Pods.SeedsInEach - reader.GetInt32(4)));
        }

        return pods;
    }
}

/// <summary>A garden as somebody else may see it. It tells neither where it is nor what hour or weather it has.</summary>
/// <param name="Plants">What stands in it, the greenhouse first and then by place.</param>
/// <param name="Soil">The soil of the places outdoors, or none if it has no outdoors.</param>
public sealed record VisitedGarden(IReadOnlyList<VisitedPlant> Plants, IReadOnlyList<PlaceSoil> Soil);

/// <summary>A plant in somebody else's garden.</summary>
/// <param name="Id">Names it. The picture follows from it, so it looks the same to everybody.</param>
/// <param name="Name">What its owner calls it, or null.</param>
/// <param name="Kind">What kind it is.</param>
/// <param name="Place">Where it stands.</param>
/// <param name="IsAlive">Whether it lives.</param>
/// <param name="Looks">What can be seen of it, by the visitor's time of day and without what is held back.</param>
/// <param name="Dna">The same in the plant language.</param>
/// <param name="Pods">Where it bears pods.</param>
/// <param name="LastRipeFlowering">The last of its flowerings whose pods are ripe. Only told of a park.</param>
/// <param name="CanDrink">Whether it lives and neither sleeps nor waits for its season. As for that.</param>
/// <param name="HasOpenFlower">Whether it has an open flower, by the visitor's time of day. As for that.</param>
public sealed record VisitedPlant(
    Guid Id, string? Name, PlantKind Kind, GardenPlace Place, bool IsAlive, PlantLooks Looks, PlantDna Dna, IReadOnlyList<VisitedPod> Pods, int LastRipeFlowering,
    bool CanDrink, bool HasOpenFlower);

/// <summary>A pod. In somebody's garden only where it grows is told (Y9).</summary>
/// <param name="Flowering">In which flowering of the plant it began, from 1.</param>
/// <param name="Site">On which flower.</param>
/// <param name="Id">Names it.</param>
/// <param name="SeedsLeft">How many seeds are in it.</param>
public sealed record VisitedPod(int Flowering, PodSite Site, Guid Id, int SeedsLeft);
