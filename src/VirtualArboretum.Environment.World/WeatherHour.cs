namespace VirtualArboretum.Environment.World;

/// <summary>The weather in one hour, everywhere in one hexagon. The decimals are those the database keeps.</summary>
/// <param name="Temperature">In °C, to 0.1.</param>
/// <param name="RainMillimetres">Rain, or snow as water, to 0.01.</param>
/// <param name="DryingMillimetres">How much water short grass would lose (FAO reference evapotranspiration), to 0.01.</param>
public sealed record WeatherHour(decimal Temperature, decimal RainMillimetres, decimal DryingMillimetres);
