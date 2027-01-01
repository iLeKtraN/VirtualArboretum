using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>Who sent the request. There is one for each request, known once its cookie has been checked (<see cref="SignIn"/>).</summary>
internal sealed class Gardener
{
    private Account? _account;

    /// <summary>Their row in the database.</summary>
    /// <exception cref="InvalidOperationException">Nobody is signed in.</exception>
    public long Id => Account.GardenerId;

    /// <summary>How they sign in.</summary>
    /// <exception cref="InvalidOperationException">Nobody is signed in.</exception>
    public Account Account => _account ?? throw new InvalidOperationException("Nobody is signed in.");

    /// <summary>Says who it is.</summary>
    public void Is(Account account) => _account = account;
}

/// <summary>What has to be right before the program serves anybody.</summary>
internal sealed class Opening(GardenStore garden, SeedStore seeds, PlantStore plants, FindStore finds, AccountStore accounts, RemovedGardens removed)
{
    /// <summary>Checks the database, gives the first gardener an account, and removes again whoever a restored backup brought back.</summary>
    /// <param name="passwordHash">The first gardener's. Asked for only while they have no account.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    public async Task StartAsync(Func<string> passwordHash, CancellationToken cancellationToken)
    {
        await garden.CheckDatabaseAsync(cancellationToken);
        await seeds.CheckDatabaseAsync(cancellationToken);
        await finds.CheckDatabaseAsync(cancellationToken);
        await plants.GiveEarlierPlantsTheirPodAsync(cancellationToken);
        await accounts.EnsureKeeperAsync(await garden.GetOrAddGardenerAsync(cancellationToken), passwordHash, cancellationToken);
        await removed.RemoveAgainAsync(cancellationToken);
    }
}
