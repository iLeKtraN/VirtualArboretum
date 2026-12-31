using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Plant.Core.Tests.Life;

/// <summary>Which flowers are left, and which can get pollen (ADR 0041).</summary>
public class FlowerHeadsTests
{
    [Fact]
    public void ACutLeavesTheHeadsWithAPod()
    {
        Assert.Equal([0, 2, 4], FlowerHeads.Left(3, pruned: 2, [0, 2]));
        Assert.Equal([0, 2, 4, 5], FlowerHeads.Left(4, pruned: 2, [0, 2]));
        Assert.Equal([2, 3], FlowerHeads.Left(2, pruned: 2, []));

        // One that gets a pod later wasn't cut, so nothing changes for the others.
        Assert.Equal([2, 3, 4], FlowerHeads.Left(3, pruned: 2, [3]));
    }

    [Theory]
    [InlineData(4.6, 0, new int[0], new[] { 0, 1, 2, 3 })] // the fifth is still opening
    [InlineData(4, 1.5, new int[0], new[] { 1, 2, 3 })]
    [InlineData(4, 1.4, new[] { 2 }, new[] { 1, 3 })]
    [InlineData(4, 4, new int[0], new[] { 3 })] // the youngest always counts
    [InlineData(4, 4, new[] { 3 }, new int[0])] // unless it bears a pod
    [InlineData(0, 0, new int[0], new int[0])]
    public void OnlyFreshFlowersWithoutAPodGetPollen(double opened, double spent, int[] withPod, int[] expected) =>
        Assert.Equal(expected, FlowerHeads.ForPollen(new FlowerLooks(6, opened, spent, 0, 0), withPod));

    [Theory]
    [InlineData(0.5, 0, new int[0], new int[0])]
    [InlineData(0.6, 4, new int[0], new[] { 0 })]
    [InlineData(1, 0, new int[0], new[] { 0, 1 })]
    [InlineData(1, 2, new int[0], new[] { 1 })]
    [InlineData(1, 0, new[] { 0 }, new[] { 1 })]
    public void TheBranchHasTwoFlowersOfItsOwn(double size, double spent, int[] withPod, int[] expected)
    {
        var looks = new TestLife().Live(20).Look();
        looks = looks with { Branch = new BranchLooks(size, looks.Plant), Flowers = new FlowerLooks(4, 4, spent, 0, 0) };
        Assert.Equal(expected, FlowerHeads.ForPollenOnBranch(looks, withPod));
        Assert.Empty(FlowerHeads.ForPollenOnBranch(looks with { Branch = new BranchLooks(size, null) }, withPod));
    }

    [Fact]
    public void ACutTakesOnlyTheSpentOnesWithoutAPod()
    {
        var life = new TestLife().Live(21, TestLife.WhenNeeded);
        var spent = (int)Math.Round(life.Look().Flowers.Spent);
        Assert.InRange(spent, 3, 8);

        Assert.Equal(spent, Cut([]));
        Assert.Equal(spent - 2, Cut([0, 2]));
        Assert.Equal(spent, Cut([spent])); // still fresh, so it wasn't in question
        Assert.Equal(1, Cut([.. Enumerable.Range(0, spent)])); // at least one, the next in age
        Assert.Equal(spent, Cut([0, 2], flowering: 2)); // pods of another flowering

        int Cut(int[] heads, int flowering = 1) => life.Advance(
            life.Now, life.Now.AsOf + StepGrid.Step,
            new CareEvent(life.Now.AsOf, CareAction.PruneSpentFlowers) { Pods = [.. heads.Select(head => new PodHead(flowering, head))] }).Checkpoint.PrunedHeads;
    }
}
