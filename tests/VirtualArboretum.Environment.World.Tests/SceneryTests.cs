using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Environment.World.Tests;

/// <summary>
/// The plants in <c>contract/scenery.json</c>, from which the page draws the scenery around the garden (request 0013). Each is a
/// real life, looked after in Oslo's climate. Set VIRTUALARBORETUM_WRITE_SAMPLES to write them anew.
/// </summary>
public class SceneryTests
{
    private const int Days = 365 * 9; // by then the tree is full-grown

    // A seed of its own gives each a height a little off its gene, so that the picture doesn't tell the gene.
    private static readonly (string Code, long Seed)[] Templates = [("annual-01", 11), ("shrub-01", 12), ("goldenbough-01", 13)];

    private static readonly bool IsWriting = System.Environment.GetEnvironmentVariable("VIRTUALARBORETUM_WRITE_SAMPLES") is { Length: > 0 };

    // As the API writes them.
    private static readonly JsonSerializerOptions Format = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false) },
    };

    [Fact]
    public async Task TheFileHoldsHealthyPlantsInLeaf()
    {
        var inLeaf = await Task.WhenAll(Templates.Select(template => Task.Run(() => FindInLeaf(template.Code, template.Seed))));
        var templates = JsonSerializer.SerializeToNode(
            Templates.Zip(inLeaf, (template, view) => new { template.Code, Views = new { InLeaf = new { view.Looks, view.Dna } } }), Format)!;

        var path = Path.Combine(FindContract(), "scenery.json");
        var kept = File.Exists(path) ? JsonNode.Parse(File.ReadAllText(path)) : null;
        var revision = (int?)kept?["revision"] ?? 0;
        if (IsWriting && !JsonNode.DeepEquals(kept?["templates"], templates))
        {
            revision++;
            File.WriteAllText(path, new JsonObject { ["revision"] = revision, ["templates"] = templates.DeepClone() }.ToJsonString(Format) + "\n");
            kept = JsonNode.Parse(File.ReadAllText(path));
        }

        Assert.True(revision > 0, $"{path} is missing.");
        Assert.True(JsonNode.DeepEquals(kept!["templates"], templates), "contract/scenery.json no longer fits. Write it anew (contract/README.md).");

        // The tree is full-grown, and no height is the gene's own.
        Assert.InRange(inLeaf[2].Looks.HeightCm, 680, 920);
        Assert.All(Templates.Zip(inLeaf), item =>
        {
            var gene = (double)Phenotype.Express(ReviewedFiles.Founder(item.First.Code)).GetValue("HGT");
            Assert.False(Math.Abs(item.Second.Looks.HeightCm - gene) < gene * 0.01, $"{item.First.Code} tells its gene.");
            Assert.Null(item.Second.Dna.Branch);
            Assert.Null(item.Second.Looks.Branch);
            Assert.DoesNotContain("HGT", item.Second.Dna.Genes.Keys);
        });
    }

    /// <summary>The plant on the day it is at its largest with all its leaves, and without buds, flowers or seeds.</summary>
    private static (PlantLooks Looks, PlantDna Dna) FindInLeaf(string code, long seed)
    {
        var plant = new TendedPlant(Places.Oslo.Outdoors(), founder: code, seed: seed);
        (PlantLooks Looks, PlantDna Dna)? best = null;
        while (plant.Days < Days && plant.LookAfter(1).Now.IsAlive)
        {
            var (looks, dna) = (plant.Look(), plant.ReadDna());
            if (looks is { IsDaylight: true, Droop: 0, Browning: 0, Flowers.Buds: 0 } && dna.State is { LeafSize: 1, LeavesFallen: 0 }
                && (best is null || SizeOf(dna).CompareTo(SizeOf(best.Value.Dna)) > 0))
            {
                best = (looks, dna);
            }
        }

        return best ?? throw new InvalidOperationException($"{code} was never healthy and in leaf.");

        static (double, double, double) SizeOf(PlantDna dna) => (dna.State.HeightCm, dna.State.Stems, dna.State.Nodes);
    }

    private static string FindContract()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "VirtualArboretum.slnx")))
            {
                return Path.Combine(folder.FullName, "contract");
            }
        }

        throw new DirectoryNotFoundException("The tests don't run inside the repository.");
    }
}
