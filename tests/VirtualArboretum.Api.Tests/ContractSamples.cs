using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace VirtualArboretum.Api.Tests;

/// <summary>
/// The sample answers in <c>contract/samples/</c>, which both teams check: this side that the API still answers so, and the
/// page's typecheck that <c>api.ts</c> describes them (ADR 0038). Set VIRTUALARBORETUM_WRITE_SAMPLES to write them anew.
/// </summary>
internal static partial class ContractSamples
{
    private static readonly bool IsWriting = System.Environment.GetEnvironmentVariable("VIRTUALARBORETUM_WRITE_SAMPLES") is { Length: > 0 };
    private static readonly JsonSerializerOptions Readable = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, NewLine = "\n" };

    /// <summary>Checks one file of answers.</summary>
    /// <param name="file">The file's name without its ending.</param>
    /// <param name="answers">The answers, each with a name, the type it has in <c>api.ts</c> and what it shows.</param>
    public static void Check(string file, params (string Name, string Type, string Shows, JsonNode Answer)[] answers)
    {
        var path = Path.Combine(FindFolder(), $"{file}.ts");
        var text = Write(answers);
        if (IsWriting)
        {
            File.WriteAllText(path, text);
        }

        Assert.True(File.Exists(path), $"{path} is missing.");
        Assert.Equal(File.ReadAllText(path).ReplaceLineEndings("\n"), text);
    }

    private static string Write((string Name, string Type, string Shows, JsonNode Answer)[] answers)
    {
        var text = new StringBuilder("// Real answers of the API, written by the back end's tests. Don't edit this file: see contract/README.md.\n");
        var types = answers.Select(answer => answer.Type.Split('[')[0]).Distinct().Order(StringComparer.Ordinal);
        text.Append($"import type {{ {string.Join(", ", types)} }} from '../../web/src/page/api';\n");
        foreach (var (name, type, shows, answer) in answers)
        {
            text.Append($"\n/** {shows} */\nexport const {name} = {answer.ToJsonString(Readable)} satisfies {type};\n");
        }

        // Ids are new in every run, so they are numbered in the order they appear.
        var ids = new Dictionary<string, string>();
        return Id().Replace(text.ToString(), match =>
        {
            ids.TryAdd(match.Value, $"00000000-0000-4000-8000-{ids.Count + 1:D12}");
            return ids[match.Value];
        });
    }

    private static string FindFolder()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "VirtualArboretum.slnx")))
            {
                return Path.Combine(folder.FullName, "contract", "samples");
            }
        }

        throw new DirectoryNotFoundException("The tests don't run inside the repository.");
    }

    [GeneratedRegex("[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}")]
    private static partial Regex Id();
}
