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
    public InsectVisit? VisitTo(DateTimeOffset hour, OpenPlant plant, IReadOnlyList<OpenPlant> open)
    {
        var step = StepOf(hour);
        if (Draw("visit") >= rules.VisitsPerHour)
        {
            return null;
        }

        var others = open.Where(other => other.Number != plant.Number).ToList();
        var giver = others.Count == 0 || Draw("own") < rules.OwnPollenShare
            ? plant
            : others[_random.NextIndex(step, Purpose("giver"), others.Count)];
        return new InsectVisit(
            IsOnBranch(plant, "to_branch"), giver, IsOnBranch(giver, "from_branch"));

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
/// <param name="From">The plant it is from, which can be the same one.</param>
/// <param name="IsFromBranch">Whether it is from that plant's mutated branch.</param>
internal sealed record InsectVisit(bool IsToBranch, OpenPlant From, bool IsFromBranch);
