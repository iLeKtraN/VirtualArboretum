using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Tests.Shared;
using Climates = VirtualArboretum.Environment.World.Tests.Places;

namespace VirtualArboretum.Persistence.SqlServer.Tests;

/// <summary>Seeds taken home from the wild and sown (docs/spec/phase-4.md, M7 to M10), with a real SQL Server.</summary>
public class FindStoreTests(TestDatabase database)
{
    private readonly TestClock _clock = new(new DateTimeOffset(2027, 6, 9, 15, 0, 0, TimeSpan.Zero)); // a Wednesday

    // M7.
    [Fact]
    public async Task ThreeSeedsAWeekComeHome()
    {
        var gardener = await database.AddGardenerAsync();
        await Finds.CheckDatabaseAsync(Token);
        Assert.Null(await Finds.LookAroundAsync(gardener, Token));
        Assert.Equal(FindingOutcome.NoOpenRegion, await TakeAsync(gardener, new DateOnly(2027, 6, 7), 1));

        await LiveInAsync(gardener, "Seattle");
        var wild = (await Finds.LookAroundAsync(gardener, Token))!;
        Assert.Equal((new DateOnly(2027, 6, 7), 3), (wild.Week, wild.FindsLeft));
        Assert.Equal(FindingOutcome.NoSuchPlant, await TakeAsync(gardener, wild.Week, 99));
        Assert.Equal(FindingOutcome.WeekIsOver, await TakeAsync(gardener, wild.Week.AddDays(-7), 1));

        // Five taps at once, one of them twice.
        var outcomes = await Task.WhenAll(new[] { 1, 2, 2, 20, 24 }.Select(number => TakeAsync(gardener, wild.Week, number)));
        Assert.Equal(1, outcomes.Count(outcome => outcome == FindingOutcome.NoneLeft));
        wild = (await Finds.LookAroundAsync(gardener, Token))!;
        Assert.Equal((0, 3), (wild.FindsLeft, wild.Plants.Count(plant => plant.IsTaken)));

        // Taking one again is no fourth, and the drawer says where each is from.
        var taken = wild.Plants.First(plant => plant.IsTaken);
        Assert.Equal(FindingOutcome.Taken, await TakeAsync(gardener, wild.Week, taken.Number));
        var drawer = await Finds.ListInDrawerAsync(gardener, Token);
        Assert.Equal(3, drawer.Count);
        Assert.All(drawer, find => Assert.Equal(("Seattle", _clock.Now), (find.Found.Region, find.Found.At)));
        Assert.Contains(drawer, find => find.Kind == taken.Kind && find.Found.Park == taken.Park?.Name);

        // Somebody else loses nothing by it, and sees the same plants.
        var other = await database.AddGardenerAsync();
        await LiveInAsync(other, "Seattle");
        var theirs = (await Finds.LookAroundAsync(other, Token))!;
        Assert.Equal(wild.Plants.Select(plant => plant.Looks), theirs.Plants.Select(plant => plant.Looks));
        Assert.Equal(3, theirs.FindsLeft);

        // M10: another place counts at once, and those three still count.
        await LiveInAsync(gardener, "San Diego");
        var south = (await Finds.LookAroundAsync(gardener, Token))!;
        Assert.Equal((0, 0), (south.FindsLeft, south.Plants.Count(plant => plant.IsTaken)));
        Assert.Equal(FindingOutcome.NoneLeft, await TakeAsync(gardener, south.Week, 1));

        // Next Monday there are three more, not six.
        _clock.Now = south.Region.StartOf(south.Week.AddDays(7));
        Assert.Equal(3, (await Finds.LookAroundAsync(gardener, Token))!.FindsLeft);
        Assert.Equal(FindingOutcome.Taken, await TakeAsync(gardener, south.Week.AddDays(7), 1));
        Assert.Equal(4, (await Finds.ListInDrawerAsync(gardener, Token)).Count);
    }

    // M7 and X4.
    [Fact]
    public async Task AFindIsSownAndStartsAFamily()
    {
        var gardener = await database.AddGardenerAsync();
        await LiveInAsync(gardener, "Seattle");
        var wild = (await Finds.LookAroundAsync(gardener, Token))!;
        var chosen = wild.Plants.First(plant => plant.Kind!.Code is "annual-01" or "annual-02" or "annual-03" && plant.Park is not null);
        await TakeAsync(gardener, wild.Week, chosen.Number);
        var find = Assert.Single(await Finds.ListInDrawerAsync(gardener, Token));

        // Only its finder can sow it, and once.
        Assert.Equal(PlantingOutcome.NotInDrawer, (await Store.PlantFoundAsync(await database.AddGardenerAsync(), find.Id, 1, cancellationToken: Token)).Outcome);
        var plant = (await Store.PlantFoundAsync(gardener, find.Id, 1, cancellationToken: Token)).PublicId!.Value;
        Assert.Equal(PlantingOutcome.NotInDrawer, (await Store.PlantFoundAsync(gardener, find.Id, 2, cancellationToken: Token)).Outcome);
        Assert.Empty(await Finds.ListInDrawerAsync(gardener, Token));

        // Its kind is known, and its flowers aren't.
        var summary = (await Garden.FindPlantAsync(gardener, plant, Token))!;
        Assert.Equal((0, chosen.Kind, false), (summary.Kind.Generation, summary.Kind.Pure, summary.IsFromShelf));
        Assert.Equal(new FoundAt("Seattle", chosen.Park!.Name, _clock.Now), summary.Found);
        Assert.Contains(GuessKind.FlowerColour, await new GuessStore(database.ConnectionString, Store, TestDatabase.World, _clock).ListQuestionsAsync(gardener, plant, Token));

        // It lives, and its offspring is of the same kind.
        for (var step = 0; (await Store.CatchUpAsync(plant, Token))!.Plant.Stage < LifeStage.Seeding; step++)
        {
            Assert.True(step < 120);
            await Store.CareForAllAsync(gardener, CareAction.Water, Guid.NewGuid(), Token);
            await Store.CareForAllAsync(gardener, CareAction.Feed, Guid.NewGuid(), Token);
            _clock.Now += TimeSpan.FromHours(8);
        }

        var pod = (await Garden.ListPodsAsync(gardener, plant, Token))[plant].First();
        _clock.Now += TimeSpan.FromDays(10);
        await Store.CatchUpAsync(plant, Token);
        Assert.Equal(KeepingOutcome.Kept, await Store.KeepSeedsAsync(gardener, plant, pod.Id, [1], Token));
        var child = (await Store.PlantBredAsync(gardener, pod.Id, 3, cancellationToken: Token)).PublicId!.Value;
        Assert.Equal((1, chosen.Kind), ((await Garden.FindPlantAsync(gardener, child, Token))!.Kind.Generation, (await Garden.FindPlantAsync(gardener, child, Token))!.Kind.Pure));

        var herbarium = new Herbarium(database.ConnectionString, Garden, Store, TestDatabase.World);
        var family = (await new Families(database.ConnectionString, Garden, herbarium, TestDatabase.World, _clock).ReadAsync(gardener, child, Token))!;
        Assert.Equal(summary.Found, family.Plants.Single(relative => relative.Plant.PublicId == plant).Plant.Found);
        Assert.Contains(await herbarium.ReadAsync(gardener, Token), specimen => specimen.Finding.Group == SpecimenGroup.Kind && specimen.Finding.Code == chosen.Kind!.Code);
        Assert.True((await Store.ReplayAsync(plant, Token))!.IsExact);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private FindStore Finds => new(database.ConnectionString, TestDatabase.World, WildFloraTests.Populations, new OpenRegions(WildFloraTests.Regions), _clock, Store);

    private PlantStore Store => new(database.ConnectionString, TestDatabase.World, _clock);

    private GardenStore Garden => new(database.ConnectionString);

    private Task<FindingOutcome> TakeAsync(long gardener, DateOnly week, int number) => Finds.TakeAsync(gardener, week, number, Token);

    // At the region's best-known park. The climate doesn't matter here.
    private async Task LiveInAsync(long gardener, string name)
    {
        var park = WildFloraTests.Regions.Single(region => region.Name == name).In(new DateOnly(2027, 6, 7))[0];
        var hexagon = Region.HexagonAt(park.Latitude, park.Longitude);
        await new PlaceStore(database.ConnectionString).AddClimateAsync(hexagon, Climates.Seattle.Climate, Token);
        await Store.SetPlaceAsync(gardener, hexagon, Token);
    }
}
