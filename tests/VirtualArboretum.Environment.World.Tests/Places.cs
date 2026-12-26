using VirtualArboretum.Plant.Core.Rules;

namespace VirtualArboretum.Environment.World.Tests;

/// <summary>Places with rough monthly figures typed in for the tests, not measured ones.</summary>
internal static class Places
{
    public static readonly CoreRules Rules = CoreRules.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "core-rules.v0002.json")));

    public static readonly (Hexagon Place, Climate Climate) Seattle = Make("8428d55ffffffff",
        [8, 10, 12, 15, 19, 22, 25, 25, 22, 16, 11, 8], [2, 2, 4, 6, 9, 12, 14, 14, 11, 8, 4, 2],
        [140, 90, 95, 70, 50, 35, 15, 20, 40, 90, 165, 140], [18, 14, 16, 14, 10, 8, 4, 5, 8, 13, 18, 18]);

    public static readonly (Hexagon Place, Climate Climate) Oslo = Make("8409993ffffffff",
        [0, 1, 5, 10, 17, 20, 23, 21, 16, 10, 4, 1], [-5, -5, -2, 2, 7, 11, 13, 12, 8, 4, -1, -4],
        [55, 42, 45, 48, 60, 80, 85, 100, 85, 95, 80, 55], [10, 8, 9, 9, 10, 11, 11, 12, 10, 11, 11, 10]);

    public static readonly (Hexagon Place, Climate Climate) Phoenix = Make("8429b6dffffffff",
        [20, 22, 26, 30, 35, 41, 42, 41, 38, 31, 25, 19], [8, 9, 12, 16, 21, 26, 29, 29, 26, 19, 12, 7],
        [23, 23, 25, 7, 3, 1, 23, 24, 16, 15, 17, 22], [4, 4, 4, 2, 1, 0, 4, 5, 3, 3, 3, 4]);

    public static readonly (Hexagon Place, Climate Climate) Singapore = Make("846520dffffffff",
        [30, 31, 32, 32, 32, 31, 31, 31, 31, 31, 31, 30], [24, 24, 25, 25, 26, 25, 25, 25, 25, 25, 24, 24],
        [220, 105, 150, 155, 165, 135, 150, 150, 130, 165, 250, 320], [13, 9, 13, 14, 14, 12, 14, 14, 13, 15, 18, 18]);

    public static OutdoorEnvironment Outdoors(this (Hexagon Place, Climate Climate) where, Dictionary<DateTimeOffset, WeatherHour>? known = null) =>
        new(where.Place, where.Climate, Rules.Outdoors!, known ?? []);

    private static (Hexagon, Climate) Make(string code, decimal[] day, decimal[] night, decimal[] rain, decimal[] wetDays) =>
        (Hexagon.Parse(code), new Climate([.. Enumerable.Range(0, 12).Select(month => new ClimateMonth(day[month], night[month], rain[month], wetDays[month]))]));
}
