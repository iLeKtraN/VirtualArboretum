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

    /// <summary>About the arboretum itself (ADR 0027).</summary>
    public const string BackupFailed = "backup_failed";

    /// <summary>About the seed shelf (docs/spec/phase-2.md, R29).</summary>
    public const string NewSeed = "new_seed";

    /// <summary>The one that tells of something still to come (docs/spec/phase-2.md, R16).</summary>
    public const string FrostComing = "frost_coming";

    /// <summary>Every kind of notice, for comparing with <c>notice_kind</c>.</summary>
    public static IEnumerable<string> Kinds =>
    [
        PlantEventKinds.NeedsWater, PlantEventKinds.NeedsFood, PlantEventKinds.Stressed, Wilting, PlantEventKinds.Dying,
        PlantEventKinds.Recovered, PlantEventKinds.Died, PlantEventKinds.StageChanged, PlantEventKinds.Dormant,
        PlantEventKinds.Revived, PlantEventKinds.TraitDiscovered, PlantEventKinds.SportArose, BackupFailed, FrostComing, NewSeed,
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

    /// <summary>The notice that it will freeze where a plant is.</summary>
    /// <param name="plantName">What the gardener calls the plant, or null.</param>
    /// <param name="from">When it starts, by the gardener's clock.</param>
    public static NoticeText Frost(string? plantName, DateTimeOffset from) => new(
        FrostComing,
        $"Frost is coming for {plantName ?? "your plant"}",
        string.Create(CultureInfo.InvariantCulture, $"It is expected from {from:dddd} at {from:h tt}. The greenhouse is safe."));

    /// <summary>The notice for an event, or null for a milestone, which is only told in the history (ADR 0017).</summary>
    /// <param name="item">What happened.</param>
    /// <param name="plantName">What the gardener calls the plant, or null.</param>
    /// <param name="nameTrait">What a trait is called, by its code.</param>
    public static NoticeText? Create(PlantEvent item, string? plantName, Func<string, string> nameTrait)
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
                LifeStage.Seedling => Say("has sprouted", "The first leaves are out."),
                LifeStage.Vegetative => Say("is growing", "It is putting on leaves on its way to flowering."),
                LifeStage.Flowering => Say("is in flower", "The flowers are open."),
                LifeStage.Seeding => Say("is setting seed", "The flowers have done their work."),
                LifeStage.Senescent => Say("is growing old", "This is the natural last part of its life."),
                var stage => throw new InvalidOperationException($"A plant doesn't change into a {stage}."),
            },
            PlantEventKinds.Dormant => Say("has gone dormant", "It dried out, and rests instead of dying. Water wakes it."),
            PlantEventKinds.Revived => Say("has woken up", "It is growing again."),
            PlantEventKinds.TraitDiscovered => Say("has shown a hidden trait", detail.ContainsKey("branch_key")
                ? $"{nameTrait(Text("trait"))}, on its mutated branch."
                : $"{nameTrait(Text("trait"))}."),
            PlantEventKinds.SportArose => Say("has grown a mutated branch", "One branch now differs from the rest of the plant."),
            _ => throw new InvalidOperationException($"There is no notice text for '{item.Kind}'."),
        };

        NoticeText Say(string what, string body) => new(item.Kind, $"{plant} {what}", body);
        string Text(string name) => detail[name]!.GetValue<string>();
    }
}
