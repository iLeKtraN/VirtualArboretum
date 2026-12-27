using System.Text.Json.Nodes;
using VirtualArboretum.Plant.Core.State;

namespace VirtualArboretum.Plant.Core.Tests.State;

public class PlantStateTests
{
    private static readonly PlantState Sample = new()
    {
        Needs = new PlantNeeds(Hydration: 1.25, Nutrients: 0.612),
        Condition = new PlantCondition(ConditionBand.Wilting, Stress: 0.5, Average: 0.97231, SizeLoss: 0),
        Development = new PlantDevelopment(Cycle: 1, Flush: 1, DeadheadOffsetSeconds: 660960, RebloomOffsetSeconds: 0, LifeRulesVersion: 1),
        Pruning = new PlantPruning(SpentFlowers: 0.04, DamagedGrowth: 0.000001, RemovedBranches: ["b1"]),
        Dormancy = new PlantDormancy(DormancyReason.Drought, new DateTimeOffset(2026, 12, 20, 14, 0, 0, TimeSpan.Zero)),
        DiscoveredTraits = ["CARN", "LUM"],
    };

    // One line, as it is stored.
    private static readonly string SampleJson = """
        {"needs":{"hydration":1.25,"nutrients":0.612},
        "condition":{"band":"wilting","stress":0.5,"average":0.97231,"size_loss":0},
        "development":{"cycle":1,"flush":1,"deadhead_offset_s":660960,"rebloom_offset_s":0,"life_rules_version":1},
        "pruning":{"spent_flowers":0.04,"damaged_growth":0.000001,"removed_branches":["b1"]},
        "dormancy":{"reason":"drought","since":"2026-12-20T14:00:00.000Z"},
        "discovered_traits":["CARN","LUM"]}
        """.ReplaceLineEndings("");

    [Fact]
    public void WritesTheFormatInTheSpec() => Assert.Equal(SampleJson, Sample.Write());

    [Fact]
    public void ReadsBackWhatItWrote()
    {
        var state = PlantState.Read(1, SampleJson);

        Assert.Equal(Sample.Needs, state.Needs);
        Assert.Equal(Sample.Condition, state.Condition);
        Assert.Equal(Sample.Development, state.Development);
        Assert.Equal(Sample.Dormancy, state.Dormancy);
        Assert.Equal(SampleJson, state.Write());
    }

    [Fact]
    public void DormancyMayBeNull()
    {
        var json = (Sample with { Dormancy = null }).Write();

        Assert.Contains("\"dormancy\":null", json);
        Assert.Null(PlantState.Read(1, json).Dormancy);
    }

    // Every rounded value must survive a save, or a saved plant would drift from one never saved.
    [Fact]
    public void AWinterRestIsKept()
    {
        var asleep = Sample with { Dormancy = Sample.Dormancy! with { Reason = DormancyReason.Winter } };

        Assert.Contains("\"reason\":\"winter\"", asleep.Write());
        Assert.Equal(asleep.Dormancy, PlantState.Read(1, asleep.Write()).Dormancy);
    }

    [Fact]
    public void RoundedNumbersSurviveExactly()
    {
        var random = new RandomSource(1);
        for (var i = 0; i < 20_000; i++)
        {
            var stress = PlantState.Round(random.NextUnit(i, "stress"));
            var hydration = PlantState.Round(random.NextUnit(i, "hydration") * 1.5);
            var json = (Sample with
            {
                Needs = Sample.Needs with { Hydration = hydration },
                Condition = Sample.Condition with { Stress = stress },
            }).Write();
            var state = PlantState.Read(1, json);

            Assert.Equal((stress, hydration), (state.Condition.Stress, state.Needs.Hydration));
            Assert.DoesNotContain("E-", json);
        }
    }

    [Fact]
    public void RoundingNeverLeavesNegativeZero() => Assert.False(double.IsNegative(PlantState.Round(-0.0000001)));

    public static TheoryData<string> Keys =>
    [
        "needs", "needs.hydration", "needs.nutrients",
        "condition", "condition.band", "condition.stress", "condition.average", "condition.size_loss",
        "development", "development.cycle", "development.flush", "development.deadhead_offset_s",
        "development.rebloom_offset_s", "development.life_rules_version",
        "pruning", "pruning.spent_flowers", "pruning.damaged_growth", "pruning.removed_branches",
        "dormancy", "dormancy.reason", "dormancy.since", "discovered_traits",
    ];

    [Theory]
    [MemberData(nameof(Keys))]
    public void MissingKeyIsRefused(string path) => AssertRefused(Edit(path, (parent, key) => parent.Remove(key)));

    [Theory]
    [MemberData(nameof(Keys))]
    public void UnexpectedNullIsRefused(string path)
    {
        if (path != "dormancy")
        {
            AssertRefused(Edit(path, (parent, key) => parent[key] = null));
        }
    }

    [Theory]
    [InlineData("extra", "1")]
    [InlineData("needs.extra", "1")]
    [InlineData("needs.hydration", "-0.1")]
    [InlineData("needs.hydration", "0.1234567")]
    [InlineData("needs.hydration", "\"0.5\"")]
    [InlineData("condition.stress", "1.000001")]
    [InlineData("condition.band", "\"Healthy\"")]
    [InlineData("condition.band", "\"dead\"")]
    [InlineData("condition.band", "0")]
    [InlineData("development.cycle", "0")]
    [InlineData("development.cycle", "1.5")]
    [InlineData("development.flush", "3")]
    [InlineData("development.deadhead_offset_s", "-1")]
    [InlineData("development.life_rules_version", "0")]
    [InlineData("pruning.removed_branches", "[\"b1\", \"b1\"]")]
    [InlineData("pruning.removed_branches", "[null]")]
    [InlineData("dormancy.reason", "\"summer\"")]
    [InlineData("dormancy.since", "\"2026-12-20T14:00:00Z\"")]
    [InlineData("dormancy.since", "\"2026-12-20T14:30:00.000Z\"")]
    [InlineData("dormancy.since", "\"2026-12-20T14:00:00.000+00:00\"")]
    [InlineData("discovered_traits", "[\"CARN\", \"CARN\"]")]
    public void WrongValueIsRefused(string path, string value) =>
        AssertRefused(Edit(path, (parent, key) => parent[key] = JsonNode.Parse(value)));

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{")]
    public void TextThatIsNotADocumentIsRefused(string json) => AssertRefused(json);

    [Fact]
    public void DuplicateKeyIsRefused() =>
        AssertRefused(SampleJson.Replace("\"nutrients\":0.612", "\"nutrients\":0.612,\"nutrients\":0.5", StringComparison.Ordinal));

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void UnknownFormatVersionIsRefused(int version) =>
        Assert.Throws<FormatException>(() => PlantState.Read(version, SampleJson));

    [Theory]
    [InlineData(0.1234567)]
    [InlineData(-0.1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void BadStateIsNeverWritten(double hydration) =>
        Assert.Throws<InvalidOperationException>(() => (Sample with { Needs = Sample.Needs with { Hydration = hydration } }).Write());

    private static void AssertRefused(string json) => Assert.Throws<FormatException>(() => PlantState.Read(1, json));

    private static string Edit(string path, Action<JsonObject, string> edit)
    {
        var root = JsonNode.Parse(SampleJson)!.AsObject();
        var keys = path.Split('.');
        edit(keys.Length == 1 ? root : root[keys[0]]!.AsObject(), keys[^1]);
        return root.ToJsonString();
    }
}
