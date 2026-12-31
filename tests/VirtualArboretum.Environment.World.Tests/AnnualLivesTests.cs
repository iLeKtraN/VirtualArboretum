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
    [InlineData(2, 2)]
    [InlineData(3, 2)]
    [InlineData(4, 2)]
    [InlineData(3, 3)]
    [InlineData(4, 4)]
    public void TheirLivesAreStillTheSame(int rulesVersion, int lifeRulesVersion)
    {
        var rules = ReviewedFiles.ReadRules(rulesVersion);
        var lifeRules = ReviewedFiles.ReadRules(lifeRulesVersion);
        var lived = new StringBuilder();
        foreach (var kind in Kinds)
        {
            for (var seed = 0; seed < 6; seed++)
            {
                lived.Append(Live(kind, seed, rules, lifeRules, new FixedEnvironment()));
                lived.Append(Live(kind, seed, rules, lifeRules, seed % 2 == 0 ? Places.Seattle.Outdoors() : Places.Phoenix.Outdoors()));
            }
        }

        Assert.Equal("48f716e8d25d7f038d76e49347cb5992", Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(lived.ToString())))[..32]);
    }

    // Some are well looked after, some are fed too much, and some are left alone after a while.
    private static string Live(string kind, int seed, CoreRules rules, CoreRules lifeRules, IEnvironment environment)
    {
        var planted = new DateTimeOffset(2027, 9, 14, 9, 0, 0, TimeSpan.Zero);
        var life = new PlantLife(ReviewedFiles.Founder(kind), seed, planted, rules, lifeRules, compressionFactor: 9);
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
            text.Append($"{plant.AsOf:O} {plant.Stage} {plant.IsAlive} {plant.BiologicalAgeSeconds} {plant.HasSport} {plant.RestedSteps} {plant.State.Write().Replace($"\"life_rules_version\":{lifeRules.Version}", "\"life_rules_version\":2")}\n");
            text.AppendJoin('\n', lived.Events.Select(item => $"{item.OccurredAt:O} {item.Kind} {item.Detail}"));
            text.Append(life.PredictNext(plant, [], environment));
        }

        return text.ToString();
    }
}
