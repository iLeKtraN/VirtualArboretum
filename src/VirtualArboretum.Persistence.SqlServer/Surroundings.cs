using System.Data;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Plant.Core;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>The world around one plant, put together from where it was and since when (ADR 0030).</summary>
/// <param name="Garden">The world it lives in, through every move, with what its garden gives it each day.</param>
/// <param name="Spot">Where it is now.</param>
/// <param name="ZoneCode">The hexagon it is outdoors in, or null in the greenhouse.</param>
/// <param name="Outdoors">Outdoors there, or null in the greenhouse.</param>
/// <param name="Climate">What is usual there, or null in the greenhouse.</param>
internal sealed record Surroundings(SoilEnvironment Garden, Spot Spot, string? ZoneCode, OutdoorEnvironment? Outdoors, Climate? Climate)
{
    /// <summary>The world it lives in.</summary>
    public IEnvironment Environment => Garden;

    /// <summary>How far ahead frost is told, and how long after a frost or a notice a new cold spell begins (R15, R16).</summary>
    public static readonly TimeSpan FrostAhead = TimeSpan.FromHours(48);

    /// <summary>
    /// Reads where a plant was, and the weather it had there. The weather of hours it has yet to live but that have
    /// passed is kept first, so that it never changes again (R20).
    /// </summary>
    /// <param name="work">The transaction that has the plant locked. The weather is kept in one of its own.</param>
    /// <param name="world">The greenhouse and the rules.</param>
    /// <param name="plantId">The plant.</param>
    /// <param name="from">The first hour that will be asked about.</param>
    /// <param name="to">The end of the last hour that has passed.</param>
    /// <param name="rests">Whether the plant rests in the cold, so that the days before each hour count too, also those before it came there.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <param name="nextDayAt">When its garden is next settled, if what is to come matters.</param>
    /// <param name="keepsWeather">False for a visitor, who changes nothing: the weather comes out the same, but isn't kept.</param>
    public static async Task<Surroundings> LoadAsync(
        Work work, PlantWorld world, long plantId, DateTimeOffset from, DateTimeOffset to, bool rests, CancellationToken cancellationToken,
        DateTimeOffset? nextDayAt = null, bool keepsWeather = true)
    {
        var knownFrom = from - (rests ? OutdoorEnvironment.ColdBehind : FrostAhead);
        var stays = await ReadStaysAsync(work, plantId, cancellationToken);
        if (stays.Count == 0)
        {
            return new Surroundings(new SoilEnvironment(world.Greenhouse, _ => false, [], null), Spot.Greenhouse, null, null, null);
        }

        // One world for each hexagon, however often the plant came back to it.
        var zones = new Dictionary<string, (OutdoorEnvironment Outdoors, Climate Climate)>();
        List<(DateTimeOffset Since, IEnvironment Spot)> parts = [(DateTimeOffset.MinValue, world.Greenhouse)];
        for (var index = 0; index < stays.Count; index++)
        {
            var (since, zone) = stays[index];
            var end = index + 1 < stays.Count ? stays[index + 1].Since : DateTimeOffset.MaxValue;
            if (zone is null)
            {
                parts.Add((since, world.Greenhouse));
                continue;
            }

            if (!zones.TryGetValue(zone, out var place))
            {
                place = await ReadZoneAsync(work, world, zone, knownFrom, cancellationToken);
                zones.Add(zone, place);
            }

            var keepFrom = (since > from ? since : from) - (rests && end > from ? OutdoorEnvironment.ColdBehind : TimeSpan.Zero);
            if (keepsWeather && !await KeepWeatherAsync(work, zone, place.Outdoors, keepFrom, end < to ? end : to, cancellationToken))
            {
                place = await ReadZoneAsync(work, world, zone, knownFrom, cancellationToken);
                zones[zone] = place;
            }

            parts.Add((since, place.Outdoors));
        }

        var environment = new SoilEnvironment(
            new MovingEnvironment(parts), time => stays.LastOrDefault(stay => stay.Since <= time).Zone is not null,
            await ReadDaysAsync(work, plantId, from, cancellationToken), nextDayAt);
        return stays[^1].Zone is { } now
            ? new Surroundings(environment, Spot.Outdoors, now, zones[now].Outdoors, zones[now].Climate)
            : new Surroundings(environment, Spot.Greenhouse, null, null, null);
    }

    /// <summary>When it freezes next, no more than <see cref="FrostAhead"/> from now, or null.</summary>
    public DateTimeOffset? NextFrost(DateTimeOffset now) =>
        FrozenHours(StepGrid.AtOrBefore(now), FrostAhead).Cast<DateTimeOffset?>().FirstOrDefault();

    /// <summary>Whether it froze shortly before now, so that a frost to come belongs to the same cold spell.</summary>
    public bool HasFrozenLately(DateTimeOffset now) => FrozenHours(StepGrid.AtOrBefore(now) - FrostAhead, FrostAhead - StepGrid.Step).Any();

    private IEnumerable<DateTimeOffset> FrozenHours(DateTimeOffset from, TimeSpan length) =>
        Outdoors is null
            ? []
            : Enumerable.Range(0, (int)(length / StepGrid.Step) + 1).Select(hour => from + (hour * StepGrid.Step)).Where(hour => Outdoors.Sample(hour).IsFreezing);

    // What the garden gave it from an hour on, and the last day before, which may still go on.
    private static async Task<List<PlantDay>> ReadDaysAsync(Work work, long plantId, DateTimeOffset from, CancellationToken cancellationToken)
    {
        await using var select = work.Command("""
            SELECT since, drying_share, food, water, biological_age_s, food_kept, stressed_neighbour_id FROM dbo.plant_day
            WHERE plant_id = @plant_id
                AND since >= ISNULL((SELECT MAX(since) FROM dbo.plant_day WHERE plant_id = @plant_id AND since <= @from), @from)
            ORDER BY since;
            """);
        select.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
        Work.AddTime(select, "@from", from);
        var days = new List<PlantDay>();
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            days.Add(new PlantDay(
                reader.GetDateTimeOffset(0), (double)reader.GetDecimal(1), (double)reader.GetDecimal(2), (double)reader.GetDecimal(3), reader.GetInt64(4),
                (double)reader.GetDecimal(5), reader.IsDBNull(6) ? null : reader.GetInt64(6)));
        }

        return days;
    }

    /// <summary>Where a plant was, and since when. The hexagon is null for the greenhouse.</summary>
    public static async Task<List<(DateTimeOffset Since, string? Zone)>> ReadStaysAsync(Work work, long plantId, CancellationToken cancellationToken)
    {
        await using var select = work.Command("SELECT since, zone_code FROM dbo.plant_spot WHERE plant_id = @plant_id ORDER BY since;");
        select.Parameters.Add("@plant_id", SqlDbType.BigInt).Value = plantId;
        var stays = new List<(DateTimeOffset, string?)>();
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            stays.Add((reader.GetDateTimeOffset(0), Work.TextOrNull(reader, 1)));
        }

        return stays;
    }

    /// <summary>Reads what is known of outdoors in a hexagon from an hour on.</summary>
    public static async Task<(OutdoorEnvironment, Climate)> ReadZoneAsync(
        Work work, PlantWorld world, string zone, DateTimeOffset from, CancellationToken cancellationToken)
    {
        var climate = await PlaceStore.ReadClimateAsync(work, zone, cancellationToken) ?? throw new InvalidOperationException("A place has no climate.");
        var rules = world.CurrentRules.Outdoors ?? throw new InvalidOperationException("The rules in force say nothing about outdoors.");

        await using var select = work.Command("""
            SELECT starts_at, temperature, rain_mm, drying_mm FROM dbo.weather_hour WHERE zone_code = @zone AND starts_at >= @from;
            """);
        PlaceStore.AddZone(select, zone);
        Work.AddTime(select, "@from", from);
        var known = new Dictionary<DateTimeOffset, WeatherHour>();
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            known.Add(reader.GetDateTimeOffset(0), new WeatherHour(reader.GetDecimal(1), reader.GetDecimal(2), reader.GetDecimal(3)));
        }

        var hexagon = Hexagon.Parse(zone);
        return (new OutdoorEnvironment(hexagon, climate, rules, known, world.Forecasts.Find(hexagon)), climate);
    }

    /// <summary>
    /// Settles the hours that nobody has lived yet, by the forecast or else made up. False if another plant's visit settled one of them
    /// meanwhile, perhaps by an older forecast: then theirs counts and has to be read.
    /// </summary>
    public static async Task<bool> KeepWeatherAsync(
        Work work, string zone, OutdoorEnvironment outdoors, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var hours = new List<object>();
        for (var hour = from; hour < to; hour += StepGrid.Step)
        {
            if (!outdoors.IsKnown(hour))
            {
                var weather = outdoors.WeatherAt(hour);
                var source = outdoors.IsForecast(hour) ? "open_meteo" : "made_up";
                hours.Add(new { at = hour, t = weather.Temperature, r = weather.RainMillimetres, d = weather.DryingMillimetres, s = source });
            }
        }

        if (hours.Count == 0)
        {
            return true;
        }

        // At once and for good, whatever becomes of the plants. Two gardens in one hexagon could otherwise each hold hours that the other reads.
        await using var keeping = await work.StartAnotherAsync(cancellationToken);
        await using var insert = keeping.Command("""
            INSERT dbo.weather_hour (zone_code, starts_at, temperature, rain_mm, drying_mm, source_code)
            SELECT @zone, h.at, h.t, h.r, h.d, h.s
            FROM OPENJSON(@hours) WITH (at datetimeoffset(0), t decimal(4,1), r decimal(5,2), d decimal(4,2), s varchar(32)) AS h
            WHERE NOT EXISTS (SELECT 1 FROM dbo.weather_hour AS w WITH (UPDLOCK, HOLDLOCK) WHERE w.zone_code = @zone AND w.starts_at = h.at);
            """);
        PlaceStore.AddZone(insert, zone);
        insert.Parameters.Add("@hours", SqlDbType.NVarChar, -1).Value = System.Text.Json.JsonSerializer.Serialize(hours);
        var kept = await insert.ExecuteNonQueryAsync(cancellationToken);
        await keeping.CommitAsync(cancellationToken);
        return kept == hours.Count;
    }
}

/// <summary>Where a plant can be.</summary>
public enum Spot
{
    /// <summary>The same every day, as in Phase 1.</summary>
    Greenhouse,

    /// <summary>In the weather of the gardener's hexagon.</summary>
    Outdoors,
}

/// <summary>The codes in <c>dbo.spot</c>.</summary>
internal static class SpotCodes
{
    public static IEnumerable<string> All => Enum.GetValues<Spot>().Select(ToCode);

    public static string ToCode(Spot spot) => spot == Spot.Greenhouse ? "greenhouse" : "outdoors";
}
