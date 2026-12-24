// The gardener's API (SPEC §7, ADR 0023).
//
//   dotnet run --project src/VirtualArboretum.Api                     serve
//   dotnet run --project src/VirtualArboretum.Api -- hash-password    ask for a password and print the setting to store
//
// Settings: ConnectionStrings:VirtualArboretum, Gardener:PasswordHash and Plants:CompressionFactor. The first two are
// secrets: user secrets locally, environment variables on the host. Never commit them.

using System.Text.Json;
using System.Text.Json.Serialization;
using VirtualArboretum.Api;
using VirtualArboretum.Environment.Fixed;
using VirtualArboretum.Persistence.SqlServer;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Rules;

if (args is ["hash-password"])
{
    return PasswordTool.Run(Console.In, Console.Out, Console.Error);
}

var builder = WebApplication.CreateBuilder(args);

var connectionString = Required("ConnectionStrings:VirtualArboretum");
var signIn = new SignIn(Required("Gardener:PasswordHash"));
var world = new PlantWorld(
    ReadFiles("catalogue", GeneCatalogue.Parse),
    ReadFiles("rules", CoreRules.Parse),
    builder.Configuration.GetValue<double>("Plants:CompressionFactor"),
    new FixedEnvironment());

builder.Services.AddSingleton(signIn);
builder.Services.AddSingleton(world);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(new GardenStore(connectionString));
builder.Services.AddSingleton(services => new PlantStore(connectionString, world, services.GetRequiredService<TimeProvider>()));
builder.Services.AddSingleton(new NoticeStore(connectionString));
builder.Services.AddSingleton<Gardener>();
builder.Services.AddSingleton<PlantWatch>();
builder.Services.AddHostedService(services => services.GetRequiredService<PlantWatch>());
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false));

    // A request with something missing is refused, not filled in with a default.
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
    options.SerializerOptions.RespectNullableAnnotations = true;
});
SignIn.AddServices(builder.Services, builder.Environment.IsDevelopment());

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

var api = app.MapGroup("/api").RequireAuthorization();
SignIn.Map(api);
PlantRequests.Map(api);
NoticeRequests.Map(api);

// Stop now rather than on the first request if a migration is missing.
await app.Services.GetRequiredService<Gardener>().StartAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();
return 0;

string Required(string setting) =>
    builder.Configuration[setting] is { Length: > 0 } value ? value : throw new InvalidOperationException($"The setting {setting} is missing.");

static List<T> ReadFiles<T>(string folder, Func<string, T> parse) =>
    [.. Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, folder), "*.json").Select(path => parse(File.ReadAllText(path)))];

/// <summary>Named so that the tests can start the program.</summary>
public partial class Program;
