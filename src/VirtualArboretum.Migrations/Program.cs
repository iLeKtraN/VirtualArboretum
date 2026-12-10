// Database migration runner (ADR 0006). Applies the forward-only scripts in db/migrations/
// in file-name order and records each one in dbo.schema_version.
//
//   dotnet run --project src/VirtualArboretum.Migrations -- --database <name>                 apply pending scripts
//   dotnet run --project src/VirtualArboretum.Migrations -- --database <name> --dry-run       list pending scripts, change nothing
//   dotnet run --project src/VirtualArboretum.Migrations -- --database <name> --baseline      record all current scripts as applied without running them
//   dotnet run --project src/VirtualArboretum.Migrations -- --database <name> --create-database   create the database first if missing (scratch and CI only)
//
// --database is required: the run prints its target and stops unless the connection string names that
// database and the server confirms it (DB_NAME()) after connecting.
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
//
// Founder genomes (ADR 0014): after the catalogue, every founders/<code>.json is checked against its catalogue
// version (every locus present in sort order, alleles known, values in range and written canonically), turned
// into the canonical text "VA1 C<version>\n<strand 1>\n<strand 2>\n", hashed with SHA-256 and passed to
// dbo.load_founder. A founder already loaded with the same genome is skipped; a founder code reused with a
// different genome is rejected. Founder folder: --founders <path>, otherwise founders/ found by walking up.

using System.Data;
using System.Security.Cryptography;
using System.Globalization;
using System.Text;
using System.Text.Json;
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

// Target guard: the caller names the database it means with --database, and the run stops unless the
// connection string points at exactly that database. A scratch run whose connection string still names
// the real database (or the other way round) fails here instead of changing the wrong one.
var target = new SqlConnectionStringBuilder(connectionString);
Console.WriteLine($"Target: server '{target.DataSource}', database '{target.InitialCatalog}'");
var expectedDatabase = OptionValue(args, "--database");
if (string.IsNullOrWhiteSpace(expectedDatabase))
{
    return Fail("Name the target database with --database <name>. It must match the connection string's database.");
}

if (string.IsNullOrWhiteSpace(target.InitialCatalog)
    || !string.Equals(target.InitialCatalog, expectedDatabase, StringComparison.OrdinalIgnoreCase))
{
    return Fail($"Refusing to run: --database is '{expectedDatabase}' but the connection string points at '{target.InitialCatalog}'.");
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

var foundersPath = OptionValue(args, "--founders") ?? FindFolder(Directory.GetCurrentDirectory(), "founders");
List<FounderFile> founderFiles;
try
{
    founderFiles = foundersPath is null ? [] : ReadFounderFiles(foundersPath, catalogueFiles);
}
catch (InvalidDataException ex)
{
    return Fail(ex.Message);
}

Console.WriteLine(foundersPath is null
    ? "Founders: no founders folder found."
    : $"Founders: {Path.GetFullPath(foundersPath)} ({founderFiles.Count} founder file(s), all valid)");

if (createDatabase)
{
    EnsureDatabase.For.SqlDatabase(connectionString);
}

// Second half of the guard: ask the server which database the connection actually opens.
using (var probe = new SqlConnection(connectionString))
{
    probe.Open();
    using var command = new SqlCommand("SELECT DB_NAME()", probe);
    var connected = command.ExecuteScalar() as string;
    if (!string.Equals(connected, expectedDatabase, StringComparison.OrdinalIgnoreCase))
    {
        return Fail($"Refusing to run: connected to database '{connected}', expected '{expectedDatabase}'.");
    }

    Console.WriteLine($"Connected to '{connected}' as expected.");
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
        ReportFounders(connectionString, founderFiles);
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

try
{
    LoadFounders(connectionString, founderFiles);
}
catch (SqlException ex)
{
    return Fail($"Founder load failed: {ex.Message}");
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

static List<FounderFile> ReadFounderFiles(string folder, List<CatalogueFile> catalogues)
{
    var codePattern = new Regex(@"^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.CultureInvariant);
    var founders = new List<FounderFile>();
    foreach (var path in Directory.GetFiles(folder, "*.json").OrderBy(p => p, StringComparer.Ordinal))
    {
        var fileName = Path.GetFileName(path);
        string Bad(string why) => $"Founder {fileName}: {why}";

        using var json = JsonDocument.Parse(File.ReadAllText(path, Encoding.UTF8));
        var root = json.RootElement;
        var code = root.GetProperty("code").GetString() ?? "";
        if (!codePattern.IsMatch(code) || code.Length > 32 || fileName != code + ".json")
        {
            throw new InvalidDataException(Bad("code must be lower-case letters, digits and hyphens (at most 32) and match the file name."));
        }

        var name = root.GetProperty("name").GetString() ?? "";
        var description = root.GetProperty("description").GetString() ?? "";
        var sortOrder = root.GetProperty("sort_order").GetInt16();
        var version = root.GetProperty("catalogue_version").GetInt32();
        var strands = root.GetProperty("strands").EnumerateArray().Select(e => e.GetString() ?? "").ToList();
        if (name.Length is 0 or > 100 || description.Length is 0 or > 400 || sortOrder <= 0 || sortOrder % 10 != 0)
        {
            throw new InvalidDataException(Bad("needs a name (1 to 100), a description (1 to 400) and a sort_order in steps of 10."));
        }

        var catalogue = catalogues.FirstOrDefault(c => c.Version == version)
            ?? throw new InvalidDataException(Bad($"catalogue version {version} has no file in the catalogue folder."));
        if (strands.Count != 2)
        {
            throw new InvalidDataException(Bad("needs exactly two strands."));
        }

        using var catalogueJson = JsonDocument.Parse(catalogue.Text);
        var loci = catalogueJson.RootElement.GetProperty("loci").EnumerateArray()
            .OrderBy(l => l.GetProperty("sort_order").GetInt32())
            .ToList();

        for (var s = 0; s < 2; s++)
        {
            var pairs = strands[s].Split(' ');
            if (pairs.Length != loci.Count)
            {
                throw new InvalidDataException(Bad($"strand {s + 1} has {pairs.Length} loci; catalogue version {version} has {loci.Count}."));
            }

            for (var i = 0; i < loci.Count; i++)
            {
                var locus = loci[i];
                var locusCode = locus.GetProperty("code").GetString();
                var parts = pairs[i].Split('=');
                if (parts.Length != 2 || parts[0] != locusCode)
                {
                    throw new InvalidDataException(Bad($"strand {s + 1}, position {i + 1}: expected {locusCode}=<value>, found '{pairs[i]}'."));
                }

                var value = parts[1];
                if (locus.GetProperty("kind").GetString() == "discrete")
                {
                    var known = locus.GetProperty("alleles").EnumerateArray().Any(a => a.GetProperty("symbol").GetString() == value);
                    if (!known)
                    {
                        throw new InvalidDataException(Bad($"strand {s + 1}: {locusCode}={value} is not an allele of {locusCode}."));
                    }
                }
                else
                {
                    var range = locus.GetProperty("range");
                    var decimals = range.GetProperty("decimals").GetInt32();
                    if (!decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number)
                        || number.ToString("F" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture) != value)
                    {
                        throw new InvalidDataException(Bad($"strand {s + 1}: {locusCode}={value} is not written with {decimals} decimal place(s)."));
                    }

                    if (number < range.GetProperty("min").GetDecimal() || number > range.GetProperty("max").GetDecimal())
                    {
                        throw new InvalidDataException(Bad($"strand {s + 1}: {locusCode}={value} is outside its range."));
                    }
                }
            }
        }

        var sequence = $"VA1 C{version}\n{strands[0]}\n{strands[1]}\n";
        founders.Add(new FounderFile(code, name, description, sortOrder, version, sequence, SHA256.HashData(Encoding.UTF8.GetBytes(sequence))));
    }

    return founders;
}

static void LoadFounders(string connectionString, List<FounderFile> founders)
{
    if (founders.Count == 0)
    {
        return;
    }

    using var connection = new SqlConnection(connectionString);
    connection.Open();
    foreach (var founder in founders)
    {
        using var command = new SqlCommand("dbo.load_founder", connection) { CommandType = CommandType.StoredProcedure };
        command.Parameters.Add("@code", SqlDbType.VarChar, 32).Value = founder.Code;
        command.Parameters.Add("@name", SqlDbType.NVarChar, 100).Value = founder.Name;
        command.Parameters.Add("@description", SqlDbType.NVarChar, 400).Value = founder.Description;
        command.Parameters.Add("@sort_order", SqlDbType.SmallInt).Value = founder.SortOrder;
        command.Parameters.Add("@catalogue_version", SqlDbType.Int).Value = founder.CatalogueVersion;
        command.Parameters.Add("@format_version", SqlDbType.SmallInt).Value = (short)1;
        command.Parameters.Add("@hash", SqlDbType.Binary, 32).Value = founder.Hash;
        command.Parameters.Add("@sequence", SqlDbType.NVarChar, -1).Value = founder.Sequence;
        var outcome = command.Parameters.Add("@return", SqlDbType.Int);
        outcome.Direction = ParameterDirection.ReturnValue;
        command.ExecuteNonQuery();
        Console.WriteLine((int)outcome.Value == 1
            ? $"Founder {founder.Code} loaded."
            : $"Founder {founder.Code} already loaded, same genome.");
    }
}

static void ReportFounders(string connectionString, List<FounderFile> founders)
{
    if (founders.Count == 0)
    {
        Console.WriteLine("No founders to load.");
        return;
    }

    using var connection = new SqlConnection(connectionString);
    connection.Open();
    using var exists = new SqlCommand("SELECT OBJECT_ID(N'dbo.founder', N'U')", connection);
    var tableExists = exists.ExecuteScalar() is not DBNull;
    foreach (var founder in founders)
    {
        var verdict = "would load (founder table created by a pending script)";
        if (tableExists)
        {
            using var read = new SqlCommand(
                "SELECT g.hash FROM dbo.founder AS f JOIN dbo.genome AS g ON g.genome_id = f.genome_id WHERE f.code = @code", connection);
            read.Parameters.Add("@code", SqlDbType.VarChar, 32).Value = founder.Code;
            verdict = read.ExecuteScalar() is byte[] hash
                ? (hash.AsSpan().SequenceEqual(founder.Hash) ? "already loaded, same genome" : "WOULD BE REJECTED: code loaded with a different genome")
                : "would load";
        }

        Console.WriteLine($"  founder {founder.Code}: {verdict}");
    }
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

internal sealed record FounderFile(string Code, string Name, string Description, short SortOrder, int CatalogueVersion, string Sequence, byte[] Hash);
