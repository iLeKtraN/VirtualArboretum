namespace VirtualArboretum.Plant.Core.Life;

/// <summary>
/// Which flowers a plant has. They are numbered from 0 in each flowering, and a cut takes the oldest that bear no pod, so the
/// counts and the pods say which are left (ADR 0041; contract/plant-language.md, "Which tip bears which head").
/// </summary>
public static class FlowerHeads
{
    private const double HalfWithered = 0.5;

    /// <summary>The numbers of the heads that are left, oldest first.</summary>
    /// <param name="count">How many there are.</param>
    /// <param name="pruned">How many were cut in this flowering.</param>
    /// <param name="withPod">The plant's own heads that bear a pod from this flowering.</param>
    public static IReadOnlyList<int> Left(int count, int pruned, IReadOnlyCollection<int> withPod)
    {
        ArgumentNullException.ThrowIfNull(withPod);
        var left = new List<int>();
        for (var head = 0; left.Count < count; head++)
        {
            if (pruned > 0 && !withPod.Contains(head))
            {
                pruned--;
            }
            else
            {
                left.Add(head);
            }
        }

        return left;
    }

    /// <summary>The plant's own flowers that are open, withered or not, oldest first.</summary>
    /// <param name="flowers">What can be seen of its flowers.</param>
    /// <param name="withPod">As for <see cref="Left"/>.</param>
    public static IReadOnlyList<int> Open(FlowerLooks flowers, IReadOnlyCollection<int> withPod)
    {
        ArgumentNullException.ThrowIfNull(flowers);
        return Left(flowers.Opened > 0 ? Math.Max(1, (int)flowers.Opened) : 0, flowers.Pruned, withPod);
    }

    /// <summary>
    /// The plant's own flowers that can get pollen: open, not more withered than not, and without a pod. The youngest one counts even when it
    /// withers (T1).
    /// </summary>
    /// <param name="flowers">What can be seen of its flowers.</param>
    /// <param name="withPod">As for <see cref="Left"/>.</param>
    public static IReadOnlyList<int> ForPollen(FlowerLooks flowers, IReadOnlyCollection<int> withPod)
    {
        var open = Open(flowers, withPod);
        return [.. open.Where((head, place) => (flowers.Spent - place <= HalfWithered || place == open.Count - 1) && !withPod.Contains(head))];
    }

    /// <summary>The same for the two flowers of the mutated branch, which open one after the other as it grows and are never cut (T3).</summary>
    /// <param name="looks">What can be seen of the plant.</param>
    /// <param name="withPod">The branch's heads that bear a pod from this flowering.</param>
    public static IReadOnlyList<int> ForPollenOnBranch(PlantLooks looks, IReadOnlyCollection<int> withPod)
    {
        ArgumentNullException.ThrowIfNull(looks);
        ArgumentNullException.ThrowIfNull(withPod);
        if (looks is not { Branch: { Size: > 0.5, Part: not null } branch, Flowers: { Opened: > 0 } flowers })
        {
            return [];
        }

        var youngest = branch.Size > 0.7 ? 1 : 0;
        var isFirstWithered = 2 * flowers.Spent / flowers.Opened > HalfWithered;
        return [.. Enumerable.Range(0, youngest + 1).Where(head => (head == youngest || !isFirstWithered) && !withPod.Contains(head))];
    }
}

/// <summary>One of the plant's own flowers that bears a pod.</summary>
/// <param name="Flowering">In which of the plant's flowerings, from 1.</param>
/// <param name="Head">The flower's number in it, from 0.</param>
public sealed record PodHead(int Flowering, int Head);
