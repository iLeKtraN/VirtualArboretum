using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core;
using VirtualArboretum.Plant.Core.Life;
using VirtualArboretum.Plant.Core.Rules;
using VirtualArboretum.Plant.Core.State;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// Settles the garden at the start of a day: what each place and the plant on it get from those around it (ADR 0044, Decision 10). Each plant
/// then lives the day alone. Nothing is read or saved here, so the same garden always gives the same day.
/// </summary>
/// <param name="rules">The soil's numbers.</param>
/// <param name="needs">How fast a plant's place dries and how much rain fills it.</param>
internal sealed class SoilDays(SoilRules rules, NeedRules needs)
{
    /// <summary>The places outdoors, two rows of four.</summary>
    public const int Places = 8;

    private const int InRow = Places / 2;

    /// <summary>A place on its first day (E6).</summary>
    public SoilPlace Start(DateTimeOffset at) => new(Moisture: 1, at, rules.Food.AtStart, Leaves: 0, DryingShare: 1);

    /// <summary>Ends one day and begins the next.</summary>
    /// <param name="soil">The soil of every place, in order.</param>
    /// <param name="plants">What stands there. Those alive have lived up to this moment.</param>
    /// <param name="previous">When the day that ends started, or null if this is the first one.</param>
    /// <param name="at">When the new one starts.</param>
    /// <param name="outdoors">The weather there.</param>
    /// <returns>The soil, and what each living plant gets.</returns>
    public (SoilPlace[] Soil, PlantDay?[] Days) Turn(
        IReadOnlyList<SoilPlace> soil, IReadOnlyList<SoilPlant?> plants, DateTimeOffset? previous, DateTimeOffset at, OutdoorEnvironment outdoors)
    {
        var places = soil.ToArray();
        var kept = new double[Places];
        var isWarm = outdoors.Sample(at - TimeSpan.FromHours(12)).GrowthPermitted;
        for (var index = 0; index < Places; index++)
        {
            places[index] = Rot(DryOut(WithMoistureOf(places[index], plants[index]), at, outdoors), isWarm);
        }

        for (var index = 0; index < Places; index++)
        {
            kept[index] = Shed(places, index, plants[index], soil[index], previous);
        }

        return Begin(places, plants, kept, at, outdoors);
    }

    /// <summary>What is left of a place when its plant is taken out or moved away (E3, E5, E14).</summary>
    public SoilPlace[] Leave(IReadOnlyList<SoilPlace> soil, int index, SoilPlant plant, DateTimeOffset? previous)
    {
        var places = soil.ToArray();
        places[index] = WithMoistureOf(places[index], plant);
        if (!plant.Checkpoint.IsAlive)
        {
            Shed(places, index, plant, soil[index], previous);
        }

        return places;
    }

    /// <summary>An empty place, or one with a dead plant, after the weather up to an hour.</summary>
    public SoilPlace DryOut(SoilPlace place, DateTimeOffset to, OutdoorEnvironment outdoors)
    {
        var moisture = place.Moisture;
        for (var hour = place.MoistureAt; hour < to; hour += StepGrid.Step)
        {
            var weather = outdoors.Sample(hour);
            moisture = Math.Max(0, moisture - (needs.Drying.Base * rules.EmptyPlaceDrying * weather.Evaporation * place.DryingShare * StepGrid.Step.TotalDays));
            if (moisture < 1 && needs.Rain is { } rain)
            {
                moisture = Math.Min(1, moisture + (rain.FillPerMillimetre * weather.RainMillimetres));
            }
        }

        return to > place.MoistureAt ? place with { Moisture = PlantState.Round(moisture), MoistureAt = to } : place;
    }

    // A plant's meter is the moisture of its place for as long as it lives. A dead one's counts from when it died, unless that is already settled.
    private static SoilPlace WithMoistureOf(SoilPlace place, SoilPlant? plant) =>
        plant is { Checkpoint: var lived } && lived.AsOf > place.MoistureAt ? place with { Moisture = lived.State.Needs.Hydration, MoistureAt = lived.AsOf } : place;

    /// <summary>Seeds that have rotted become a little food, for the whole garden.</summary>
    public static SoilPlace[] RotSeeds(IReadOnlyList<SoilPlace> soil, double food) =>
        [.. soil.Select(place => place with { Leaves = PlantState.Round(place.Leaves + (food / soil.Count)) })];

    private SoilPlace Rot(SoilPlace place, bool isWarm)
    {
        var rotted = isWarm ? place.Leaves * (1 - Math.Pow(0.5, 1 / rules.Leaves.HalfLifeDays)) : 0;
        return place with { Leaves = PlantState.Round(place.Leaves - rotted), Food = PlantState.Round(Math.Min(rules.Food.Most, place.Food + rotted)) };
    }

    // What falls from a plant since the day before, on its own place and its neighbours. Returns the food that it still holds.
    private double Shed(SoilPlace[] places, int index, SoilPlant? plant, SoilPlace before, DateTimeOffset? previous)
    {
        if (plant is not { LastDay: { } last, Checkpoint: var lived } || (!lived.IsAlive && lived.AsOf <= before.MoistureAt))
        {
            return 0;
        }

        var (holds, falls) = (last.FoodKept, 0.0);
        if (last.Since == previous)
        {
            var taken = plant.Life.FoodTakenIn(lived.BiologicalAgeSeconds - last.BiologicalAgeSeconds);
            falls = taken * rules.Leaves.ShedDaily;
            holds += taken - falls;
        }

        if (lived.State.Dormancy is { Reason: DormancyReason.Winter } sleep && sleep.Since >= previous)
        {
            var leaves = Math.Min(holds, rules.Leaves.MostInAutumn) * rules.Leaves.ShedInAutumn;
            (holds, falls) = (holds - leaves, falls + leaves);
        }

        if (!lived.IsAlive)
        {
            (holds, falls) = (0, falls + Math.Min(holds, rules.Leaves.MostAtDeath));
        }

        falls *= rules.Leaves.Returned;
        Drop(index, falls * rules.Leaves.OnOwnPlace);
        int[] beside = [.. Enumerable.Range(0, Places).Where(other => IsBeside(index, other))];
        foreach (var other in beside)
        {
            Drop(other, falls * (1 - rules.Leaves.OnOwnPlace) / beside.Length);
        }

        return PlantState.Round(holds);

        void Drop(int place, double amount) => places[place] = places[place] with { Leaves = PlantState.Round(places[place].Leaves + amount) };
    }

    private (SoilPlace[] Soil, PlantDay?[] Days) Begin(
        SoilPlace[] places, IReadOnlyList<SoilPlant?> plants, double[] kept, DateTimeOffset at, OutdoorEnvironment outdoors)
    {
        // A seed that waits for its season takes no part: nothing touches it until then.
        var maySprout = outdoors.Sample(at).SeedsMaySprout;
        var living = plants.Select(plant => plant is { Checkpoint.IsAlive: true } ? plant : null).ToArray();
        var rests = living.Select(plant => plant is { Checkpoint.Stage: LifeStage.Seed } && !maySprout).ToArray();
        var heights = living.Select((plant, index) => plant is null || rests[index] ? 0 : plant.Life.Look(plant.Checkpoint, at, outdoors).HeightCm).ToArray();
        var flows = Enumerable.Range(0, Places).Select(Flow).ToArray();

        var soil = new SoilPlace[Places];
        var days = new PlantDay?[Places];
        for (var index = 0; index < Places; index++)
        {
            var place = places[index];
            var drying = PlantState.Round(DryingOf(index));
            var food = 0.0;
            if (living[index] is { } plant)
            {
                var (state, stage) = (plant.Checkpoint.State, plant.Checkpoint.Stage);
                food = state.Dormancy is null && stage > LifeStage.Seed
                    ? PlantState.Round(Math.Clamp(1 - state.Needs.Nutrients, 0, Math.Min(place.Food, rules.Food.MostPerDay)))
                    : 0;
                days[index] = new PlantDay(at, drying, food, flows[index], plant.Checkpoint.BiologicalAgeSeconds, kept[index], StressedBeside(index));
            }

            soil[index] = place with
            {
                Moisture = PlantState.Round(Math.Max(0, place.Moisture + flows[index])),
                Food = PlantState.Round(place.Food - food),
                DryingShare = drying,
            };
        }

        return (soil, days);

        // By how it stands as the day begins, so that it doesn't matter who looked at it in between (E13).
        long? StressedBeside(int index) => Enumerable.Range(0, Places)
            .Where(other => IsBeside(index, other) && living[other]?.Checkpoint.State is { Dormancy: null, Condition.Band: >= ConditionBand.Stressed })
            .Select(other => (long?)living[other]!.Id).FirstOrDefault();

        double Flow(int index) => rests[index] ? 0 : PlantState.Round(Enumerable.Range(0, Places)
            .Where(other => other != index && !rests[other])
            .Sum(other => Share(index, other) * (Given(other) - Given(index))));

        double Share(int index, int other) =>
            IsBeside(index, other) ? rules.Sharing.SharePerDay : IsAcrossCorner(index, other) ? rules.Sharing.SharePerDay * rules.Sharing.AcrossCorner : 0;

        double Given(int index) => Math.Max(places[index].Moisture, rules.Sharing.HeldBack);

        double DryingOf(int index)
        {
            var height = heights[index];
            var shade = Enumerable.Range(0, Places)
                .Where(other => IsBeside(index, other) && heights[other] > height && living[other]!.Checkpoint.State.Dormancy is null)
                .Sum(other => Math.Min(1, heights[other] / rules.Shade.FullFromCm));
            var roots = living[index] is { } plant ? plant.Life.Woodiness * Math.Min(1, height / rules.Roots.FullFromCm) : 0;
            return (1 - (rules.Shade.Most * Math.Min(1, shade)))
                * (1 - (rules.Cover.Most * CoverOf(places[index])))
                * (1 - (rules.Roots.Most * roots));
        }
    }

    /// <summary>How much of the ground fallen leaves cover, from 0 to 1.</summary>
    public double CoverOf(SoilPlace place) => Math.Min(1, place.Leaves / rules.Cover.FullFrom);

    private static (int Row, int Column) PositionOf(int index) => (index / InRow, index % InRow);

    // Side by side, or one behind the other.
    private static bool IsBeside(int one, int other) => DistanceOf(one, other) is (0, 1) or (1, 0);

    private static bool IsAcrossCorner(int one, int other) => DistanceOf(one, other) is (1, 1);

    private static (int Rows, int Columns) DistanceOf(int one, int other)
    {
        var (from, to) = (PositionOf(one), PositionOf(other));
        return (Math.Abs(from.Row - to.Row), Math.Abs(from.Column - to.Column));
    }
}

/// <summary>The soil of a place outdoors.</summary>
/// <param name="Moisture">As a plant's water meter. While a living plant stands there, that counts instead.</param>
/// <param name="MoistureAt">Up to when that is worked out.</param>
/// <param name="Food">In full food meters of a plant.</param>
/// <param name="Leaves">Fallen ones, as the food that they turn into.</param>
/// <param name="DryingShare">How fast it dries today, against one without shade, leaves and roots.</param>
/// <param name="SeedsComeUp">Whether the gardener lets seeds come up there. Saved apart from the rest.</param>
internal sealed record SoilPlace(double Moisture, DateTimeOffset MoistureAt, double Food, double Leaves, double DryingShare, bool SeedsComeUp = true);

/// <summary>A plant as the soil sees it.</summary>
/// <param name="Life">Its life.</param>
/// <param name="Checkpoint">As it is now, or as it died.</param>
/// <param name="LastDay">What it got the last time that a day began while it was outdoors, or null if that never happened.</param>
/// <param name="Id">Its number in the database.</param>
internal sealed record SoilPlant(PlantLife Life, PlantCheckpoint Checkpoint, PlantDay? LastDay, long Id = 0);

/// <summary>What a plant got from its garden on one day, and how it stood then. It is kept for good, for replays (ADR 0044, Decision 11).</summary>
/// <param name="Since">When the day started.</param>
/// <param name="DryingShare">How fast its place dried.</param>
/// <param name="Food">What the soil gave it, in the first hour.</param>
/// <param name="Water">What its neighbours gave it in the first hour, or below 0 what it gave them.</param>
/// <param name="BiologicalAgeSeconds">How old it was.</param>
/// <param name="FoodKept">The food that it took outdoors and hasn't given back.</param>
/// <param name="StressedNeighbour">The id of a plant right beside it that was stressed or worse then, or null.</param>
internal sealed record PlantDay(
    DateTimeOffset Since, double DryingShare, double Food, double Water, long BiologicalAgeSeconds, double FoodKept, long? StressedNeighbour = null);
