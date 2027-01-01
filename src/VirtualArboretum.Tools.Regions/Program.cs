// Opens regions: chooses their parks and writes one file for each into regions/ (ADR 0046, 1C). Run it only to add a region;
// the arboretum itself never asks Wikidata.
//
//   dotnet run --project src/VirtualArboretum.Tools.Regions -- 47.61,-122.33 34.05,-118.24
//
// Each pair is a point in degrees north and east. A region that has a file already is left alone. To take a park out later,
// give it "until" in its file, and to add one "from": both are Mondays (X6).

using System.Globalization;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Tools.Regions;

if (args.Length == 0 || !Directory.Exists("regions"))
{
    Console.Error.WriteLine("Run it from the repository's root, with one or more points such as 47.61,-122.33.");
    return 1;
}

using var wikidata = new Wikidata();
using var openMeteo = new OpenMeteo();
using var power = new PowerClimate();
var today = DateOnly.FromDateTime(DateTime.UtcNow);
foreach (var region in args.Select(ReadPoint).Select(point => Region.At(point.Latitude, point.Longitude)).Distinct())
{
    var path = Path.Combine("regions", $"{region}.json");
    if (File.Exists(path))
    {
        Console.WriteLine($"{region}: is open already");
        continue;
    }

    var places = await wikidata.ListPlacesAsync(region);
    var parks = ParkChooser.Choose(places);
    if (await wikidata.FindNameAsync(region) is not { } name)
    {
        Console.WriteLine($"{region}: nothing to name it after, so it is left out ({places.Count} places)");
        continue;
    }

    // At a park rather than in the middle, which can be at sea.
    var middle = region.Middle;
    var (latitude, longitude) = parks.Count > 0 ? (parks[0].Latitude, parks[0].Longitude) : middle;
    var timeZone = (await openMeteo.AskTimeZonesAsync([Region.HexagonAt(latitude, longitude)])).Single();
    var climate = await power.AskAsync(Region.HexagonAt(latitude, longitude), today);

    // Only in the tropics does rain tell the seasons apart. Mild coasts elsewhere have little difference between months too.
    var spring = Math.Abs(latitude) < 23.5 ? SeedCalendar.For(Region.HexagonAt(latitude, longitude), climate).SpringMonth : latitude < 0 ? 9 : 3;
    var coldest = climate.Months.Min(month => (month.DayTemperature + month.NightTemperature) / 2);
    var file = RegionParks.Write(region, name, timeZone, spring, (double)Math.Round(coldest, 1), parks, openFrom: today.AddDays(7 - (((int)today.DayOfWeek + 6) % 7)));
    _ = RegionParks.Parse(file); // never write one that the arboretum can't read
    await File.WriteAllTextAsync(path, file);
    Console.WriteLine($"{region}: {name}, {parks.Count} of {places.Count} places: {string.Join("; ", parks.Select(park => $"{park.Name} ({park.Type})"))}");
}

return 0;

static (double Latitude, double Longitude) ReadPoint(string text)
{
    var parts = text.Split(',');
    return (double.Parse(parts[0], CultureInfo.InvariantCulture), double.Parse(parts[1], CultureInfo.InvariantCulture));
}
