using System.Data;
using Microsoft.Data.SqlClient;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>One connection and transaction. Anything not committed is undone.</summary>
internal sealed class Work : IAsyncDisposable
{
    private readonly SqlConnection _connection;
    private SqlTransaction? _transaction;

    private Work(SqlConnection connection) => _connection = connection;

    public static async Task<Work> StartAsync(string connectionString, CancellationToken cancellationToken)
    {
        var work = new Work(new SqlConnection(connectionString));
        try
        {
            await work._connection.OpenAsync(cancellationToken);
            work._transaction = (SqlTransaction)await work._connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
            return work;
        }
        catch
        {
            await work.DisposeAsync();
            throw;
        }
    }

    public SqlCommand Command(string sql) => new(sql, _connection, _transaction);

    public static void AddTime(SqlCommand command, string name, DateTimeOffset? value)
    {
        var parameter = command.Parameters.Add(name, SqlDbType.DateTimeOffset);
        parameter.Scale = 3;
        parameter.Value = (object?)value ?? DBNull.Value;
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
