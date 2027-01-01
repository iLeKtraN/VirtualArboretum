using System.Globalization;
using System.Text.Json;
using VirtualArboretum.Environment.World;

namespace VirtualArboretum.Tools.Regions;

/// <summary>Asks Wikidata for places that invite visitors, and what a region could be called. Its data are free of conditions (CC0).</summary>
internal sealed class Wikidata : IDisposable
{
    // The first that fits wins: a botanical garden in a park is a garden, and a state park that is also protected is a park.
    private static readonly (string Item, ParkType Type)[] Types =
    [
        ("Q2416723", ParkType.ThemePark), ("Q194195", ParkType.ThemePark), ("Q43501", ParkType.Zoo), ("Q2281788", ParkType.Aquarium),
        ("Q167346", ParkType.Garden), ("Q272231", ParkType.Garden), ("Q22698", ParkType.Park), ("Q1107656", ParkType.Garden),
        ("Q875157", ParkType.Resort), ("Q473972", ParkType.Reserve),
    ];

    // Cemetery, memorial, place of worship, military and naval base, prison, house, dormitory, home, parking area and stadium.
    private static readonly string[] LeftOut =
        ["Q39614", "Q5003624", "Q1370598", "Q245016", "Q1324633", "Q40357", "Q3947", "Q847950", "Q11755880", "Q6501349", "Q483110"];

    // City, city in the United States (which Wikidata doesn't count among cities), town, village and census-designated place.
    private static readonly string[] Towns = ["Q515", "Q1093829", "Q3957", "Q532", "Q498162"];

    // Any other settlement, and a municipality, which can be a whole district. Only where there is no town.
    private static readonly string[] Settlements = ["Q486972", "Q15284"];

    private readonly HttpClient _service = new() { BaseAddress = new Uri("https://query.wikidata.org/"), Timeout = TimeSpan.FromSeconds(65) };

    public Wikidata()
    {
        _service.DefaultRequestHeaders.Accept.ParseAdd("application/sparql-results+json");
        _service.DefaultRequestHeaders.UserAgent.ParseAdd("region-parks/1.0");
    }

    private Dictionary<string, HashSet<string>>? _kinds;

    /// <summary>The places in a region that still exist and have an article and an English name.</summary>
    public async Task<IReadOnlyList<Candidate>> ListPlacesAsync(Region region)
    {
        var kinds = await ReadKindsAsync();
        var rows = await AskAsync($$"""
            SELECT ?item ?name ?point ?links ?class WHERE {
              hint:Query hint:optimizer "None" .
              {{Around(region)}}
              ?item wikibase:sitelinks ?links . FILTER(?links > 0)
              ?item wdt:P31 ?class ; rdfs:label ?name . FILTER(LANG(?name) = "en")
              FILTER NOT EXISTS { ?item wdt:P576|wdt:P3999 [] }
            }
            """);
        var places = new List<Candidate>();
        foreach (var item in rows.GroupBy(row => row["item"]))
        {
            var found = item.SelectMany(row => kinds.GetValueOrDefault(LastPart(row["class"]), [])).ToHashSet();
            var (latitude, longitude) = ReadPoint(item.First()["point"]);
            if (!found.Overlaps(LeftOut) && Types.Any(type => found.Contains(type.Item)) && region.Contains(latitude, longitude))
            {
                places.Add(new Candidate(
                    new Park(
                        LastPart(item.Key), item.First()["name"], Types.First(type => found.Contains(type.Item)).Type,
                        Math.Round(latitude, 4), Math.Round(longitude, 4)),
                    int.Parse(item.First()["links"], CultureInfo.InvariantCulture)));
            }
        }

        return [.. places.Where(place => region.Contains(place.Park.Latitude, place.Park.Longitude))]; // still, once rounded
    }

    /// <summary>The best-known town in a region, or null if nobody lives there.</summary>
    public async Task<string?> FindNameAsync(Region region)
    {
        var kinds = await ReadKindsAsync();
        var rows = await AskAsync($$"""
            SELECT ?name ?point ?links ?class WHERE {
              hint:Query hint:optimizer "None" .
              {{Around(region)}}
              ?item wikibase:sitelinks ?links . FILTER(?links > 0)
              ?item wdt:P1082 [] ; wdt:P31 ?class ; rdfs:label ?name . FILTER(LANG(?name) = "en")
              FILTER NOT EXISTS { ?item wdt:P576 [] }
            }
            """);
        var inside = rows.Where(row => ReadPoint(row["point"]) is var (latitude, longitude) && region.Contains(latitude, longitude)).ToList();
        return BestKnown(Towns) ?? BestKnown(Settlements);

        string? BestKnown(string[] wanted) => inside
            .Where(row => kinds.GetValueOrDefault(LastPart(row["class"]), []).Overlaps(wanted))
            .MaxBy(row => int.Parse(row["links"], CultureInfo.InvariantCulture))?["name"];
    }

    // Every kind of thing that is one of those above, with which of them it is. Asked once: to ask it within each region is fifty times slower.
    private async Task<Dictionary<string, HashSet<string>>> ReadKindsAsync()
    {
        if (_kinds is null)
        {
            var wanted = string.Join(' ', Types.Select(type => type.Item).Concat(LeftOut).Concat(Towns).Concat(Settlements).Select(item => $"wd:{item}"));
            var rows = await AskAsync($$"""SELECT DISTINCT ?class ?kind WHERE { VALUES ?kind { {{wanted}} } ?class wdt:P279* ?kind . }""");
            _kinds = rows.GroupBy(row => LastPart(row["class"])).ToDictionary(kind => kind.Key, kind => kind.Select(row => LastPart(row["kind"])).ToHashSet());
        }

        return _kinds;
    }

    public void Dispose() => _service.Dispose();

    // No point of a region is further than 90 km from its middle.
    private static string Around(Region region) => string.Create(CultureInfo.InvariantCulture, $$"""
        SERVICE wikibase:around { ?item wdt:P625 ?point . bd:serviceParam wikibase:center "Point({{region.Middle.Longitude}} {{region.Middle.Latitude}})"^^geo:wktLiteral ; wikibase:radius "90" . }
        """);

    private async Task<IReadOnlyList<IReadOnlyDictionary<string, string>>> AskAsync(string query)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                using var answer = await _service.PostAsync(new Uri("sparql", UriKind.Relative), new FormUrlEncodedContent([new KeyValuePair<string, string>("query", query)]));
                answer.EnsureSuccessStatusCode();
                using var json = await JsonDocument.ParseAsync(await answer.Content.ReadAsStreamAsync());
                return [.. json.RootElement.GetProperty("results").GetProperty("bindings").EnumerateArray().Select(row =>
                    (IReadOnlyDictionary<string, string>)row.EnumerateObject().ToDictionary(field => field.Name, field => field.Value.GetProperty("value").GetString()!))];
            }
            catch (Exception problem) when (attempt < 4 && problem is HttpRequestException or TaskCanceledException or JsonException)
            {
                await Task.Delay(TimeSpan.FromSeconds(10 * attempt)); // it asks busy clients to wait
            }
        }
    }

    private static string LastPart(string address) => address[(address.LastIndexOf('/') + 1)..];

    private static (double Latitude, double Longitude) ReadPoint(string text)
    {
        var parts = text.Replace("Point(", "", StringComparison.Ordinal).TrimEnd(')').Split(' '); // Point(longitude latitude)
        return (double.Parse(parts[1], CultureInfo.InvariantCulture), double.Parse(parts[0], CultureInfo.InvariantCulture));
    }
}
