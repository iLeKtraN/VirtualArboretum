using System.Data;
using System.Diagnostics;
using System.Reflection;
using Microsoft.Data.SqlClient;
using VirtualArboretum.Environment.Fixed;
using VirtualArboretum.Persistence.SqlServer;
using VirtualArboretum.Plant.Core.Genetics;
using VirtualArboretum.Plant.Core.Rules;
using VirtualArboretum.Plant.Core.Tests.Genetics;
using VirtualArboretum.Tests.Shared;

[assembly: AssemblyFixture(typeof(TestDatabase))]

namespace VirtualArboretum.Tests.Shared;

/// <summary>
/// A new database for each test run, built by the migration runner from the repository's own scripts and dropped at
/// the end. The server comes from <see cref="ServerVariable"/>; without it these tests are skipped. The database is
/// always one this class has just named, whatever database the variable mentions.
/// </summary>
public sealed class TestDatabase : IAsyncLifetime
{
    public const string ServerVariable = "VIRTUALARBORETUM_TEST_SERVER";

    private static readonly string? Server = System.Environment.GetEnvironmentVariable(ServerVariable);

    private readonly string _name = $"VirtualArboretum_test_{Guid.NewGuid():N}";
    private string? _connectionString;

    public static CoreRules Rules { get; } =
        CoreRules.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "core-rules.v0004.json")));

    public static GardenRules GardenRules { get; } = GardenRules.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "garden-rules.json")));

    public static PlantWorld World { get; } = CreateWorld(GardenRules);

    /// <summary>The same world with other numbers for the garden.</summary>
    public static PlantWorld CreateWorld(GardenRules gardenRules, WildWorld? wild = null) =>
        new([TestGenetics.Catalogue, TestGenetics.BreedingCatalogue, TestShrub.Catalogue, TestTree.Catalogue], [Rules], compressionFactor: 9, new FixedEnvironment(), gardenRules) { Wild = wild };

    /// <summary>The database, or a skipped test if there is no server.</summary>
    public string ConnectionString
    {
        get
        {
            Assert.SkipWhen(_connectionString is null, $"Set {ServerVariable} to a SQL Server 2025 connection string to run the database tests.");
            return _connectionString;
        }
    }

    public async ValueTask InitializeAsync()
    {
        if (string.IsNullOrWhiteSpace(Server))
        {
            return;
        }

        var connectionString = new SqlConnectionStringBuilder(Server) { InitialCatalog = _name }.ConnectionString;
        await MigrateAsync(connectionString);
        _connectionString = connectionString;
    }

    public async ValueTask DisposeAsync()
    {
        if (string.IsNullOrWhiteSpace(Server))
        {
            return;
        }

        SqlConnection.ClearAllPools();
        await using var connection = new SqlConnection(new SqlConnectionStringBuilder(Server) { InitialCatalog = "master" }.ConnectionString);
        await connection.OpenAsync();
        await using var drop = new SqlCommand(
            $"IF DB_ID('{_name}') IS NOT NULL BEGIN ALTER DATABASE [{_name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_name}]; END", connection);
        await drop.ExecuteNonQueryAsync();
    }

    public async Task<long> AddGardenerAsync() =>
        (long)(await ScalarAsync("INSERT dbo.gardener (display_name) OUTPUT inserted.gardener_id VALUES (N'Test');"))!;

    /// <summary>Loads a genome as a founder, so that it can be planted.</summary>
    public async Task AddFounderAsync(string code, Genome genome)
    {
        var sortOrder = (short)((short)(await ScalarAsync("SELECT MAX(sort_order) FROM dbo.founder;"))! + 10);
        await using var connection = await OpenAsync();
        await using var command = new SqlCommand("dbo.load_founder", connection) { CommandType = CommandType.StoredProcedure };
        command.Parameters.AddWithValue("@code", code);
        command.Parameters.AddWithValue("@name", code);
        command.Parameters.AddWithValue("@description", "For a test.");
        command.Parameters.AddWithValue("@sort_order", sortOrder);
        command.Parameters.AddWithValue("@catalogue_version", genome.Catalogue.Version);
        command.Parameters.AddWithValue("@format_version", (short)Genome.FormatVersion);
        command.Parameters.AddWithValue("@hash", genome.Hash.ToArray());
        command.Parameters.AddWithValue("@sequence", genome.CanonicalText);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<object?> ScalarAsync(string sql, params (string Name, object Value)[] parameters) =>
        (await RowsAsync(sql, parameters)).FirstOrDefault()?[0];

    public async Task<List<object[]>> RowsAsync(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = await OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        var rows = new List<object[]>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var row = new object[reader.FieldCount];
            reader.GetValues(row);
            rows.Add(row);
        }

        return rows;
    }

    private async Task<SqlConnection> OpenAsync()
    {
        var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        return connection;
    }

    private async Task MigrateAsync(string connectionString)
    {
        var files = Path.Combine(AppContext.BaseDirectory, "TestDatabase");
        var start = new ProcessStartInfo("dotnet")
        {
            ArgumentList =
            {
                typeof(TestDatabase).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(item => item.Key == "MigrationRunner").Value!,
                "--database", _name, "--create-database",
                "--scripts", Path.Combine(files, "migrations"),
                "--catalogue", Path.Combine(files, "catalogue"),
                "--founders", Path.Combine(files, "founders"),
            },
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.Environment["ConnectionStrings__VirtualArboretum"] = connectionString;

        using var runner = Process.Start(start)!;
        var output = runner.StandardOutput.ReadToEndAsync();
        var errors = runner.StandardError.ReadToEndAsync();
        await runner.WaitForExitAsync();
        if (runner.ExitCode != 0)
        {
            throw new InvalidOperationException($"The migration runner failed.\n{await output}\n{await errors}");
        }
    }
}
