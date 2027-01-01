using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;

namespace VirtualArboretum.Persistence.SqlServer;

/// <summary>Who can sign in, and invitations for new gardeners (docs/spec/phase-4.md, M12 and M21; ADR 0047). Passwords come here only as hashes.</summary>
public sealed class AccountStore(string connectionString, TimeProvider clock)
{
    /// <summary>How many guests there can be besides the keeper, invitations included.</summary>
    public const int MostGuests = 10;

    /// <summary>How long a link works.</summary>
    public static readonly TimeSpan LinkLasts = TimeSpan.FromDays(7);

    /// <summary>How long a garden stays after its owner left, so that they can come back (ADR 0047, Y13). dbo.remove_gardener asks for the same.</summary>
    public static readonly TimeSpan LeavingTakes = TimeSpan.FromDays(7);

    private const string Columns = "a.gardener_id, a.public_id, a.name, a.password_hash, a.sign_in_mark, a.is_keeper, a.joined_at, a.access_ended_at, a.leaving_since";
    private const int NameIsTaken = 2601; // a second row in a unique index

    /// <summary>
    /// Gives the gardener who was there before accounts one of their own, with the password they have, and makes them the keeper. Does
    /// nothing once there is a keeper.
    /// </summary>
    /// <param name="gardenerId">The first gardener.</param>
    /// <param name="passwordHash">Asked for only if it is needed.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task EnsureKeeperAsync(long gardenerId, Func<string> passwordHash, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(passwordHash);
        if ((await Work.ReadAsync(connectionString, "SELECT OBJECT_ID('dbo.account');", reader => reader.IsDBNull(0), cancellationToken))[0])
        {
            throw new InvalidOperationException("The database has no table for accounts. Has every migration been applied?");
        }

        if (await FindKeeperAsync(cancellationToken) is not null)
        {
            return;
        }

        await using var work = await Work.StartAsync(connectionString, cancellationToken);
        await using var insert = work.Command("""
            INSERT dbo.account (gardener_id, password_hash, is_keeper, joined_at)
            SELECT gardener_id, @hash, 1, created_at FROM dbo.gardener
            WHERE gardener_id = @gardener_id AND NOT EXISTS (SELECT 1 FROM dbo.account WITH (UPDLOCK, HOLDLOCK) WHERE is_keeper = 1);
            """);
        insert.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = gardenerId;
        insert.Parameters.Add("@hash", SqlDbType.VarChar, 200).Value = passwordHash();
        await insert.ExecuteNonQueryAsync(cancellationToken);
        await work.CommitAsync(cancellationToken);
    }

    /// <summary>The gardener who runs the arboretum, or null before the first start.</summary>
    public async Task<Account?> FindKeeperAsync(CancellationToken cancellationToken = default) =>
        (await Work.ReadAsync(connectionString, $"SELECT {Columns} FROM dbo.account AS a WHERE a.is_keeper = 1;", Read, cancellationToken)).SingleOrDefault();

    /// <summary>A gardener's account, or null.</summary>
    public async Task<Account?> FindAsync(long gardenerId, CancellationToken cancellationToken = default) =>
        (await Work.ReadAsync(
            connectionString, $"SELECT {Columns} FROM dbo.account AS a WHERE a.gardener_id = @id;", Read, cancellationToken, ("@id", gardenerId))).SingleOrDefault();

    /// <summary>The account with a name, whether in capitals or not, or null.</summary>
    public async Task<Account?> FindByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(connectionString, cancellationToken);
        await using var select = work.Command($"SELECT {Columns} FROM dbo.account AS a WHERE a.name = @name;");
        select.Parameters.Add("@name", SqlDbType.NVarChar, 30).Value = name;
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Read(reader) : null;
    }

    /// <summary>Everybody who can sign in.</summary>
    public async Task<IReadOnlyList<long>> ListGardenersAsync(CancellationToken cancellationToken = default) =>
        await Work.ReadAsync(
            connectionString, "SELECT gardener_id FROM dbo.account WHERE access_ended_at IS NULL ORDER BY gardener_id;", reader => reader.GetInt64(0), cancellationToken);

    /// <summary>All guests by name, those whose access has ended too.</summary>
    public async Task<IReadOnlyList<Account>> ListGuestsAsync(CancellationToken cancellationToken = default) =>
        await Work.ReadAsync(connectionString, $"SELECT {Columns} FROM dbo.account AS a WHERE a.is_keeper = 0 ORDER BY a.name;", Read, cancellationToken);

    /// <summary>The links that still work, the newest first.</summary>
    public async Task<IReadOnlyList<Invitation>> ListInvitationsAsync(CancellationToken cancellationToken = default) =>
        await Work.ReadAsync(
            connectionString,
            """
            SELECT i.public_id, a.public_id, i.created_at, i.expires_at
            FROM dbo.invitation AS i LEFT JOIN dbo.account AS a ON a.gardener_id = i.gardener_id
            WHERE i.expires_at > @now ORDER BY i.invitation_id DESC;
            """,
            reader => new Invitation(reader.GetGuid(0), reader.IsDBNull(1) ? null : reader.GetGuid(1), reader.GetDateTimeOffset(2), reader.GetDateTimeOffset(3)),
            cancellationToken,
            ("@now", clock.GetUtcNow()));

    /// <summary>Changes a gardener's name. False if somebody else has it.</summary>
    public async Task<bool> RenameAsync(long gardenerId, string name, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var work = await Work.StartAsync(connectionString, cancellationToken);
            await using var update = work.Command("UPDATE dbo.account SET name = @name WHERE gardener_id = @id;");
            update.Parameters.Add("@id", SqlDbType.BigInt).Value = gardenerId;
            update.Parameters.Add("@name", SqlDbType.NVarChar, 30).Value = name;
            await update.ExecuteNonQueryAsync(cancellationToken);
            await work.CommitAsync(cancellationToken);
            return true;
        }
        catch (SqlException problem) when (problem.Number == NameIsTaken)
        {
            return false;
        }
    }

    /// <summary>Changes a password, which signs that gardener out everywhere, and makes a link for a lost one useless.</summary>
    public async Task SetPasswordAsync(long gardenerId, string passwordHash, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(connectionString, cancellationToken);
        await SetPasswordAsync(work, gardenerId, passwordHash, cancellationToken);
        await work.CommitAsync(cancellationToken);
    }

    /// <summary>
    /// Makes a link for a new guest. Answers null if there are as many guests as there can be. What is in the link is told only here: the
    /// database keeps its hash.
    /// </summary>
    public async Task<NewInvitation?> InviteAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(connectionString, cancellationToken);
        if (!await HasRoomAsync(work, cancellationToken))
        {
            return null;
        }

        var invitation = await AddLinkAsync(work, gardenerId: null, cancellationToken);
        await work.CommitAsync(cancellationToken);
        return invitation;
    }

    /// <summary>Makes a link with which a guest can choose a new password, in place of an earlier one. Null if there is no such guest with access.</summary>
    public async Task<NewInvitation?> InviteBackAsync(Guid guest, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(connectionString, cancellationToken);
        if (await LockGuestAsync(work, guest, cancellationToken) is not { HasAccess: true } account || IsDue(account))
        {
            return null;
        }

        await DeleteLinksAsync(work, account.GardenerId, cancellationToken);
        var invitation = await AddLinkAsync(work, account.GardenerId, cancellationToken);
        await work.CommitAsync(cancellationToken);
        return invitation;
    }

    /// <summary>Makes a link useless. False if it is already.</summary>
    public async Task<bool> WithdrawAsync(Guid invitation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(connectionString, cancellationToken);
        await using var delete = work.Command("DELETE dbo.invitation WHERE public_id = @id;");
        delete.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = invitation;
        var isGone = await delete.ExecuteNonQueryAsync(cancellationToken) == 1;
        await work.CommitAsync(cancellationToken);
        return isGone;
    }

    /// <summary>What a link is for, without using it. Null if it doesn't work, or no longer does.</summary>
    public async Task<LinkPurpose?> LookAtLinkAsync(string secret, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(connectionString, cancellationToken);
        await using var select = work.Command("""
            SELECT a.name FROM dbo.invitation AS i LEFT JOIN dbo.account AS a ON a.gardener_id = i.gardener_id
            WHERE i.secret_hash = @secret AND i.expires_at > @now AND (a.leaving_since IS NULL OR a.leaving_since > @due);
            """);
        AddSecret(select, secret);
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? new LinkPurpose(Work.TextOrNull(reader, 0)) : null;
    }

    /// <summary>Uses a link up: a new guest joins, or one gets a new password. If the name is taken, the link still works.</summary>
    /// <param name="secret">What is in the link.</param>
    /// <param name="name">What a new guest wants to be called. Not read for one who has a name.</param>
    /// <param name="passwordHash">The new password's.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<JoinResult> JoinAsync(string secret, string? name, string passwordHash, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var work = await Work.StartAsync(connectionString, cancellationToken);
            long? gardener;
            await using (var first = work.Command("""
                DECLARE @lock bigint = (SELECT a.gardener_id FROM dbo.account AS a WITH (UPDLOCK)
                    WHERE a.gardener_id = (SELECT gardener_id FROM dbo.invitation WHERE secret_hash = @secret));
                """))
            {
                AddSecret(first, secret); // the account before the link, as everywhere, or two could wait for each other
                await first.ExecuteNonQueryAsync(cancellationToken);
            }

            await using (var use = work.Command("DELETE dbo.invitation OUTPUT deleted.gardener_id WHERE secret_hash = @secret AND expires_at > @now;"))
            {
                AddSecret(use, secret);
                var used = await use.ExecuteScalarAsync(cancellationToken);
                if (used is null)
                {
                    return new JoinResult(JoinOutcome.NoSuchLink, null);
                }

                gardener = used as long?;
            }

            if (gardener is null)
            {
                if (name is null)
                {
                    return new JoinResult(JoinOutcome.NeedsName, null);
                }

                await using var add = work.Command("""
                    INSERT dbo.gardener (display_name) VALUES (N'Gardener');
                    DECLARE @id bigint = SCOPE_IDENTITY();
                    INSERT dbo.account (gardener_id, name, password_hash, joined_at) VALUES (@id, @name, @hash, @now);
                    SELECT @id;
                    """);
                add.Parameters.Add("@name", SqlDbType.NVarChar, 30).Value = name;
                add.Parameters.Add("@hash", SqlDbType.VarChar, 200).Value = passwordHash;
                Work.AddTime(add, "@now", clock.GetUtcNow());
                gardener = (long)(await add.ExecuteScalarAsync(cancellationToken))!;
            }
            else if (await ComeBackAsync(work, gardener.Value, cancellationToken))
            {
                await SetPasswordAsync(work, gardener.Value, passwordHash, cancellationToken);
            }
            else
            {
                return new JoinResult(JoinOutcome.NoSuchLink, null);
            }

            await work.CommitAsync(cancellationToken);
            return new JoinResult(JoinOutcome.Joined, await FindAsync(gardener.Value, cancellationToken));
        }
        catch (SqlException problem) when (problem.Number == NameIsTaken)
        {
            return new JoinResult(JoinOutcome.NameIsTaken, null);
        }
    }

    /// <summary>
    /// Ends a guest's access at once, on every device, and stops notices to their devices. Their garden is closed and stays. False if there is no such guest.
    /// </summary>
    public async Task<bool> EndAccessAsync(Guid guest, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(connectionString, cancellationToken);
        if (await LockGuestAsync(work, guest, cancellationToken) is not { } account)
        {
            return false;
        }

        await DeleteLinksAsync(work, account.GardenerId, cancellationToken);
        await using var update = work.Command("""
            UPDATE dbo.account SET access_ended_at = @now, sign_in_mark = NEWID() WHERE gardener_id = @id AND access_ended_at IS NULL;
            UPDATE dbo.push_subscription SET revoked_at = @now WHERE gardener_id = @id AND revoked_at IS NULL;
            UPDATE dbo.garden_door SET opened_at = NULL WHERE gardener_id = @id;
            """);
        update.Parameters.Add("@id", SqlDbType.BigInt).Value = account.GardenerId;
        Work.AddTime(update, "@now", clock.GetUtcNow());
        await update.ExecuteNonQueryAsync(cancellationToken);
        await work.CommitAsync(cancellationToken);
        return true;
    }

    /// <summary>Gives a guest access again, with the password they had.</summary>
    public async Task<ReturnOutcome> GiveAccessBackAsync(Guid guest, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(connectionString, cancellationToken);
        var hasRoom = await HasRoomAsync(work, cancellationToken); // takes the lock that comes first
        if (await LockGuestAsync(work, guest, cancellationToken) is not { } account)
        {
            return ReturnOutcome.NoSuchGuest;
        }

        if (account.HasAccess)
        {
            return ReturnOutcome.HasAccess;
        }

        if (IsDue(account))
        {
            return ReturnOutcome.NoSuchGuest;
        }

        if (!hasRoom)
        {
            return ReturnOutcome.TooMany;
        }

        // One who left before their access ended goes on leaving, until they sign in.
        await using var update = work.Command("""
            UPDATE dbo.account SET access_ended_at = NULL, leaving_since = IIF(leaving_since >= access_ended_at, NULL, leaving_since) WHERE gardener_id = @id;
            """);
        update.Parameters.Add("@id", SqlDbType.BigInt).Value = account.GardenerId;
        await update.ExecuteNonQueryAsync(cancellationToken);
        await work.CommitAsync(cancellationToken);
        return ReturnOutcome.HasAccess;
    }

    /// <summary>
    /// Somebody leaves. They are signed out everywhere and their garden is closed at once; after <see cref="LeavingTakes"/> it is removed. Answers when,
    /// or null for the keeper, who can't leave.
    /// </summary>
    public async Task<DateTimeOffset?> LeaveAsync(long gardenerId, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(connectionString, cancellationToken);
        await using var update = work.Command("""
            UPDATE dbo.account SET leaving_since = COALESCE(leaving_since, @now), sign_in_mark = NEWID() OUTPUT inserted.leaving_since WHERE gardener_id = @id AND is_keeper = 0;
            UPDATE dbo.push_subscription SET revoked_at = @now WHERE gardener_id = @id AND revoked_at IS NULL;
            UPDATE dbo.garden_door SET opened_at = NULL WHERE gardener_id = @id;
            """);
        update.Parameters.Add("@id", SqlDbType.BigInt).Value = gardenerId;
        Work.AddTime(update, "@now", clock.GetUtcNow());
        if (await update.ExecuteScalarAsync(cancellationToken) is not DateTimeOffset since)
        {
            return null;
        }

        await work.CommitAsync(cancellationToken);
        return since + LeavingTakes;
    }

    /// <summary>Somebody who was leaving stays after all, because they signed in. False if it is too late.</summary>
    public async Task<bool> ComeBackAsync(long gardenerId, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(connectionString, cancellationToken);
        var isBack = await ComeBackAsync(work, gardenerId, cancellationToken);
        await work.CommitAsync(cancellationToken);
        return isBack;
    }

    /// <summary>The keeper removes a guest whose access has ended, after <see cref="LeavingTakes"/>. Asking again changes nothing.</summary>
    /// <returns>When, or null with the reason.</returns>
    public async Task<(RemovalOutcome Outcome, DateTimeOffset? RemovedAt)> RemoveAsync(Guid guest, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(connectionString, cancellationToken);
        if (await LockGuestAsync(work, guest, cancellationToken) is not { } account)
        {
            return (RemovalOutcome.NoSuchGuest, null);
        }

        if (account.HasAccess)
        {
            return (RemovalOutcome.HasAccess, null);
        }

        var since = account.LeavingSince ?? clock.GetUtcNow();
        await SetLeavingAsync(work, account.GardenerId, since, cancellationToken);
        await work.CommitAsync(cancellationToken);
        return (RemovalOutcome.Done, since + LeavingTakes);
    }

    /// <summary>The keeper keeps the garden of a guest whom they meant to remove. Who left of their own accord isn't kept.</summary>
    public async Task<RemovalOutcome> KeepAsync(Guid guest, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.StartAsync(connectionString, cancellationToken);
        if (await LockGuestAsync(work, guest, cancellationToken) is not { } account || IsDue(account))
        {
            return RemovalOutcome.NoSuchGuest;
        }

        if (account.HasLeft)
        {
            return RemovalOutcome.HasLeft;
        }

        await SetLeavingAsync(work, account.GardenerId, null, cancellationToken);
        await work.CommitAsync(cancellationToken);
        return RemovalOutcome.Done;
    }

    /// <summary>Whose seven days are over.</summary>
    public async Task<IReadOnlyList<Guid>> ListDueAsync(CancellationToken cancellationToken = default) =>
        await Work.ReadAsync(
            connectionString, "SELECT public_id FROM dbo.account WHERE leaving_since <= @due ORDER BY gardener_id;", reader => reader.GetGuid(0), cancellationToken,
            ("@due", clock.GetUtcNow() - LeavingTakes));

    /// <summary>Deletes a guest whose seven days are over, with everything of theirs (dbo.remove_gardener). It can't be undone.</summary>
    public async Task DeleteAsync(Guid guest, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var remove = new SqlCommand("dbo.remove_gardener", connection) { CommandType = CommandType.StoredProcedure, CommandTimeout = 300 };
        remove.Parameters.Add("@public_id", SqlDbType.UniqueIdentifier).Value = guest;
        Work.AddTime(remove, "@now", clock.GetUtcNow());
        await remove.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>Deletes a guest who was removed before, and whom a restored backup brought back. False if they aren't there.</summary>
    public async Task<bool> DeleteAgainAsync(Guid guest, CancellationToken cancellationToken = default)
    {
        await using (var work = await Work.StartAsync(connectionString, cancellationToken))
        {
            if (await LockGuestAsync(work, guest, cancellationToken) is not { } account)
            {
                return false;
            }

            await SetLeavingAsync(work, account.GardenerId, clock.GetUtcNow() - LeavingTakes, cancellationToken);
            await work.CommitAsync(cancellationToken);
        }

        await DeleteAsync(guest, cancellationToken);
        return true;
    }

    private bool IsDue(Account account) => account.RemovedAt <= clock.GetUtcNow();

    private async Task<bool> ComeBackAsync(Work work, long gardenerId, CancellationToken cancellationToken)
    {
        await using var update = work.Command("UPDATE dbo.account SET leaving_since = NULL WHERE gardener_id = @id AND (leaving_since IS NULL OR leaving_since > @due);");
        update.Parameters.Add("@id", SqlDbType.BigInt).Value = gardenerId;
        Work.AddTime(update, "@due", clock.GetUtcNow() - LeavingTakes);
        return await update.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private static async Task SetLeavingAsync(Work work, long gardenerId, DateTimeOffset? since, CancellationToken cancellationToken)
    {
        await using var update = work.Command("UPDATE dbo.account SET leaving_since = @since WHERE gardener_id = @id;");
        update.Parameters.Add("@id", SqlDbType.BigInt).Value = gardenerId;
        update.Parameters.Add("@since", SqlDbType.DateTimeOffset).Value = (object?)since ?? DBNull.Value;
        await update.ExecuteNonQueryAsync(cancellationToken);
    }

    // The keeper's row is locked, so that two invitations made at once are counted one after the other.
    private async Task<bool> HasRoomAsync(Work work, CancellationToken cancellationToken)
    {
        await using var count = work.Command("""
            DECLARE @lock bigint = (SELECT gardener_id FROM dbo.account WITH (UPDLOCK) WHERE is_keeper = 1);
            DELETE dbo.invitation WHERE expires_at <= @now;
            SELECT (SELECT COUNT(*) FROM dbo.account WHERE is_keeper = 0 AND access_ended_at IS NULL) + (SELECT COUNT(*) FROM dbo.invitation WHERE gardener_id IS NULL);
            """);
        Work.AddTime(count, "@now", clock.GetUtcNow());
        return (int)(await count.ExecuteScalarAsync(cancellationToken))! < MostGuests;
    }

    private static async Task<Account?> LockGuestAsync(Work work, Guid guest, CancellationToken cancellationToken)
    {
        await using var select = work.Command($"SELECT {Columns} FROM dbo.account AS a WITH (UPDLOCK) WHERE a.public_id = @guest AND a.is_keeper = 0;");
        select.Parameters.Add("@guest", SqlDbType.UniqueIdentifier).Value = guest;
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Read(reader) : null;
    }

    private async Task<NewInvitation> AddLinkAsync(Work work, long? gardenerId, CancellationToken cancellationToken)
    {
        var secret = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        var now = clock.GetUtcNow();
        await using var insert = work.Command("""
            INSERT dbo.invitation (secret_hash, gardener_id, created_at, expires_at)
            OUTPUT inserted.public_id, inserted.expires_at VALUES (@secret, @gardener_id, @now, @expires_at);
            """);
        AddSecret(insert, secret);
        insert.Parameters.Add("@gardener_id", SqlDbType.BigInt).Value = (object?)gardenerId ?? DBNull.Value;
        Work.AddTime(insert, "@expires_at", now + LinkLasts);
        await using var reader = await insert.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return new NewInvitation(reader.GetGuid(0), secret, reader.GetDateTimeOffset(1));
    }

    private static async Task SetPasswordAsync(Work work, long gardenerId, string passwordHash, CancellationToken cancellationToken)
    {
        await using (var update = work.Command("UPDATE dbo.account SET password_hash = @hash, sign_in_mark = NEWID() WHERE gardener_id = @id;"))
        {
            update.Parameters.Add("@id", SqlDbType.BigInt).Value = gardenerId;
            update.Parameters.Add("@hash", SqlDbType.VarChar, 200).Value = passwordHash;
            await update.ExecuteNonQueryAsync(cancellationToken);
        }

        await DeleteLinksAsync(work, gardenerId, cancellationToken);
    }

    private static async Task DeleteLinksAsync(Work work, long gardenerId, CancellationToken cancellationToken)
    {
        await using var delete = work.Command("DELETE dbo.invitation WHERE gardener_id = @id;");
        delete.Parameters.Add("@id", SqlDbType.BigInt).Value = gardenerId;
        await delete.ExecuteNonQueryAsync(cancellationToken);
    }

    private void AddSecret(SqlCommand command, string secret)
    {
        command.Parameters.Add("@secret", SqlDbType.Binary, 32).Value = SHA256.HashData(Encoding.UTF8.GetBytes(secret));
        Work.AddTime(command, "@now", clock.GetUtcNow());
        Work.AddTime(command, "@due", clock.GetUtcNow() - LeavingTakes);
    }

    private static Account Read(SqlDataReader reader) => new(
        reader.GetInt64(0), reader.GetGuid(1), Work.TextOrNull(reader, 2), reader.GetString(3), reader.GetGuid(4), reader.GetBoolean(5), reader.GetDateTimeOffset(6),
        reader.IsDBNull(7), reader.IsDBNull(8) ? null : reader.GetDateTimeOffset(8), !reader.IsDBNull(8) && (reader.IsDBNull(7) || reader.GetDateTimeOffset(8) < reader.GetDateTimeOffset(7)));
}

/// <summary>How somebody signs in.</summary>
/// <param name="GardenerId">Their row in the database.</param>
/// <param name="PublicId">What they are called in addresses.</param>
/// <param name="Name">Their name, or null for a keeper who hasn't chosen one.</param>
/// <param name="PasswordHash">Their password's hash.</param>
/// <param name="SignInMark">Changes when every device has to sign in again.</param>
/// <param name="IsKeeper">Whether they run the arboretum and can invite.</param>
/// <param name="JoinedAt">When they joined.</param>
/// <param name="HasAccess">Whether they can sign in.</param>
/// <param name="LeavingSince">When they left, or the keeper removed them. Null while they stay.</param>
/// <param name="HasLeft">Whether they left of their own accord.</param>
public sealed record Account(
    long GardenerId, Guid PublicId, string? Name, string PasswordHash, Guid SignInMark, bool IsKeeper, DateTimeOffset JoinedAt, bool HasAccess,
    DateTimeOffset? LeavingSince, bool HasLeft)
{
    /// <summary>When everything of theirs is deleted, or null while they stay.</summary>
    public DateTimeOffset? RemovedAt => LeavingSince + AccountStore.LeavingTakes;
}

/// <summary>A link that still works.</summary>
/// <param name="Id">To withdraw it by.</param>
/// <param name="Guest">Whose lost password it replaces, or null to join.</param>
/// <param name="CreatedAt">When it was made.</param>
/// <param name="ExpiresAt">Until when it works.</param>
public sealed record Invitation(Guid Id, Guid? Guest, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt);

/// <summary>A link just made.</summary>
/// <param name="Id">To withdraw it by.</param>
/// <param name="Secret">What goes into the link. It is told once.</param>
/// <param name="ExpiresAt">Until when it works.</param>
public sealed record NewInvitation(Guid Id, string Secret, DateTimeOffset ExpiresAt);

/// <summary>What a link is for.</summary>
/// <param name="Name">Who gets a new password with it, or null if it is for a new guest.</param>
public sealed record LinkPurpose(string? Name);

/// <summary>What came of using a link.</summary>
/// <param name="Outcome">Whether it worked, and why not.</param>
/// <param name="Account">Whose it is, if it worked.</param>
public sealed record JoinResult(JoinOutcome Outcome, Account? Account);

/// <summary>Whether a link worked, and why not.</summary>
public enum JoinOutcome
{
    /// <summary>They can sign in.</summary>
    Joined,

    /// <summary>It was used, withdrawn or replaced, has expired, or never was.</summary>
    NoSuchLink,

    /// <summary>A new guest has to say what they want to be called.</summary>
    NeedsName,

    /// <summary>Somebody else is called so.</summary>
    NameIsTaken,
}

/// <summary>Whether a guest is removed or kept, and why not.</summary>
public enum RemovalOutcome
{
    /// <summary>It is as asked.</summary>
    Done,

    /// <summary>Their access has to end first.</summary>
    HasAccess,

    /// <summary>They left of their own accord.</summary>
    HasLeft,

    /// <summary>There is no such guest, or no longer.</summary>
    NoSuchGuest,
}

/// <summary>Whether a guest has access again, and why not.</summary>
public enum ReturnOutcome
{
    /// <summary>They can sign in.</summary>
    HasAccess,

    /// <summary>There are as many guests as there can be.</summary>
    TooMany,

    /// <summary>There is no such guest.</summary>
    NoSuchGuest,
}
