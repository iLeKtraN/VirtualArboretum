using System.Text.Json;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// The numbers for the garden and for what happens between plants (<c>rules/garden-rules.json</c>), apart from the plants' own rules. What
/// insects did and what plants got from the soil is kept, so a new number counts only for what wasn't worked out yet.
/// </summary>
/// <param name="Version">Goes up with every change to the soil's numbers. It is kept with each day of a plant (ADR 0044).</param>
/// <param name="Insects">How insects carry pollen.</param>
/// <param name="Greenhouse">What the greenhouse is like.</param>
/// <param name="Soil">What the places outdoors give each other and the plants on them.</param>
/// <param name="Seedlings">How seeds on the ground come up by themselves.</param>
/// <param name="Park">What is different in a living park.</param>
public sealed record GardenRules(int Version, InsectRules Insects, GreenhouseRules Greenhouse, SoilRules Soil, SeedlingRules Seedlings, ParkRules Park)
{
    private static readonly JsonSerializerOptions Format = new(JsonSerializerOptions.Strict) { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    /// <summary>Reads the file.</summary>
    /// <exception cref="FormatException">It isn't a usable rules file.</exception>
    public static GardenRules Parse(string json)
    {
        GardenRules rules;
        try
        {
            rules = JsonSerializer.Deserialize<GardenRules>(json, Format) ?? throw new FormatException("Garden rules: the file is null.");
        }
        catch (JsonException problem)
        {
            throw new FormatException($"Garden rules: {problem.Message}", problem);
        }

        if (!(rules.Greenhouse.CeilingCm > 0))
        {
            throw new FormatException("Garden rules: the ceiling has to be above the ground.");
        }

        var (shade, cover, roots, sharing, food, leaves, emptyPlaceDrying) = rules.Soil;
        if (!(rules.Version > 0 && shade.FullFromCm > 0 && cover.FullFrom > 0 && roots.FullFromCm > 0 && leaves.HalfLifeDays > 0))
        {
            throw new FormatException("Garden rules: the version, what gives full shade, cover and roots, and the half-life have to be above 0.");
        }

        if (!(food.AtStart >= 0 && food.Most >= food.AtStart && leaves.MostInAutumn >= 0 && leaves.MostAtDeath >= 0))
        {
            throw new FormatException("Garden rules: an amount in the soil is out of range.");
        }

        // All eight neighbours together must not take more than there is.
        if (!(sharing.SharePerDay is >= 0 and <= 0.125))
        {
            throw new FormatException("Garden rules: neighbours can share at most an eighth of the difference in a day.");
        }

        var seedlings = rules.Seedlings;
        if (!(seedlings.DeadPlantStaysDays > 0 && seedlings.SeedLastsDays > 0 && seedlings.MostFromOnePlant >= 0 && seedlings.NewestThatComeUp > 0 && seedlings.FoodOfSeed >= 0))
        {
            throw new FormatException("Garden rules: a number of days or seeds is out of range.");
        }

        var park = rules.Park;
        if (!(park.StreamBeds is >= 0 and <= GardenPlace.ParkBeds && park.MostWoodyInBed >= 0 && park.WildSeedsPerWeek is >= 0 and <= 20 && park.DaysBetweenNotices > 0
            && park.ChildrenPerWeek is >= 0 and <= 4 && park.CrossesAmongThem >= 0
            && park.DryBelow is >= 0 && park.WaterBelow <= 1 && park.DryBelow <= park.WaterBelow))
        {
            throw new FormatException("Garden rules: a number for the park is out of range.");
        }

        double[] shares =
        [
            rules.Insects.VisitsPerHour, rules.Insects.OwnPollenShare, rules.Insects.GardenShare, rules.Insects.WildShare, rules.Insects.ParkShare, rules.Insects.BranchShare,
            shade.Most, cover.Most, roots.Most, sharing.AcrossCorner, sharing.HeldBack, food.MostPerDay,
            leaves.Returned, leaves.ShedDaily, leaves.ShedInAutumn, leaves.OnOwnPlace, emptyPlaceDrying,
            seedlings.ChancePerDay, seedlings.MoistFrom,
        ];
        return shares.All(share => share is >= 0 and <= 1)
            ? rules
            : throw new FormatException("Garden rules: a share has to be from 0 to 1.");
    }
}

/// <summary>How insects carry pollen (docs/spec/phase-3.md, F15; ADR 0036, Decisions 3 and 4, B2 and B3).</summary>
/// <param name="VisitsPerHour">The chance that one comes to a plant with an open flower in an hour that suits them.</param>
/// <param name="OwnPollenShare">
/// How many of them bring pollen from the same plant, while all sources have something in flower. One that has nothing leaves its share to the
/// others, in proportion (docs/spec/phase-4.md, M30; ADR 0049, 1A).
/// </param>
/// <param name="GardenShare">How many bring it from the garden's other plants.</param>
/// <param name="WildShare">How many bring it from the region's wild plants.</param>
/// <param name="ParkShare">How many bring it from the region's living park (ADR 0051, J7).</param>
/// <param name="BranchShare">How many go to the mutated branch, if it has a flower too, and how many come from there.</param>
/// <param name="WarmFrom">From how many °C on they fly.</param>
public sealed record InsectRules(double VisitsPerHour, double OwnPollenShare, double GardenShare, double WildShare, double ParkShare, double BranchShare, double WarmFrom);

/// <summary>What the greenhouse is like.</summary>
/// <param name="CeilingCm">
/// How tall a plant can get in it, in cm (ADR 0043, Decision 8). It may be raised, but never lowered: the lives that were lived under it are
/// worked out again with it, and a plant could stand there that is too tall.
/// </param>
public sealed record GreenhouseRules(double CeilingCm);

/// <summary>
/// The soil outdoors (ADR 0044). Each influence is a rule of its own, so that others can be added beside them (docs/spec/phase-3.md, F43).
/// Food is counted in full meters of a plant.
/// </summary>
/// <param name="Shade">What taller neighbours in leaf do (Decisions 1 and 4).</param>
/// <param name="Cover">What fallen leaves do (Decision 1).</param>
/// <param name="Roots">What deep roots do for the plant's own place (Decision 3).</param>
/// <param name="Sharing">How water moves between places (Decision 5).</param>
/// <param name="Food">How the soil feeds a plant (Decision 6).</param>
/// <param name="Leaves">What a plant gives back (E1 and E2).</param>
/// <param name="EmptyPlaceDrying">How fast an empty place dries, against one with an annual (E10).</param>
public sealed record SoilRules(
    HeightRules Shade, CoverRules Cover, HeightRules Roots, SharingRules Sharing, SoilFoodRules Food, LeafRules Leaves, double EmptyPlaceDrying);

/// <summary>Something that slows drying by a plant's height.</summary>
/// <param name="Most">The largest share that it takes off.</param>
/// <param name="FullFromCm">From which height on it does that, in cm.</param>
public sealed record HeightRules(double Most, double FullFromCm);

/// <summary>How fallen leaves slow drying.</summary>
/// <param name="Most">The largest share that they take off.</param>
/// <param name="FullFrom">From how many leaves on they do that.</param>
public sealed record CoverRules(double Most, double FullFrom);

/// <summary>How water moves between neighbouring places.</summary>
/// <param name="SharePerDay">The share of the difference that moves in a day.</param>
/// <param name="AcrossCorner">How much of that moves between two places that touch at a corner only.</param>
/// <param name="HeldBack">The moisture that soil never gives away.</param>
public sealed record SharingRules(double SharePerDay, double AcrossCorner, double HeldBack);

/// <summary>The food in the soil of a place.</summary>
/// <param name="AtStart">How much there is at first.</param>
/// <param name="Most">How much it can hold.</param>
/// <param name="MostPerDay">How much a plant gets in a day at most.</param>
public sealed record SoilFoodRules(double AtStart, double Most, double MostPerDay);

/// <summary>What a plant gives back of the food that it took.</summary>
/// <param name="Returned">How much of what it sheds becomes food again.</param>
/// <param name="ShedDaily">How much of a day's food it sheds on the same day.</param>
/// <param name="ShedInAutumn">How much of what it still holds it sheds when it falls asleep.</param>
/// <param name="MostInAutumn">At most, of this much.</param>
/// <param name="MostAtDeath">How much it sheds at most when it dies.</param>
/// <param name="OnOwnPlace">How much falls on its own place. The neighbours beside, before and behind it share the rest.</param>
/// <param name="HalfLifeDays">In how many days that are warm enough to grow half of it turns into food.</param>
public sealed record LeafRules(
    double Returned, double ShedDaily, double ShedInAutumn, double MostInAutumn, double MostAtDeath, double OnOwnPlace, double HalfLifeDays);

/// <summary>How dead plants outdoors make room, and seeds on the ground come up (ADR 0044, Decisions 7 to 9).</summary>
/// <param name="DeadPlantStaysDays">How long a dead plant stands before it has rotted away.</param>
/// <param name="MostFromOnePlant">How many seeds fall from a plant at most.</param>
/// <param name="SeedLastsDays">How long a seed lies on the ground before it rots.</param>
/// <param name="FoodOfSeed">What a seed that rots gives the garden, in full meters of a plant.</param>
/// <param name="NewestThatComeUp">How many of the seeds can come up: the newest ones.</param>
/// <param name="ChancePerDay">The chance that one comes up in a free place on a day that suits it.</param>
/// <param name="MoistFrom">How moist that place has to be (E11).</param>
public sealed record SeedlingRules(
    int DeadPlantStaysDays, int MostFromOnePlant, int SeedLastsDays, double FoodOfSeed, int NewestThatComeUp, double ChancePerDay, double MoistFrom);

/// <summary>What is different in a living park (ADR 0050).</summary>
/// <param name="StreamBeds">How many of its beds, from the first, lie on the stream.</param>
/// <param name="MostWoodyInBed">No more shrubs and trees come up in a bed that has so many living ones.</param>
/// <param name="WildSeedsPerWeek">How many seeds of the region's wild plants blow in.</param>
/// <param name="WaterBelow">The moisture below which the stream or a gardener waters a plant or an empty place, and a bed is no longer moist.</param>
/// <param name="DryBelow">The moisture below which a bed is dry.</param>
/// <param name="DaysBetweenNotices">After how many days the region's gardeners are told again that it is dry.</param>
/// <param name="ChildrenPerWeek">How many of the region's wild plants are the park's children in a week, at most (ADR 0050, 6C).</param>
/// <param name="CrossesAmongThem">How many of those can be crosses (ADR 0051, 1B).</param>
public sealed record ParkRules(int StreamBeds, int MostWoodyInBed, int WildSeedsPerWeek, double WaterBelow, double DryBelow, int DaysBetweenNotices, int ChildrenPerWeek, int CrossesAmongThem);
