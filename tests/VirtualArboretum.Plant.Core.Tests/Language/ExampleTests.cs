using System.Text.Json;

namespace VirtualArboretum.Plant.Core.Tests.Language;

/// <summary>The examples that both teams' tests have to reproduce (contract/plant-language-examples.json, ADR 0039, Decision 3).</summary>
public class ExampleTests
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
    private static readonly JsonElement File = JsonDocument.Parse(
        System.IO.File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "plant-language-examples.json"))).RootElement;

    public static TheoryData<string> Titles => [.. File.GetProperty("examples").EnumerateArray().Select(example => example.GetProperty("title").GetString()!)];

    [Fact]
    public void ChanceIsTheSame()
    {
        var id = File.GetProperty("id").GetString()!;
        Assert.All(File.GetProperty("draws").EnumerateArray(), draw =>
            Assert.Equal(draw.GetProperty("first4Bytes").GetUInt32(), DrawnPlant.Draw(id, draw.GetProperty("part").GetString()!, draw.GetProperty("purpose").GetString()!)));
    }

    [Theory]
    [MemberData(nameof(Titles))]
    public void APlantIsBuiltTheSame(string title)
    {
        var example = File.GetProperty("examples").EnumerateArray().Single(item => item.GetProperty("title").GetString() == title);
        var branch = example.GetProperty("branch").Deserialize<DrawnPlant.Branch>(Options);
        var state = example.GetProperty("state").Deserialize<DrawnPlant.State>(Options)!;
        var plant = new DrawnPlant(example.GetProperty("id").GetString()!, example.GetProperty("genes").Deserialize<DrawnPlant.Genes>(Options)!, state, branch);
        var expected = example.GetProperty("expected");

        Assert.Equal(expected.GetProperty("shootCount").GetInt32(), plant.Shoots.Count);
        Assert.Equal(expected.GetProperty("leaves").GetInt32(), plant.Leaves);
        Assert.Equal(expected.GetProperty("tips").Deserialize<string[]>(), plant.Tips);
        Assert.Equal(expected.GetProperty("stub").GetString(), plant.Stub);
        if (expected.GetProperty("shoots") is { ValueKind: JsonValueKind.Array } shoots)
        {
            Assert.All(shoots.EnumerateArray().Zip(plant.Shoots.OrderBy(shoot => shoot.Path, Comparer<string>.Create(DrawnPlant.ComparePaths))), pair =>
            {
                var (one, own) = pair;
                Assert.Equal(one.GetProperty("path").GetString(), own.Path);
                Assert.Equal(one.GetProperty("internodes").GetInt32(), own.Internodes);
                double[] numbers = [.. Numbers(one, "base"), .. Numbers(one, "tip"), one.GetProperty("thickness").GetDouble()];
                double[] built = [own.Base.X, own.Base.Y, own.Base.Z, own.Tip.X, own.Tip.Y, own.Tip.Z, own.Thickness];
                Assert.All(numbers.Zip(built), number => Assert.Equal(number.First, number.Second, 0.001));
            });
        }

        var heads = example.GetProperty("flowers") is { ValueKind: JsonValueKind.Object } flowers
            ? DrawnPlant.HeadsLeft(flowers.GetProperty("count").GetDouble(), flowers.GetProperty("pruned").GetInt32(), flowers.GetProperty("pods").Deserialize<int[]>()!)
            : [];
        Assert.Equal(Sites(expected.GetProperty("heads")), heads.Select(head => (head, plant.SiteOf(head).Path, plant.SiteOf(head).Stalk)));
        Assert.Equal(
            Sites(expected.GetProperty("branchHeads")),
            branch?.Genes is not null && state.FloweringStems is not null ? [(0, branch.Path, 1), (1, branch.Path, 2)] : []);

        static double[] Numbers(JsonElement shoot, string property) => shoot.GetProperty(property).Deserialize<double[]>()!;

        static List<(int, string, int)> Sites(JsonElement heads) =>
            [.. heads.EnumerateArray().Select(head => (head.GetProperty("head").GetInt32(), head.GetProperty("path").GetString()!, head.GetProperty("stalk").GetInt32()))];
    }
}
