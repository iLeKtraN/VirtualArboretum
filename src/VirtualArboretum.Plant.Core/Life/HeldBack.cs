using System.Text.Json.Nodes;

namespace VirtualArboretum.Plant.Core.Life;

/// <summary>What the owner of a plant hasn't seen of it yet, and a visitor therefore can't see either (docs/spec/phase-4.md, Q1 C).</summary>
/// <param name="Traits">Hidden traits that have shown since the owner last looked, by their codes.</param>
/// <param name="Branch">Whether its mutated branch is as new.</param>
/// <param name="Flowers">Whether its flowers are. Then they are shown as buds, and no pod may be shown, which would tell of them.</param>
public sealed record HeldBack(IReadOnlyCollection<string> Traits, bool Branch, bool Flowers)
{
    private const string FlowersTwice = "RBL";

    // Glowing leaves, scent and flowers that open for the full moon.
    private static readonly string[] OnlyInTheDark = ["LUM", "NFR", "MNB"];

    /// <summary>
    /// Finds it from what has happened to the plant. Anything that it has without an event for it counts as unseen.
    /// </summary>
    /// <param name="plant">The plant now.</param>
    /// <param name="events">What happened in its life. Only finds, mutated branches and new stages matter.</param>
    /// <param name="seenAt">How the garden was when its owner last had it on the screen, or null if they never had.</param>
    /// <param name="seenInDarkAt">The same, while it was dark there.</param>
    public static HeldBack Find(PlantCheckpoint plant, IEnumerable<PlantEvent> events, DateTimeOffset? seenAt, DateTimeOffset? seenInDarkAt)
    {
        ArgumentNullException.ThrowIfNull(plant);
        ArgumentNullException.ThrowIfNull(events);

        var seen = new HashSet<string>();
        var (hasSeenBranch, hasSeenFlowers) = (false, false);
        foreach (var item in events)
        {
            var detail = JsonNode.Parse(item.Detail ?? "{}")!;
            switch (item.Kind)
            {
                case PlantEventKinds.TraitDiscovered when (string?)detail["trait"] is { } trait && WasSeen(item, OnlyInTheDark.Contains(trait) ? seenInDarkAt : seenAt):
                    seen.Add(trait);
                    break;
                case PlantEventKinds.SportArose:
                    hasSeenBranch |= WasSeen(item, seenAt);
                    break;
                case PlantEventKinds.StageChanged when (string?)detail["to"] == LifeStageCodes.ToCode(LifeStage.Flowering):
                    hasSeenFlowers |= WasSeen(item, seenAt);
                    break;
            }
        }

        string[] traits = [.. plant.State.DiscoveredTraits.Where(trait => !seen.Contains(trait))];
        return new HeldBack(traits, !hasSeenBranch, !hasSeenFlowers || traits.Contains(FlowersTwice));

        // An event has the time at which its hour began, and shows once that hour is over.
        static bool WasSeen(PlantEvent item, DateTimeOffset? at) => item.OccurredAt + StepGrid.Step <= at;
    }
}
