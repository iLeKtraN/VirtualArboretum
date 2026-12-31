using VirtualArboretum.Environment.Fixed;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Tests.Genetics;
using VirtualArboretum.Tests.Shared;
using Climates = VirtualArboretum.Environment.World.Tests.Places;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>The ceiling of the greenhouse, and a plant that grows on after its first flower (ADR 0043), with a real SQL Server.</summary>
public class GreenhouseTests(TestDatabase database)
{
    private const double Ceiling = 20;

    // So low that an annual reaches it.
    private static readonly PlantWorld Low = new(
        [TestGenetics.Catalogue, TestGenetics.BreedingCatalogue, TestShrub.Catalogue, TestTree.Catalogue], [TestDatabase.Rules], compressionFactor: 9,
        new FixedEnvironment(new FixedEnvironmentSettings { HeadroomCentimetres = Ceiling }), TestDatabase.GardenRules with { Greenhouse = new GreenhouseRules(Ceiling) });

    private readonly TestClock _clock = new(new DateTimeOffset(2027, 6, 1, 8, 20, 0, TimeSpan.Zero));
    private PlantWorld _world = Low;

    [Fact]
    public async Task ATallPlantCanMoveOutButNotIn()
    {
        var gardener = await database.AddGardenerAsync();
        await new PlaceStore(database.ConnectionString).AddClimateAsync(Climates.Seattle.Place, Climates.Seattle.Climate, Token);
        await Store.SetPlaceAsync(gardener, Climates.Seattle.Place, Token);
        var inside = await PlantAsync(gardener, Spot.Greenhouse);
        var outside = await PlantAsync(gardener, Spot.Outdoors);
        await LiveAsync(gardener, days: 12);

        var (held, free) = ((await Store.CatchUpAsync(inside, Token))!, (await Store.CatchUpAsync(outside, Token))!);
        Assert.InRange(held.Looks.HeightCm, Ceiling - 0.1, Ceiling);
        Assert.True(free.Looks.HeightCm > Ceiling + 1);
        var notice = Assert.Single(await database.RowsAsync("SELECT title, body FROM dbo.notice WHERE gardener_id = @id AND kind_code = 'outgrowing';", ("@id", gardener)));
        Assert.Equal(["First annual is outgrowing the greenhouse", "There is room until it is 0.2 m tall. Then it gets no taller until you move it outdoors."], notice);

        // Neither by itself nor in exchange, whichever of the two is asked to move.
        var before = await PlacesAsync(gardener);
        Assert.Equal(new MoveResult(MoveOutcome.TooTall, null), await Store.MoveAsync(outside, Spot.Greenhouse, cancellationToken: Token));
        Assert.Equal(new MoveResult(MoveOutcome.TooTall, null), await Store.MoveAsync(outside, Spot.Greenhouse, 1, Token));
        Assert.Equal(new MoveResult(MoveOutcome.TooTall, null), await Store.MoveAsync(inside, Spot.Outdoors, 1, Token));
        Assert.Equal(before, await PlacesAsync(gardener));

        // Between places under the same sky there is nothing to fit under.
        Assert.Equal(MoveOutcome.Moved, (await Store.MoveAsync(outside, Spot.Outdoors, 5, Token)).Outcome);
        Assert.Equal(MoveOutcome.Moved, (await Store.MoveAsync(inside, Spot.Outdoors, cancellationToken: Token)).Outcome);
        await LiveAsync(gardener, days: 3);
        Assert.True((await Store.CatchUpAsync(inside, Token))!.Looks.HeightCm > Ceiling + 1);
        Assert.True((await Store.ReplayAsync(inside, Token))!.IsExact);
        Assert.True((await Store.ReplayAsync(outside, Token))!.IsExact);
    }

    // Its growth since its first flower is saved, so it doesn't matter how often it is looked at.
    [Fact]
    public async Task APlantThatGrowsOnIsSavedWithItsGrowth()
    {
        _world = TestDatabase.World;
        await database.AddFounderAsync("grows-on", TestTree.Genome);
        var gardener = await database.AddGardenerAsync();
        var plant = await PlantAsync(gardener, Spot.Greenhouse, "grows-on");
        await LiveAsync(gardener, days: 420);

        var visit = (await Store.CatchUpAsync(plant, Token))!;
        Assert.Equal(2, visit.Flowering);
        Assert.InRange(visit.Dna.State.Nodes, 12.1, 14);
        Assert.InRange(visit.Looks.HeightCm, 325, 480); // the tree itself is 7.4 to 8.6 m tall in the end
        var row = Assert.Single(await database.RowsAsync("SELECT height_seconds, node_seconds FROM dbo.plant WHERE public_id = @id;", ("@id", plant)));
        Assert.Equal((visit.Plant.HeightSeconds, visit.Plant.NodeSeconds), ((long)row[0], (long)row[1]));
        Assert.True((await Store.ReplayAsync(plant, Token))!.IsExact);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private PlantStore Store => new(database.ConnectionString, _world, _clock);

    private async Task<Guid> PlantAsync(long gardener, Spot spot, string founder = "annual-01") =>
        (await Store.PlantFounderAsync(gardener, founder, 0, spot: spot, cancellationToken: Token)).PublicId!.Value;

    private async Task LiveAsync(long gardener, int days)
    {
        for (var day = 0; day < days; day += 3)
        {
            await Store.CareForAllAsync(gardener, CareAction.Water, Guid.NewGuid(), Token);
            await Store.CareForAllAsync(gardener, CareAction.Feed, Guid.NewGuid(), Token);
            _clock.Now += TimeSpan.FromDays(3);
        }
    }

    private async Task<List<string>> PlacesAsync(long gardener) =>
        (await database.RowsAsync("SELECT CONCAT(public_id, place_code) FROM dbo.plant WHERE gardener_id = @id ORDER BY plant_id;", ("@id", gardener))).ConvertAll(row => (string)row[0]);
}
