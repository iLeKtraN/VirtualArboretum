using System.Globalization;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// Where insects go (docs/spec/phase-3.md, F15). The garden's fixed seed, the hour and what is in flower decide it, so it comes out the same
/// whenever anyone looks.
/// </summary>
/// <param name="gardenSeed">The garden's hidden number.</param>
/// <param name="rules">How busy they are.</param>
internal sealed class Insects(long gardenSeed, InsectRules rules)
{
    private readonly RandomSource _random = new(gardenSeed);

    /// <summary>Whether they fly in an hour: by daylight, when it is warm and dry.</summary>
    public bool Fly(OutdoorEnvironment outdoors, DateTimeOffset hour)
    {
        var weather = outdoors.WeatherAt(hour);
        return (double)weather.Temperature >= rules.WarmFrom && weather.RainMillimetres == 0 && outdoors.Sample(hour).IsDaylight;
    }

    /// <summary>What an insect brings to a plant in an hour in which they fly. Null if none comes.</summary>
    /// <param name="hour">The start of the hour.</param>
    /// <param name="plant">A plant with an open flower outdoors.</param>
    /// <param name="open">All of those, this one included, by their number.</param>
    /// <param name="wild">How many wild plants are in flower whose pollen fits.</param>
    /// <param name="park">The same for the region's living park.</param>
    public InsectVisit? VisitTo(DateTimeOffset hour, OpenPlant plant, IReadOnlyList<OpenPlant> open, int wild = 0, int park = 0)
    {
        var step = StepOf(hour);
        if (Draw("visit") >= rules.VisitsPerHour)
        {
            return null;
        }

        var others = open.Where(other => other.Number != plant.Number).ToList();
        var (fromGarden, fromWild, fromPark) = (others.Count > 0 ? rules.GardenShare : 0, wild > 0 ? rules.WildShare : 0, park > 0 ? rules.ParkShare : 0);
        var source = Draw("own") * (rules.OwnPollenShare + fromGarden + fromWild + fromPark);
        var isToBranch = IsOnBranch(plant, "to_branch");
        if (fromPark > 0 && source >= rules.OwnPollenShare + fromGarden + fromWild)
        {
            return new InsectVisit(isToBranch, null, IsFromBranch: false, wild + _random.NextIndex(step, Purpose("park"), park));
        }

        if (fromWild > 0 && source >= rules.OwnPollenShare + fromGarden)
        {
            return new InsectVisit(isToBranch, null, IsFromBranch: false, _random.NextIndex(step, Purpose("wild"), wild));
        }

        var giver = fromGarden == 0 || source < rules.OwnPollenShare ? plant : others[_random.NextIndex(step, Purpose("giver"), others.Count)];
        return new InsectVisit(isToBranch, giver, IsOnBranch(giver, "from_branch"));

        bool IsOnBranch(OpenPlant on, string what) => on.HasOpenBranch && (!on.HasOpenFlower || Draw(what) < rules.BranchShare);

        double Draw(string what) => _random.NextUnit(step, Purpose(what));

        string Purpose(string what) => PurposeOf(what, plant.Number);
    }

    /// <summary>Which of the flowers that can get pollen the visit is to.</summary>
    /// <param name="hour">The start of the hour.</param>
    /// <param name="plantNumber">The plant that is visited.</param>
    /// <param name="heads">The flowers' numbers.</param>
    public int ChooseFlower(DateTimeOffset hour, int plantNumber, IReadOnlyList<int> heads) => heads[_random.NextIndex(StepOf(hour), PurposeOf("flower", plantNumber), heads.Count)];

    /// <summary>The hidden number of a pod that nobody made by hand.</summary>
    /// <param name="hour">When the pollen came.</param>
    /// <param name="plantNumber">The plant that bears it.</param>
    public long PodSeed(DateTimeOffset hour, int plantNumber)
    {
        var step = StepOf(hour);
        return ((long)_random.NextIndex(step, PurposeOf("pod.high", plantNumber), int.MaxValue) << 32)
            | (uint)_random.NextIndex(step, PurposeOf("pod.low", plantNumber), int.MaxValue);
    }

    private static long StepOf(DateTimeOffset hour) => (hour - DateTimeOffset.UnixEpoch).Ticks / StepGrid.Step.Ticks;

    private static string PurposeOf(string what, int plantNumber) => string.Create(CultureInfo.InvariantCulture, $"insects.{what}.{plantNumber}");
}

/// <summary>A plant that is in flower in some hour.</summary>
/// <param name="Number">Which of the garden's plants it is, by the order they were planted in. Stays the same for good.</param>
/// <param name="HasOpenFlower">Whether the plant's own flowers are open. If not, those of its branch are.</param>
/// <param name="HasOpenBranch">Whether its mutated branch has an open flower.</param>
internal sealed record OpenPlant(int Number, bool HasOpenFlower, bool HasOpenBranch);

/// <summary>Pollen that an insect brings.</summary>
/// <param name="IsToBranch">Whether it comes to the plant's mutated branch.</param>
/// <param name="From">The plant it is from, which can be the same one, or null if it is from outside the garden.</param>
/// <param name="IsFromBranch">Whether it is from that plant's mutated branch.</param>
/// <param name="Outside">Which of the plants outside it is from, from 0, if it is: first the wild ones, then those of the living park.</param>
internal sealed record InsectVisit(bool IsToBranch, OpenPlant? From, bool IsFromBranch, int Outside = 0);
