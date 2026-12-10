// Database migration runner (ADR 0006). Applies the forward-only scripts in db/migrations/
// in file-name order and records each one in dbo.schema_version.
//
//   dotnet run --project src/VirtualArboretum.Migrations                 apply pending scripts
//   dotnet run --project src/VirtualArboretum.Migrations -- --dry-run     list pending scripts, change nothing
//   dotnet run --project src/VirtualArboretum.Migrations -- --baseline    record all current scripts as applied without running them
//   dotnet run --project src/VirtualArboretum.Migrations -- --create-database   create the database first if missing (scratch and CI only)
//
// Connection string: ConnectionStrings:VirtualArboretum from user secrets (local) or the
// environment variable ConnectionStrings__VirtualArboretum (CI, host). Never commit it.
// Scripts folder: --scripts <path>, otherwise db/migrations found by walking up from the current directory.
//
// Gene catalogue (ADR 0012, 0013): after the scripts, every catalogue/gene-catalogue.vNNNN.json is passed in
// version order to dbo.load_gene_catalogue. The hash is SHA-256 of the file text with any byte-order mark
// removed and LF line endings. A version already loaded with the same content is skipped; the same version
// with different content, or a version not above every loaded one, is rejected and the run fails.
// Catalogue folder: --catalogue <path>, otherwise catalogue/ found by walking up. --baseline skips it.

using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using DbUp;
using DbUp.Engine;
using DbUp.ScriptProviders;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

const string JournalSchema = "dbo";
const string JournalTable = "schema_version";

var dryRun = args.Contains("--dry-run");
var baseline = args.Contains("--baseline");
var createDatabase = args.Contains("--create-database");

if (dryRun && baseline)
{
    return Fail("Use either --dry-run or --baseline, not both.");
}

var configuration = new ConfigurationBuilder()
    .AddUserSecrets(typeof(Program).Assembly, optional: true)
    .AddEnvironmentVariables()
    .Build();

var connectionString = configuration.GetConnectionString("VirtualArboretum");
if (string.IsNullOrWhiteSpace(connectionString))
{
    return Fail("No connection string. Set ConnectionStrings:VirtualArboretum in user secrets or ConnectionStrings__VirtualArboretum in the environment.");
}

var scriptsPath = OptionValue(args, "--scripts") ?? FindFolder(Directory.GetCurrentDirectory(), "db", "migrations");
if (scriptsPath is null || !Directory.Exists(scriptsPath))
{
    return Fail("Could not find db/migrations. Run from inside the repository or pass --scripts <path>.");
}

Console.WriteLine($"Scripts: {Path.GetFullPath(scriptsPath)}");

var cataloguePath = OptionValue(args, "--catalogue") ?? FindFolder(Directory.GetCurrentDirectory(), "catalogue");
List<CatalogueFile> catalogueFiles;
try
{
    catalogueFiles = cataloguePath is null ? [] : ReadCatalogueFiles(cataloguePath);
}
catch (InvalidDataException ex)
{
    return Fail(ex.Message);
}

Console.WriteLine(cataloguePath is null
    ? "Catalogue: no catalogue folder found."
    : $"Catalogue: {Path.GetFullPath(cataloguePath)} ({catalogueFiles.Count} version file(s))");

if (createDatabase)
{
    EnsureDatabase.For.SqlDatabase(connectionString);
}

var upgrader = DeployChanges.To
    .SqlDatabase(connectionString)
    .WithScriptsFromFileSystem(scriptsPath, new FileSystemScriptOptions
    {
        IncludeSubDirectories = false,
        Filter = path => path.EndsWith(".sql", StringComparison.OrdinalIgnoreCase),
    })
    .JournalToSqlTable(JournalSchema, JournalTable)
    .WithoutTransaction()      // scripts own their transactions (0001 does)
    .WithVariablesDisabled()   // no $name$ substitution in plain SQL
    .LogToConsole()
    .Build();

var pending = upgrader.GetScriptsToExecute();

if (dryRun)
{
    Console.WriteLine(pending.Count == 0 ? "Nothing pending." : $"{pending.Count} pending:");
    foreach (var script in pending)
    {
        Console.WriteLine($"  {script.Name}");
    }

    if (!baseline)
    {
        ReportCatalogue(connectionString, catalogueFiles);
    }

    return 0;
}

if (pending.Count == 0)
{
    Console.WriteLine("Nothing pending.");
}
else
{
    DatabaseUpgradeResult result = baseline ? upgrader.MarkAsExecuted() : upgrader.PerformUpgrade();

    if (!result.Successful)
    {
        return Fail(result.Error?.ToString() ?? "Migration failed.");
    }

    Console.WriteLine(baseline
        ? $"Baselined {pending.Count} script(s): recorded in {JournalSchema}.{JournalTable} without running them."
        : $"Applied {pending.Count} script(s).");
}

if (baseline)
{
    return 0;
}

try
{
    LoadCatalogue(connectionString, catalogueFiles);
}
catch (SqlException ex)
{
    return Fail($"Catalogue load failed: {ex.Message}");
}

return 0;

static List<CatalogueFile> ReadCatalogueFiles(string folder)
{
    var pattern = new Regex(@"^gene-catalogue\.v(\d{4})\.json$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    var files = new List<CatalogueFile>();
    foreach (var path in Directory.GetFiles(folder, "*.json"))
    {
        var match = pattern.Match(Path.GetFileName(path));
        if (!match.Success)
        {
            throw new InvalidDataException($"Unexpected file in the catalogue folder: {Path.GetFileName(path)}. Name versions gene-catalogue.vNNNN.json.");
        }

        // Strip a byte-order mark and normalise line endings so a checkout or editor can't change the hash (ADR 0013, Decision 4).
        var text = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
            .GetString(File.ReadAllBytes(path))
            .TrimStart('\uFEFF')
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace("\r", "\n", StringComparison.Ordinal);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        files.Add(new CatalogueFile(int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), Path.GetFileName(path), text, hash));
    }

    var duplicate = files.GroupBy(f => f.Version).FirstOrDefault(g => g.Count() > 1);
    if (duplicate is not null)
    {
        throw new InvalidDataException($"Catalogue version {duplicate.Key} appears in more than one file.");
    }

    return [.. files.OrderBy(f => f.Version)];
}

static void LoadCatalogue(string connectionString, List<CatalogueFile> files)
{
    if (files.Count == 0)
    {
        return;
    }

    using var connection = new SqlConnection(connectionString);
    connection.Open();
    foreach (var file in files)
    {
        using var command = new SqlCommand("dbo.load_gene_catalogue", connection) { CommandType = CommandType.StoredProcedure };
        command.Parameters.Add("@catalogue_version", SqlDbType.Int).Value = file.Version;
        command.Parameters.Add("@content_hash", SqlDbType.Binary, 32).Value = file.Hash;
        command.Parameters.Add("@document", SqlDbType.NVarChar, -1).Value = file.Text;
        var outcome = command.Parameters.Add("@return", SqlDbType.Int);
        outcome.Direction = ParameterDirection.ReturnValue;
        command.ExecuteNonQuery();
        Console.WriteLine((int)outcome.Value == 1
            ? $"Catalogue version {file.Version} loaded ({file.Name})."
            : $"Catalogue version {file.Version} already loaded, same content.");
    }
}

static void ReportCatalogue(string connectionString, List<CatalogueFile> files)
{
    if (files.Count == 0)
    {
        Console.WriteLine("No catalogue versions to load.");
        return;
    }

    var loaded = new Dictionary<int, byte[]>();
    using (var connection = new SqlConnection(connectionString))
    {
        connection.Open();
        using var exists = new SqlCommand("SELECT OBJECT_ID(N'dbo.catalogue_version', N'U')", connection);
        if (exists.ExecuteScalar() is DBNull)
        {
            Console.WriteLine("Catalogue tables don't exist yet (created by a pending script). Would load:");
            foreach (var file in files)
            {
                Console.WriteLine($"  version {file.Version} ({file.Name})");
            }

            return;
        }

        using var read = new SqlCommand("SELECT catalogue_version, content_hash FROM dbo.catalogue_version", connection);
        using var reader = read.ExecuteReader();
        while (reader.Read())
        {
            loaded[reader.GetInt32(0)] = (byte[])reader[1];
        }
    }

    var highest = loaded.Count == 0 ? 0 : loaded.Keys.Max();
    foreach (var file in files)
    {
        var verdict = loaded.TryGetValue(file.Version, out var hash)
            ? (hash.AsSpan().SequenceEqual(file.Hash) ? "already loaded, same content" : "WOULD BE REJECTED: loaded with different content")
            : (file.Version > highest ? "would load" : "WOULD BE REJECTED: not above every loaded version");
        Console.WriteLine($"  catalogue version {file.Version}: {verdict}");
        if (verdict == "would load")
        {
            highest = file.Version;
        }
    }
}

static string? OptionValue(string[] args, string name)
{
    var index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
}

static string? FindFolder(string start, params string[] parts)
{
    for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
    {
        var candidate = Path.Combine([dir.FullName, .. parts]);
        if (Directory.Exists(candidate))
        {
            return candidate;
        }
    }

    return null;
}

static int Fail(string message)
{
    Console.Error.WriteLine(message);
    return 1;
}

internal sealed record CatalogueFile(int Version, string Name, string Text, byte[] Hash);
