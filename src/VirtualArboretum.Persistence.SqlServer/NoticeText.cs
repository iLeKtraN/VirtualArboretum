using System.Globalization;
using System.Text.Json.Nodes;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>
/// Turns what happened to a plant into a notice in plain words (ADR 0016). The words are saved with the notice, so an
/// old one doesn't change when the plant is renamed or these texts are.
/// </summary>
/// <param name="Kind">The code in <c>notice_kind</c>.</param>
/// <param name="Title">One line that says it all.</param>
/// <param name="Body">What it means or what to do.</param>
internal sealed record NoticeText(string Kind, string Title, string Body)
{
    private const string Wilting = "wilting"; // the event is called wilted
    private const string FrostTitle = "Frost is coming for";

    // Every title about one plant is its name, one of these, and a rest that has none of them.
    private static readonly (string One, string Many)[] Verbs = [(" needs ", " need "), (" is ", " are "), (" has ", " have ")];

    /// <summary>About the arboretum itself (ADR 0027).</summary>
    public const string BackupFailed = "backup_failed";

    /// <summary>About the seed shelf (docs/spec/phase-2.md, R29).</summary>
    public const string NewSeed = "new_seed";

    /// <summary>About the gardener's region (docs/spec/phase-4.md, M9).</summary>
    public const string Sighting = "sighting";

    /// <summary>About somebody who looked at the garden (docs/spec/phase-4.md, M18).</summary>
    public const string GardenVisited = "garden_visited";

    /// <summary>About somebody who follows the garden (docs/spec/phase-4.md, M28).</summary>
    public const string GardenFollowed = "garden_followed";

    /// <summary>About what is new in a garden that the gardener follows (M28).</summary>
    public const string GardenNews = "garden_news";

    /// <summary>About a flower from a seed that the gardener gave (M29a).</summary>
    public const string FlowerShown = "flower_shown";

    /// <summary>About seeds that somebody gave (docs/spec/phase-4.md, M23).</summary>
    public const string SeedGiven = "seed_given";

    /// <summary>About the living park of the gardener's region (ADR 0050, R9).</summary>
    public const string ParkDry = "park_dry";

    /// <summary>The one that tells of something still to come (docs/spec/phase-2.md, R16).</summary>
    public const string FrostComing = "frost_coming";

    /// <summary>Every kind of notice, for comparing with <c>notice_kind</c>.</summary>
    public static IEnumerable<string> Kinds =>
    [
        PlantEventKinds.NeedsWater, PlantEventKinds.NeedsFood, PlantEventKinds.Stressed, Wilting, PlantEventKinds.Dying,
        PlantEventKinds.Recovered, PlantEventKinds.Died, PlantEventKinds.StageChanged, PlantEventKinds.Dormant,
        PlantEventKinds.Revived, PlantEventKinds.TraitDiscovered, PlantEventKinds.SportArose, BackupFailed, FrostComing, NewSeed, Sighting, GardenVisited, SeedGiven, PlantEventKinds.Outgrowing,
        GardenFollowed, GardenNews, FlowerShown, ParkDry,
    ];

    /// <summary>The notice that backups have stopped.</summary>
    /// <param name="sinceLastGood">How long ago the last good one was, or null if there never was one.</param>
    public static NoticeText BackupsStopped(TimeSpan? sinceLastGood) => new(
        BackupFailed,
        "Backups have stopped",
        (sinceLastGood is { } time ? $"The last good one was {(time.Days == 1 ? "1 day" : $"{time.Days} days")} ago." : "There has never been a good one.")
            + " Look at the backup container's log on the host.");

    /// <summary>The notice that a new season's seed is there.</summary>
    /// <param name="seedName">The seed's common name.</param>
    /// <param name="lastDay">The last day it is there this year.</param>
    public static NoticeText SeedOnShelf(string seedName, DateOnly lastDay) => new(
        NewSeed,
        $"{seedName} is on the seed shelf",
        string.Create(CultureInfo.InvariantCulture, $"You can take a seed until {lastDay:MMMM d} and plant it whenever you like. It comes back every year."));

    /// <summary>The notice that there is something to see in the region.</summary>
    /// <param name="sighting">What it is.</param>
    /// <param name="parkName">Where it is.</param>
    /// <param name="lastDay">The last day it can be seen.</param>
    public static NoticeText SightingAt(Sighting sighting, string parkName, DateOnly lastDay) => new(
        Sighting,
        sighting.Name,
        string.Create(CultureInfo.InvariantCulture, $"{sighting.Description} You can see it at {parkName} until {lastDay:MMMM d}."));

    /// <summary>The notice that the region's living park is dry.</summary>
    /// <param name="region">What the region is called.</param>
    public static NoticeText DryPark(string region) => new(ParkDry, $"{region}'s living park is dry", "A bed there could use water. Anybody who lives in the region can give it.");

    /// <summary>The notice that somebody came to look.</summary>
    /// <param name="visitor">Their name, or null for a keeper who hasn't chosen one.</param>
    public static NoticeText Visit(string? visitor) => new(
        GardenVisited, $"{visitor ?? "The keeper of the arboretum"} visited your garden", "They looked around. Nobody else is told.");

    /// <summary>The notice that somebody follows the garden.</summary>
    /// <param name="follower">Their name, or null for a keeper who hasn't chosen one.</param>
    public static NoticeText Followed(string? follower) => new(
        GardenFollowed, $"{follower ?? "The keeper of the arboretum"} follows your garden",
        "They hear of first flowers, once you have seen them, and of varieties that you name. Closing your garden ends it.");

    /// <summary>The notice of what is new in a garden that the gardener follows.</summary>
    /// <param name="owner">Whose garden.</param>
    /// <param name="flowers">The plants that flowered for the first time.</param>
    /// <param name="varieties">The varieties that were named.</param>
    public static NoticeText News(string owner, IReadOnlyList<string> flowers, IReadOnlyList<string> varieties)
    {
        List<string> parts = [];
        if (flowers.Count > 0)
        {
            parts.Add($"In flower for the first time: {Names(flowers)}.");
        }

        if (varieties.Count > 0)
        {
            parts.Add($"{(varieties.Count == 1 ? "A new variety" : "New varieties")}: {Names(varieties)}.");
        }

        return new NoticeText(GardenNews, $"News from {owner}'s garden", string.Join(' ', parts));
    }

    /// <summary>The notice that somebody shows a flower from a seed that the gardener gave.</summary>
    /// <param name="owner">Whose plant it is.</param>
    /// <param name="kind">What kind it is.</param>
    public static NoticeText Flower(string owner, string kind) => new(
        FlowerShown, $"{owner} shows you a flower from your seed", $"This is how the {kind} looks in flower.");

    /// <summary>The notice that somebody gave seeds.</summary>
    /// <param name="giver">Their name.</param>
    /// <param name="count">How many seeds.</param>
    /// <param name="kind">What the seeds are called.</param>
    public static NoticeText Gift(string giver, int count, string kind) => new(
        SeedGiven,
        $"{giver} gave you {(count == 1 ? "a seed" : string.Create(CultureInfo.InvariantCulture, $"{count} seeds"))} of {kind}",
        count == 1 ? "It is in your drawer, and never spoils." : "They are in your drawer, and never spoil.");

    /// <summary>The notice that it will freeze where a plant is.</summary>
    /// <param name="plantName">What the gardener calls the plant, or null.</param>
    /// <param name="from">When it starts, by the gardener's clock.</param>
    public static NoticeText Frost(string? plantName, DateTimeOffset from) => new(
        FrostComing,
        $"{FrostTitle} {plantName ?? "your plant"}",
        string.Create(CultureInfo.InvariantCulture, $"It is expected from {from:dddd} at {from:h tt}. The greenhouse is safe."));

    /// <summary>One text for the same news of several plants (docs/spec/phase-3.md, F9).</summary>
    /// <param name="kind">The code they share.</param>
    /// <param name="titles">The title of each, one for each plant.</param>
    /// <param name="body">The body they share.</param>
    public static NoticeText Together(string kind, IReadOnlyList<string> titles, string body)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(titles.Count, 2);
        if (kind == FrostComing)
        {
            return new NoticeText(kind, $"{FrostTitle} {titles.Count} plants", $"{Names([.. titles.Select(title => title[(FrostTitle.Length + 1)..])])}. {body}");
        }

        // A plant can be called anything, "Who is it" too, so the verb is the last one in the title.
        var (verb, plural) = Verbs.MaxBy(pair => titles[0].LastIndexOf(pair.One, StringComparison.Ordinal));
        var what = titles[0][(titles[0].LastIndexOf(verb, StringComparison.Ordinal) + verb.Length)..];
        return new NoticeText(
            kind, $"{titles.Count} plants{plural}{what}", $"{Names([.. titles.Select(title => title[..title.LastIndexOf(verb, StringComparison.Ordinal)])])}.");
    }

    // At most three by name, or it gets too long for a phone.
    private static string Names(IReadOnlyList<string> names) => names.Count == 1 ? names[0] : names.Count <= 3
        ? $"{string.Join(", ", names.SkipLast(1))} and {names[^1]}"
        : $"{string.Join(", ", names.Take(3))} and {names.Count - 3} more";

    /// <summary>The notice for an event, or null for a milestone, which is only told in the history (ADR 0017).</summary>
    /// <param name="item">What happened.</param>
    /// <param name="plantName">What the gardener calls the plant, or null.</param>
    /// <param name="nameTrait">What a trait is called, by its code.</param>
    /// <param name="isSelfSown">Whether it came up by itself. That is told as it sprouts (ADR 0044, E7).</param>
    public static NoticeText? Create(PlantEvent item, string? plantName, Func<string, string> nameTrait, bool isSelfSown = false)
    {
        var plant = plantName ?? "Your plant";
        var detail = item.Detail is null ? [] : JsonNode.Parse(item.Detail)!.AsObject();

        return item.Kind switch
        {
            PlantEventKinds.Milestone => null,
            PlantEventKinds.NeedsWater => Say("needs water", "The soil is getting too dry."),
            PlantEventKinds.NeedsFood => Say("needs food", "It has used up most of its nutrients."),
            PlantEventKinds.Stressed => Say("is stressed", "It has had too little or too much of something. Its page says what."),
            PlantEventKinds.Wilted => Say("is wilting", "It has stopped growing. It can still recover with the right care.") with { Kind = Wilting },
            PlantEventKinds.Dying => Say("is dying", "Without care it will soon be lost."),
            PlantEventKinds.Recovered => Text("to") == "healthy"
                ? Say("has recovered", "It is healthy again.")
                : Say("is recovering", $"It was {Text("from")} and is now {Text("to")}."),
            PlantEventKinds.Died => Say("has died", Text("cause") switch
            {
                "old_age" => "It lived its whole life and died of old age.",
                "frost" => "It froze.",
                _ => "It went without the right care for too long.",
            }),
            PlantEventKinds.StageChanged => LifeStageCodes.FromCode(Text("to")) switch
            {
                LifeStage.Seedling when isSelfSown =>
                    new NoticeText(item.Kind, $"{plantName ?? "A seedling"} has come up by itself", "It grew from a seed that fell in your garden."),
                LifeStage.Seedling => Say("has sprouted", "The first leaves are out."),
                LifeStage.Vegetative when From() is LifeStage.Flowering or LifeStage.Seeding =>
                    Say("has finished flowering", "Any pods on it are ripe. It puts on leaves before it flowers again."),
                LifeStage.Vegetative => Say("is growing", "It is putting on leaves on its way to flowering."),
                LifeStage.Flowering => Say("is in flower", "The flowers are open."),
                LifeStage.Seeding => Say("is setting seed", "The flowers have done their work."),
                LifeStage.Senescent => Say("is growing old", "This is the natural last part of its life."),
                var stage => throw new InvalidOperationException($"A plant doesn't change into a {stage}."),
            },
            PlantEventKinds.Dormant when IsWinter() =>
                Say("has gone to sleep for the winter", "It got cold. It drops its leaves, and needs nothing until it wakes."),
            PlantEventKinds.Revived when IsWinter() => Say("has woken from its winter sleep", "Its leaves are coming out, and it needs care again."),
            PlantEventKinds.Dormant => Say("has gone dormant", "It dried out, and rests instead of dying. Water wakes it."),
            PlantEventKinds.Revived => Say("has woken up", "It is growing again."),
            PlantEventKinds.TraitDiscovered => Say("has shown a hidden trait", detail.ContainsKey("branch_key")
                ? $"{nameTrait(Text("trait"))}, on its mutated branch."
                : $"{nameTrait(Text("trait"))}."),
            PlantEventKinds.Outgrowing => Say("is outgrowing the greenhouse", string.Create(
                CultureInfo.InvariantCulture,
                $"There is room until it is {detail["ceiling_cm"]!.GetValue<double>() / 100:0.##} m tall. Then it gets no taller until you move it outdoors.")),
            PlantEventKinds.SportArose => Say("has grown a mutated branch", "One branch now differs from the rest of the plant."),
            _ => throw new InvalidOperationException($"There is no notice text for '{item.Kind}'."),
        };

        NoticeText Say(string what, string body) => new(item.Kind, $"{plant} {what}", body);
        LifeStage? From() => detail.ContainsKey("from") ? LifeStageCodes.FromCode(Text("from")) : null;
        bool IsWinter() => detail["reason"]?.GetValue<string>() == "winter";
        string Text(string name) => detail[name]!.GetValue<string>();
    }
}
