using System.Data;
using Microsoft.Data.SqlClient;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>One connection and transaction. Anything not committed is undone.</summary>
internal sealed class Work : IAsyncDisposable
{
    private readonly SqlConnection _connection;
    private readonly string _connectionString;
    private SqlTransaction? _transaction;

    private Work(string connectionString) => (_connectionString, _connection) = (connectionString, new SqlConnection(connectionString));

    /// <summary>
    /// For reading many things as they all were at one moment. It holds no locks and waits for none (migration 0032), and it can't change anything
    /// that somebody else changes meanwhile, so nothing should be written in it.
    /// </summary>
    public static Task<Work> StartReadingAsync(string connectionString, CancellationToken cancellationToken) =>
        StartAsync(connectionString, IsolationLevel.Snapshot, cancellationToken);

    public static Task<Work> StartAsync(string connectionString, CancellationToken cancellationToken) =>
        StartAsync(connectionString, IsolationLevel.ReadCommitted, cancellationToken);

    private static async Task<Work> StartAsync(string connectionString, IsolationLevel isolation, CancellationToken cancellationToken)
    {
        var work = new Work(connectionString);
        try
        {
            await work._connection.OpenAsync(cancellationToken);
            work._transaction = (SqlTransaction)await work._connection.BeginTransactionAsync(isolation, cancellationToken);
            return work;
        }
        catch
        {
            await work.DisposeAsync();
            throw;
        }
    }

    /// <summary>
    /// Another transaction beside this one, for what holds even if this one is undone. Nothing that this one has changed may be touched in it.
    /// </summary>
    public Task<Work> StartAnotherAsync(CancellationToken cancellationToken) => StartAsync(_connectionString, cancellationToken);

    /// <summary>Notices to send once this is committed.</summary>
    public List<long> Deliveries { get; } = [];

    public SqlCommand Command(string sql) => new(sql, _connection, _transaction);

    public static void AddTime(SqlCommand command, string name, DateTimeOffset? value)
    {
        var parameter = command.Parameters.Add(name, SqlDbType.DateTimeOffset);
        parameter.Scale = 3;
        parameter.Value = (object?)value ?? DBNull.Value;
    }

    public static string? TextOrNull(SqlDataReader reader, int column) => reader.IsDBNull(column) ? null : reader.GetString(column);

    /// <summary>Reads rows without a transaction. A parameter is a <see cref="Guid"/>, a <see cref="long"/> or a time.</summary>
    public static async Task<List<T>> ReadAsync<T>(
        string connectionString, string sql, Func<SqlDataReader, T> read, CancellationToken cancellationToken, params (string Name, object Value)[] parameters)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            if (value is DateTimeOffset time)
            {
                AddTime(command, name, time);
            }
            else
            {
                command.Parameters.Add(name, value is Guid ? SqlDbType.UniqueIdentifier : SqlDbType.BigInt).Value = value;
            }
        }

        var rows = new List<T>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(read(reader));
        }

        return rows;
    }

    public Task CommitAsync(CancellationToken cancellationToken) => _transaction!.CommitAsync(cancellationToken);

    public async ValueTask DisposeAsync()
    {
        if (_transaction is not null)
        {
            await _transaction.DisposeAsync();
        }

        await _connection.DisposeAsync();
    }
}
