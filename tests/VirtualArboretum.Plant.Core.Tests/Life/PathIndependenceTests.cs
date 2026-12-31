using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.State;
using VirtualArboretum.Plant.Core.Tests.Genetics;

namespace VirtualArboretum.Plant.Core.Tests.Life;

/// <summary>
/// How often a plant is visited must never change its life (ADR 0001). Each case is a random plant with random care,
/// lived once straight through and once in random pieces, each saved as text and read back.
/// </summary>
public class PathIndependenceTests
{
    private const int LivesPerPlant = 60;

    private static readonly Dictionary<string, Genome> Plants = new()
    {
        ["founder"] = TestGenetics.Founder,
        ["resurrection"] = TestGenetics.FounderWith("RES=R"),
        ["rebloom"] = TestGenetics.FounderWith("RBL1=b", "RBL2=b"),
        ["glow and traps"] = TestGenetics.FounderWith("LUM=L", "GLD=g"),
        ["fast"] = TestGenetics.FounderWith("PACE=7.13"),
        ["frail"] = TestGenetics.FounderWith("VIG=0.00", "DRT=0.00", "TRI=0.00"),
    };

    public static TheoryData<string> PlantNames => [.. Plants.Keys];

    [Theory]
    [MemberData(nameof(PlantNames))]
    public void VisitsNeverChangeALife(string plant)
    {
        var (oldAge, grown) = (0, 0);
        for (var seed = 0; seed < LivesPerPlant; seed++)
        {
            var random = new Random(seed);
            var life = new TestLife(Plants[plant], TestLife.RealRules, plantedHour: random.Next(24), seed: SeedFor(plant, seed));
            var end = life.PlantedAt.AddDays(45);
            var care = RandomCare(random, life.PlantedAt, end);

            var whole = life.Advance(life.Now, end, care);

            var piece = life.Now;
            var events = new List<PlantEvent>();
            var sports = new List<SportBranch>();
            while (piece.AsOf < end && piece.IsAlive)
            {
                var to = piece.AsOf.AddHours(random.Next(0, random.Next(2) == 0 ? 4 : 200));
                to = to < end ? to : end;

                // What the host will load: care at or after the checkpoint, some of it still to come.
                CareEvent[] recorded = [.. care.Where(item => item.OccurredAt >= piece.AsOf && item.OccurredAt < to.AddHours(1))];
                var advance = life.Advance(piece, to, recorded);
                events.AddRange(advance.Events);
                sports.AddRange(advance.NewSport is { } sport ? [sport] : Array.Empty<SportBranch>());
                piece = advance.Checkpoint with { State = PlantState.Read(PlantState.FormatVersion, advance.Checkpoint.State.Write()) };
            }

            Assert.Equal(whole.Checkpoint.State.Write(), piece.State.Write());
            Assert.Equal(whole.Checkpoint with { State = piece.State }, piece);
            Assert.Equal(whole.Events, events);
            Assert.Equal(whole.NewSport is null ? [] : [whole.NewSport], sports);
            grown += sports.Count;
            oldAge += events.Any(e => e.Detail?.Contains("old_age") == true) ? 1 : 0;
        }

        // The schedules must cover whole lives as well as early deaths. The fast one is old before anything can starve it.
        Assert.InRange(oldAge, 5, plant == "fast" ? LivesPerPlant : LivesPerPlant - 5);
        Assert.True(grown >= 5);
    }

    /// <summary>A replay shows each hour as a gardener who looked then saw it (phase 1b, B1 and B2).</summary>
    [Theory]
    [MemberData(nameof(PlantNames))]
    public void AReplayShowsEveryHourAsItWas(string plant)
    {
        for (var seed = 0; seed < LivesPerPlant / 4; seed++)
        {
            var random = new Random(seed);
            var life = new TestLife(Plants[plant], TestLife.RealRules, plantedHour: random.Next(24), seed: SeedFor(plant, seed));
            var end = life.PlantedAt.AddDays(45);
            var care = RandomCare(random, life.PlantedAt, end);

            var replay = life.Replay(end, care);

            var now = life.Now;
            var seen = new List<PlantMoment> { new(now.AsOf, now.Stage, now.State.Development.Cycle, life.LookByDay(now)) };
            while (now.AsOf < end && now.IsAlive)
            {
                CareEvent[] recorded = [.. care.Where(item => item.OccurredAt >= now.AsOf && item.OccurredAt < now.AsOf.AddHours(1))];
                now = life.Advance(now, now.AsOf.AddHours(1), recorded).Checkpoint;
                seen.Add(new PlantMoment(now.AsOf, now.Stage, now.State.Development.Cycle, life.LookByDay(now)));
            }

            Assert.Equal(seen, replay.Moments);
            Assert.Equal(now.State.Write(), replay.End.State.Write());
        }
    }

    [Theory]
    [MemberData(nameof(PlantNames))]
    public void PredictionsComeTrue(string plant)
    {
        for (var seed = 0; seed < LivesPerPlant; seed++)
        {
            var random = new Random(seed);
            var life = new TestLife(Plants[plant], TestLife.RealRules, seed: SeedFor(plant, seed));
            var stop = life.PlantedAt.AddHours(random.Next(1, 24 * 25));
            var now = life.Advance(life.Now, stop, RandomCare(random, life.PlantedAt, stop)).Checkpoint;

            var later = life.Advance(now, now.IsAlive ? now.AsOf + EnvironmentPort.Horizon : now.AsOf).Events;
            Assert.Equal(later.FirstOrDefault(e => e.Kind is not ("sport_arose" or "trait_discovered")), life.Predict(now)?.Event);
        }
    }

    // Every other life is given a sport, which would otherwise be 1 in 20.
    private static long SeedFor(string plant, int number) =>
        number % 2 == 0 ? number : SeedWithSport[plant].Value[number / 2];

    private static readonly Dictionary<string, Lazy<long[]>> SeedWithSport = Plants.ToDictionary(
        plant => plant.Key,
        plant => new Lazy<long[]>(() =>
        {
            var options = new SportOptions(plant.Value);
            var plan = new LifePlan(Phenotype.Express(plant.Value), LifePattern.Of(TestLife.Rules, Phenotype.Express(plant.Value)), Individuality.None);
            return [.. Enumerable.Range(0, 5000).Select(seed => (long)seed)
                .Where(seed => options.Draw(seed, plan, TestLife.Rules.Sports) is not null)
                .Take((LivesPerPlant / 2) + 1)];
        }));

    // Sensible watering and feeding with gaps, and a few random taps, at any minute.
    private static CareEvent[] RandomCare(Random random, DateTimeOffset start, DateTimeOffset end)
    {
        var care = new List<CareEvent>();
        var missed = random.NextDouble() * 0.5;
        Repeat(CareAction.Water, random.Next(30, 80), missed);
        Repeat(CareAction.Feed, random.Next(100, 220), missed);
        Repeat(CareAction.PruneSpentFlowers, random.Next(40, 400), 0.5);
        Repeat(CareAction.PruneDamage, random.Next(100, 400), 0.5);
        Repeat(CareAction.Water, 300, 0.5);
        Repeat(CareAction.PruneSport, random.Next(200, 700), 0.5);
        Repeat(CareAction.Touch, 90, 0.5);
        return [.. care.OrderBy(item => item.OccurredAt)];

        void Repeat(CareAction action, int hours, double skipped)
        {
            for (var at = start.AddHours(hours); at < end; at = at.AddHours(hours))
            {
                // A third of the taps land exactly on the hour, where an off-by-one would show.
                var time = random.Next(3) == 0 ? at : at.AddSeconds(random.Next(3600));
                if (random.NextDouble() >= skipped && time < end)
                {
                    care.Add(new CareEvent(time, action));
                }
            }
        }
    }
}
