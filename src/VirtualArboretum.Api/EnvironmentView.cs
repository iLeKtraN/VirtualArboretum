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
    public static EnvironmentView Create(PlantWorld world, OutdoorsAtPlace? at, DateTimeOffset now)
    {
        // Plants live by the hour, so what holds for its start holds for all of it (PlantLife.Look).
        var hour = StepGrid.AtOrBefore(now);
        var outdoors = at?.Environment;
        var greenhouse = world.Greenhouse.Sample(hour);
        return new EnvironmentView(
            now, outdoors?.Place.Code, greenhouse.MoonPhase, new GreenhouseView(greenhouse.IsDaylight, world.GardenRules.Greenhouse.CeilingCm),
            outdoors is null ? null : new OutdoorsView(
                outdoors.Sample(hour).IsDaylight, WeatherView.Create(outdoors.WeatherAt(hour), outdoors.IsForecast(hour)), outdoors.SkyAt(hour), at!.TimeZone));
    }
}

/// <summary>Under glass, where the day has fixed hours and there is no weather.</summary>
/// <param name="IsDaylight">Whether it is day for the plants there.</param>
/// <param name="CeilingCm">How tall a plant can get there, in cm. One that is taller can't be moved in.</param>
internal sealed record GreenhouseView(bool IsDaylight, double CeilingCm);

/// <summary>Outdoors at the gardener's place.</summary>
/// <param name="IsDaylight">Whether it is day for the plants there, by the sun at the start of the hour.</param>
/// <param name="Weather">The weather in this hour.</param>
/// <param name="Sky">Clouds, wind and air in this hour, only for the eye, or null if the forecast doesn't know it (ADR 0042).</param>
/// <param name="TimeZone">The place's time zone, such as America/Los_Angeles, or null until it is known.</param>
internal sealed record OutdoorsView(bool IsDaylight, WeatherView Weather, SkyHour? Sky, string? TimeZone);
