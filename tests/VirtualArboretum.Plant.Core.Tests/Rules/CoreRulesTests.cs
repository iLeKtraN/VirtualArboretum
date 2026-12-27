using System.Text.Json.Nodes;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Rules;
using VirtualArboretum.Plant.Core.Tests.Life;

namespace VirtualArboretum.Plant.Core.Tests.Rules;

public class CoreRulesTests
{
    [Fact]
    public void ReadsTheReviewedFile()
    {
        var rules = CoreRules.Parse(TestLife.RulesJson);

        Assert.Equal(3, rules.Version);
        Assert.Equal(0.065, rules.Needs.Rain!.FillPerMillimetre);
        Assert.Equal(new OutdoorRules(FrostBelow: 0, GrowthFrom: 5, SeasonFrom: 10, FixedDryingShare: 0.5, UsualDryingMillimetres: 4), rules.Outdoors);
        Assert.Equal(0.36, rules.Needs.Drying.Base);
        Assert.Equal(0.5, rules.Stress.OtherNeedsFactor);
        Assert.Equal(0.75, rules.Traits.Res.ReviveStress);
        var annual = rules.GetGrowthForm("a");
        Assert.Equal(new StageShare("MAT", 0.85), annual.StageShares.Vegetative);
        Assert.Equal(new MilestoneRules("full_bloom", LifeStage.Flowering, 0.30), annual.Milestones[^1]);
        Assert.Null(annual.Perennial);

        var shrub = rules.GetGrowthForm("s").Perennial!;
        Assert.Equal(new StageShare("MAT", 0.37), shrub.LeavesBetween);
        Assert.Equal(new RestRules(SleepsBelow: 7, WakesAbove: 10, DryingFactor: 0.5), shrub.Rest);
    }

    // Every key in the file, so a new one can't be added without the core reading it.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void EveryMissingKeyIsRefused(int version)
    {
        var json = TestLife.ReadRules(version);
        var paths = Paths(JsonNode.Parse(json)!).Where(path => path is not ["growth_forms", _]).ToList(); // a file may have fewer forms
        Assert.True(paths.Count > 70);

        foreach (var path in paths)
        {
            var root = JsonNode.Parse(json)!;
            var target = path[..^1].Aggregate(root, (node, key) => node[key]!).AsObject();
            target.Remove(path[^1]);
            Assert.Throws<FormatException>(() => CoreRules.Parse(root.ToJsonString()));
        }
    }

    [Theory]
    [InlineData("\"dry_below\": 0.35", "\"dry_below\": 0.35, \"extra\": 1")]
    [InlineData("\"dry_below\": 0.35", "\"dry_below\": \"0.35\"")]
    [InlineData("\"format_version\": 3", "\"format_version\": 2")]
    [InlineData("\"format_version\": 3", "\"format_version\": 4")]
    [InlineData("\"frost\": 1.0", "\"frost\": 0")]
    [InlineData("\"fixed_drying_share\": 0.5", "\"fixed_drying_share\": 1.5")]
    [InlineData("\"wilting\": 0.5, \"dying\": 0.8", "\"wilting\": 0.8, \"dying\": 0.5")]
    [InlineData("\"band_margin\": 0.05", "\"band_margin\": 0.3")]
    [InlineData("\"average_high\": 0.95", "\"average_high\": 0.5")]
    [InlineData("\"share\": 0.85", "\"share\": 0.80")]
    [InlineData("\"of\": \"MAT\", \"share\": 0.03", "\"of\": \"HGT\", \"share\": 0.03")]
    [InlineData("\"stage\": \"flowering\"", "\"stage\": \"wilting\"")]
    [InlineData("\"code\": \"side_shoots\"", "\"code\": \"half_height\"")]
    [InlineData("\"at\": 0.90", "\"at\": 1.0")]
    [InlineData("\"share\": 0.84", "\"share\": 0.80")]
    [InlineData("\"of\": \"LONG\", \"share\": 0.06", "\"of\": \"MAT\", \"share\": 0.06")]
    [InlineData("\"of\": \"MAT\", \"share\": 0.37", "\"of\": \"LONG\", \"share\": 0.37")]
    [InlineData("\"frost_stress_limit\": 0.75", "\"frost_stress_limit\": 1")]
    [InlineData("\"wakes_above\": 10", "\"wakes_above\": 7")]
    public void BadFileIsRefused(string text, string replacement)
    {
        Assert.Contains(text, TestLife.RulesJson);
        Assert.Throws<FormatException>(() => CoreRules.Parse(TestLife.RulesJson.Replace(text, replacement)));
    }

    private static IEnumerable<string[]> Paths(JsonNode node, params string[] prefix)
    {
        if (node is JsonObject item)
        {
            foreach (var (key, value) in item)
            {
                string[] path = [.. prefix, key];
                yield return path;
                foreach (var inner in Paths(value!, path))
                {
                    yield return inner;
                }
            }
        }
    }
}
