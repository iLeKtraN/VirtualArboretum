using System.Text.Json;
using System.Text.Json.Nodes;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// How care is stored in <c>care_event</c>: an action code and, for a prune, parameters naming the target (ADR 0008).
/// </summary>
internal static class CareCodes
{
    private const string Prune = "prune";

    private static readonly (CareAction Action, string Code, string? Target)[] Codes =
    [
        (CareAction.Water, "water", null),
        (CareAction.Feed, "feed", null),
        (CareAction.PruneSpentFlowers, Prune, "spent_flowers"),
        (CareAction.PruneDamage, Prune, "damaged"),
        (CareAction.PruneSport, Prune, SportBranch.OnlyKey),
        (CareAction.Touch, "touch", null),
    ];

    /// <summary>Every action code, for comparing with <c>care_action</c>.</summary>
    public static IEnumerable<string> All => Codes.Select(entry => entry.Code).Distinct();

    public static (string Code, string? Parameters) Write(CareAction action)
    {
        var (_, code, target) = Codes.First(entry => entry.Action == action);
        return (code, target is null ? null : new JsonObject { ["target"] = target }.ToJsonString());
    }

    public static CareAction Read(string code, string? parameters)
    {
        string? target = null;
        if (parameters is not null)
        {
            using var json = JsonDocument.Parse(parameters);
            target = json.RootElement.GetProperty("target").GetString();
        }

        foreach (var entry in Codes)
        {
            if (entry.Code == code && entry.Target == target)
            {
                return entry.Action;
            }
        }

        throw new FormatException($"Unknown care action '{code}' with target '{target}'.");
    }
}
