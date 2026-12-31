using VirtualArboretum.Environment.World;
using VirtualArboretum.Persistence.SqlServer;
using VirtualArboretum.Plant.Core;

namespace VirtualArboretum.Api;

/// <summary>The hour that the plants live in, for the page's sky and weather. It is there without any plant too.</summary>
/// <param name="WorldTime">The server's time, to the moment.</param>
/// <param name="Hexagon">The number of the gardener's place, or null if they haven't set one.</param>
/// <param name="MoonPhase">0 up to 1: 0 is new and 0.5 is full, as the plants go by it.</param>
/// <param name="Greenhouse">Under glass.</param>
/// <param name="Outdoors">At the gardener's place, or null without one.</param>
internal sealed record EnvironmentView(DateTimeOffset WorldTime, string? Hexagon, double MoonPhase, GreenhouseView Greenhouse, OutdoorsView? Outdoors)
{
    public static EnvironmentView Create(PlantWorld world, OutdoorEnvironment? outdoors, DateTimeOffset now)
    {
        // Plants live by the hour, so what holds for its start holds for all of it (PlantLife.Look).
        var hour = StepGrid.AtOrBefore(now);
        var greenhouse = world.Greenhouse.Sample(hour);
        return new EnvironmentView(
            now, outdoors?.Place.Code, greenhouse.MoonPhase, new GreenhouseView(greenhouse.IsDaylight),
            outdoors is null ? null : new OutdoorsView(outdoors.Sample(hour).IsDaylight, WeatherView.Create(outdoors.WeatherAt(hour), outdoors.IsForecast(hour))));
    }
}

/// <summary>Under glass, where the day has fixed hours and there is no weather.</summary>
/// <param name="IsDaylight">Whether it is day for the plants there.</param>
internal sealed record GreenhouseView(bool IsDaylight);

/// <summary>Outdoors at the gardener's place.</summary>
/// <param name="IsDaylight">Whether it is day for the plants there, by the sun at the start of the hour.</param>
/// <param name="Weather">The weather in this hour.</param>
internal sealed record OutdoorsView(bool IsDaylight, WeatherView Weather);
