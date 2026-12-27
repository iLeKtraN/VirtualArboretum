using System.Security.Cryptography;
using System.Text;
using VirtualArboretum.Environment.Fixed;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Rules;
using VirtualArboretum.Plant.Core.State;

namespace VirtualArboretum.Environment.World.Tests;

/// <summary>
/// Whole lives of the annuals, as they were worked out before there was a shrub. Real plants live by these rules, so
/// neither the code nor a newer version of the rules may change a single step of them (G21).
/// </summary>
public class AnnualLivesTests
{
    private static readonly string[] Kinds = ["annual-01", "annual-02", "annual-03", "annual-04", "annual-05", "annual-06", "annual-07"];

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void TheirLivesAreStillTheSame(int rulesVersion)
    {
        var rules = ReviewedFiles.ReadRules(rulesVersion);
        var lived = new StringBuilder();
        foreach (var kind in Kinds)
        {
            for (var seed = 0; seed < 6; seed++)
            {
                lived.Append(Live(kind, seed, rules, new FixedEnvironment()));
                lived.Append(Live(kind, seed, rules, seed % 2 == 0 ? Places.Seattle.Outdoors() : Places.Phoenix.Outdoors()));
            }
        }

        Assert.Equal("0d995e8e8ead48ab2c9884663f44fbf4", Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(lived.ToString())))[..32]);
    }

    // Some are well looked after, some are fed too much, and some are left alone after a while.
    private static string Live(string kind, int seed, CoreRules rules, IEnvironment environment)
    {
        var planted = new DateTimeOffset(2027, 9, 14, 9, 0, 0, TimeSpan.Zero);
        var life = new PlantLife(ReviewedFiles.Founder(kind), seed, planted, rules, ReviewedFiles.ReadRules(2), compressionFactor: 9);
        var care = Enumerable.Range(1, 60)
            .Where(day => seed % 3 != 2 || day < 14)
            .SelectMany(day => new (int Every, CareAction Action)[]
            {
                (2, CareAction.Water), (seed % 3 == 1 ? 3 : 8, CareAction.Feed), (5, CareAction.PruneSpentFlowers), (11, CareAction.PruneDamage), (3, CareAction.Touch),
            }.Where(item => day % item.Every == 0).Select(item => new CareEvent(planted.AddDays(day).AddMinutes(20), item.Action)))
            .ToList();

        var end = life.Advance(life.Start(), planted.AddDays(60), care, environment);
        var middle = life.Advance(life.Start(), planted.AddDays(20), [.. care.Where(item => item.OccurredAt < planted.AddDays(20))], environment);
        var text = new StringBuilder();
        foreach (var lived in new[] { middle, end })
        {
            var plant = lived.Checkpoint;
            text.Append($"{plant.AsOf:O} {plant.Stage} {plant.IsAlive} {plant.BiologicalAgeSeconds} {plant.HasSport} {plant.RestedSteps} {plant.State.Write()}\n");
            text.AppendJoin('\n', lived.Events.Select(item => $"{item.OccurredAt:O} {item.Kind} {item.Detail}"));
            var looks = life.Look(plant, plant.AsOf, environment);
            text.Append($"{looks.HeightCm} {looks.LeafPairs} {looks.FallenLeafPairs} {looks.SideShoots} {looks.Flowers} {looks.Droop} {looks.Browning}\n");
            text.Append(life.PredictNext(plant, [], environment));
        }

        return text.ToString();
    }
}
