// The gardener's API and page (SPEC §7, ADR 0023).
//
//   dotnet run --project src/VirtualArboretum.Api                     serve
//   dotnet run --project src/VirtualArboretum.Api -- hash-password    ask for a password and print the setting to store
//   dotnet run --project src/VirtualArboretum.Api -- new-password     replace the keeper's lost password, in the database
//   dotnet run --project src/VirtualArboretum.Api -- push-keys        make a pair of keys for web push
//
// Settings: ConnectionStrings:VirtualArboretum, Gardener:PasswordHash (read only until the first gardener has an account), Plants:CompressionFactor and Plants:TimeZone, whose
// day the plants follow: set it before the first seed is planted. For web push also Push:PublicKey, Push:PrivateKey and Push:Contact. The connection string, hash and private key are secrets: user
// secrets locally, environment variables on the host. Never commit them. Only on the host: Host:KeysFolder, Host:LogsFolder,
// Host:BackupsFolder, Host:RemovedFolder and Host:IsBehindProxy (HostSettings).

using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Channels;
using VirtualArboretum.Api;
using VirtualArboretum.Environment.Fixed;
using VirtualArboretum.Environment.World;
using VirtualArboretum.Persistence.SqlServer;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Rules;

if (args is ["hash-password"])
{
    return PasswordTool.Run(Console.In, Console.Out, Console.Error);
}

if (args is ["push-keys"])
{
    return PushKeysTool.Run(Console.Out);
}

var isNewPassword = args is ["new-password", ..];
var builder = WebApplication.CreateBuilder(isNewPassword ? args[1..] : args);

var connectionString = Required("ConnectionStrings:VirtualArboretum");
if (isNewPassword)
{
    return await PasswordTool.ReplaceAsync(new AccountStore(connectionString, TimeProvider.System), Console.In, Console.Error);
}

var timeZone = TimeZoneInfo.FindSystemTimeZoneById(Required("Plants:TimeZone"));
var wild = ReadFiles("wild", "wild-populations.v*.json", WildPopulations.Parse);
var regions = new OpenRegions(ReadFiles("regions", "*.json", RegionParks.Parse));
var gardenRules = ReadFiles("rules", "garden-rules.json", GardenRules.Parse).Single();
var world = new PlantWorld(
    ReadFiles("catalogue", "*.json", GeneCatalogue.Parse),
    ReadFiles("rules", "core-rules.*.json", CoreRules.Parse),
    builder.Configuration.GetValue<double>("Plants:CompressionFactor"),
    new FixedEnvironment(new FixedEnvironmentSettings { TimeZone = timeZone, HeadroomCentimetres = gardenRules.Greenhouse.CeilingCm }),
    gardenRules,
    timeZone) { Wild = new WildWorld(wild, regions) };
var shelf = ReadFiles("shelf", "*.json", SeedShelf.Parse).Single();
var sightings = Sightings.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "wild", "sightings.json")));
var pushSettings = PushSettings.Read(builder.Configuration);
var deliveries = Channel.CreateBounded<long>(1000);

builder.Services.AddSingleton(services => new AccountStore(connectionString, services.GetRequiredService<TimeProvider>()));
builder.Services.AddSingleton(world);
builder.Services.AddSingleton(shelf);
builder.Services.AddSingleton(services => new SeedStore(connectionString, world, shelf, services.GetRequiredService<TimeProvider>()));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(new GardenStore(connectionString));
builder.Services.AddSingleton(new CrossStore(connectionString));
builder.Services.AddSingleton(new PlaceStore(connectionString));
builder.Services.AddSingleton(regions);
builder.Services.AddSingleton(services => new FindStore(
    connectionString, world, wild, services.GetRequiredService<OpenRegions>(), services.GetRequiredService<TimeProvider>(),
    services.GetRequiredService<PlantStore>()));
builder.Services.AddSingleton(services => new SightingStore(
    connectionString, services.GetRequiredService<FindStore>(), sightings, services.GetRequiredService<TimeProvider>()));
builder.Services.AddSingleton(_ => new PowerClimate());
builder.Services.AddSingleton(_ => new OpenMeteo());
builder.Services.AddSingleton(services => new PlantStore(connectionString, world, services.GetRequiredService<TimeProvider>(), deliveries.Writer));
builder.Services.AddSingleton(services => new FollowStore(connectionString, world, services.GetRequiredService<TimeProvider>(), deliveries.Writer));
builder.Services.AddSingleton(services => new VisitStore(connectionString, world, services.GetRequiredService<TimeProvider>(), deliveries.Writer));
builder.Services.AddSingleton(services => new NoteStore(connectionString, services.GetRequiredService<TimeProvider>()));
builder.Services.AddSingleton(services => new GuessStore(
    connectionString, services.GetRequiredService<PlantStore>(), world, services.GetRequiredService<TimeProvider>()));
builder.Services.AddSingleton(services => new Herbarium(
    connectionString, services.GetRequiredService<GardenStore>(), services.GetRequiredService<PlantStore>(), world));
builder.Services.AddSingleton(services => new Families(
    connectionString, services.GetRequiredService<GardenStore>(), services.GetRequiredService<Herbarium>(), world, services.GetRequiredService<TimeProvider>()));
builder.Services.AddSingleton(services => new GiftStore(
    connectionString, services.GetRequiredService<GardenStore>(), services.GetRequiredService<Herbarium>(), services.GetRequiredService<TimeProvider>(), deliveries.Writer));
builder.Services.AddSingleton(services => new PushStore(connectionString, services.GetRequiredService<TimeProvider>()));
builder.Services.AddSingleton(new NoticeStore(connectionString, hasPush: pushSettings is not null));
builder.Services.AddSingleton<Opening>();
builder.Services.AddSingleton<WeatherWatch>();
builder.Services.AddHostedService(services => services.GetRequiredService<WeatherWatch>()); // first, so that plants find weather
builder.Services.AddSingleton<PlantWatch>();
builder.Services.AddHostedService(services => services.GetRequiredService<PlantWatch>());
builder.Services.AddSingleton<LeavingWatch>();
builder.Services.AddHostedService(services => services.GetRequiredService<LeavingWatch>());
builder.Services.AddSingleton<ShelfWatch>();
builder.Services.AddHostedService(services => services.GetRequiredService<ShelfWatch>());
builder.Services.AddSingleton<NewsWatch>();
builder.Services.AddHostedService(services => services.GetRequiredService<NewsWatch>());
builder.Services.AddSingleton<SightingWatch>();
builder.Services.AddHostedService(services => services.GetRequiredService<SightingWatch>());
builder.Services.AddSingleton(services => new ZoneCrosses(connectionString, services.GetRequiredService<TimeProvider>()));
builder.Services.AddSingleton(services => new ParkLife(connectionString, services.GetRequiredService<OpenRegions>(), services.GetRequiredService<TimeProvider>()));
builder.Services.AddSingleton<ParkRequests.Looking>();
builder.Services.AddSingleton<ParkWatch>();
builder.Services.AddHostedService(services => services.GetRequiredService<ParkWatch>());
if (pushSettings is not null)
{
    builder.Services.AddSingleton(deliveries);
    builder.Services.AddSingleton(_ => pushSettings.CreateClient(new SocketsHttpHandler { AllowAutoRedirect = false }));
    builder.Services.AddSingleton<PushSender>();
    builder.Services.AddHostedService(services => services.GetRequiredService<PushSender>());
}

builder.Services.AddProblemDetails();
builder.Services.AddResponseCompression(options => options.EnableForHttps = true);
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false));

    // A request with something missing is refused, not filled in with a default.
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
    options.SerializerOptions.RespectNullableAnnotations = true;
});
SignIn.AddServices(builder.Services, builder.Environment.IsDevelopment());
HostSettings.AddServices(builder);
builder.Services.AddHealthChecks().AddCheck<DatabaseCheck>("database");

var app = builder.Build();

HostSettings.UseVisitorAddress(app);
app.UseExceptionHandler();
app.UseStatusCodePages();
PageFiles.Use(app);

// Only what is large. These repeat nothing from the request, so compressing them over https gives nothing away.
app.UseWhen(
    context => context.Request.Path.Value is { } path
        && (path is "/api/garden" or "/api/herbarium" or "/api/region/wild" or "/api/region/sighting" || path.EndsWith("/replay", StringComparison.Ordinal)
            || path.StartsWith("/api/park", StringComparison.Ordinal)),
    large => large.UseResponseCompression());
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapHealthChecks("/health"); // to anyone, and says no more than one word
var api = app.MapGroup("/api").RequireAuthorization();
SignIn.Map(api);
AccountRequests.Map(api);
GardenRequests.Map(api);
PlantRequests.Map(api);
PlaceRequests.Map(api);
RegionRequests.Map(api);
SightingRequests.Map(api);
VisitRequests.Map(api);
ParkRequests.Map(api);
SeedRequests.Map(api);
GiftRequests.Map(api);
NoteRequests.Map(api);
GuessRequests.Map(api);
NoticeRequests.Map(api);
PushRequests.Map(api, pushSettings);

// Stop now rather than on the first request if a migration is missing.
await app.Services.GetRequiredService<Opening>().StartAsync(() => Required("Gardener:PasswordHash"), app.Lifetime.ApplicationStopping);
await app.RunAsync();
return 0;

string Required(string setting) =>
    builder.Configuration[setting] is { Length: > 0 } value ? value : throw new InvalidOperationException($"The setting {setting} is missing.");

static List<T> ReadFiles<T>(string folder, string names, Func<string, T> parse) =>
    [.. Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, folder), names).Select(path => parse(File.ReadAllText(path)))];

/// <summary>Named so that the tests can start the program.</summary>
public partial class Program;
