using VirtualArboretum.Persistence.SqlServer;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Api;

/// <summary>A plant's life worked out again, in the garden or past (ADR 0028).</summary>
/// <param name="Moments">What could be seen, oldest first.</param>
/// <param name="Pods">Every pod it bore, in the order the pollen came. One counts for the moments of its flowering from when the pollen came.</param>
/// <param name="IsExact">Whether it ends just like the plant that was saved.</param>
internal sealed record ReplayView(IReadOnlyList<PlantMoment> Moments, IReadOnlyList<ReplayPodView> Pods, bool IsExact);

/// <summary>A pod in a replay: only what it takes to know which flowers were left (request 0006).</summary>
/// <param name="Flowering">In which of the plant's flowerings the pollen came, from 1.</param>
/// <param name="PollinatedAt">When.</param>
/// <param name="Flower">The flower that it grew on, or null for a pod from before that was kept.</param>
internal sealed record ReplayPodView(int Flowering, DateTimeOffset PollinatedAt, FlowerView? Flower)
{
    public static ReplayPodView Create(PodThen pod) =>
        new(pod.Flowering, pod.PollinatedAt, pod.Site.Head is { } head ? new FlowerView(pod.Site.IsOnBranch, head) : null);
}
