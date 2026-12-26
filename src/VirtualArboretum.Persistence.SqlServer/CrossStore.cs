using System.Data;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>The gardener's crosses and what they are called (docs/spec/phase-3.md, F24).</summary>
public sealed class CrossStore
{
    private readonly string _connectionString;

    /// <summary>Uses a database that has every migration applied.</summary>
    public CrossStore(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
    }

    /// <summary>The cross that a pollination by hand made for the first time, or null if there was one like it, or none came of it.</summary>
    /// <param name="plantId">The plant that got the pollen.</param>
    /// <param name="requestId">The request, as it was given to <see cref="PlantStore.PollinateAsync"/>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<CrossName?> FindNewAsync(Guid plantId, Guid requestId, CancellationToken cancellationToken = default) => (await Work.ReadAsync(
        _connectionString,
        $"""
        SELECT {PlantKind.ColumnsOf("new")}
        FROM dbo.plant AS p
        JOIN dbo.pollination AS new_pod ON new_pod.plant_id = p.plant_id AND new_pod.client_request_id = @request_id
        {PlantKind.JoinsOfSeeds("new")}
        WHERE p.public_id = @plant_id
          AND NOT EXISTS (SELECT 1 FROM dbo.pollination AS o WHERE o.bred_cross_id = new_pod.bred_cross_id AND o.pollination_id < new_pod.pollination_id);
        """,
        reader => PlantKind.Read(reader, 0).Cross,
        cancellationToken,
        ("@plant_id", plantId),
        ("@request_id", requestId))).FirstOrDefault();

    /// <summary>Gives a cross a name, at any time.</summary>
    /// <param name="gardenerId">Whose cross.</param>
    /// <param name="crossId">Which.</param>
    /// <param name="name">Its name, or null to give it back its made-up one.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<NamingOutcome> RenameAsync(long gardenerId, Guid crossId, string? name, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(_connectionString, cancellationToken);
        await using (var garden = work.Command("SELECT gardener_id FROM dbo.gardener WITH (UPDLOCK, ROWLOCK) WHERE gardener_id = @gardener_id;"))
        {
            garden.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
            await garden.ExecuteScalarAsync(cancellationToken);
        }

        if (name is not null && await Crosses.IsTakenAsync(work, gardenerId, name, crossId, cancellationToken))
        {
            return NamingOutcome.NameIsTaken;
        }

        await using var update = work.Command(
            "UPDATE dbo.bred_cross SET name = ISNULL(@name, made_up_name) WHERE public_id = @public_id AND gardener_id = @gardener_id;");
        update.Parameters.Add("@name", SqlDbType.NVarChar, 40).Value = (object?)name ?? DBNull.Value;
        update.Parameters.Add("@public_id", SqlDbType.UniqueIdentifier).Value = crossId;
        update.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        var isFound = await update.ExecuteNonQueryAsync(cancellationToken) == 1;
        await work.CommitAsync(cancellationToken);
        return isFound ? NamingOutcome.Named : NamingOutcome.NoSuchCross;
    }
}

/// <summary>Whether a cross got its name, and why not.</summary>
public enum NamingOutcome
{
    /// <summary>It has the name.</summary>
    Named,

    /// <summary>Another cross or one of the kinds is called that.</summary>
    NameIsTaken,

    /// <summary>The gardener has no such cross.</summary>
    NoSuchCross,
}
