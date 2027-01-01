using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>The one gardener of Phase 1.</summary>
internal sealed class Gardener(GardenStore garden, SeedStore seeds, PlantStore plants, FindStore finds)
{
    /// <summary>Their row in the database, known once the program has started.</summary>
    public long Id { get; set; }

    /// <summary>Checks the database and finds the gardener.</summary>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await garden.CheckDatabaseAsync(cancellationToken);
        await seeds.CheckDatabaseAsync(cancellationToken);
        await finds.CheckDatabaseAsync(cancellationToken);
        await plants.GiveEarlierPlantsTheirPodAsync(cancellationToken);
        Id = await garden.GetOrAddGardenerAsync(cancellationToken);
    }
}
