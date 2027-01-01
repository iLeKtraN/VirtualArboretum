using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>Where the list of removed gardens is kept, or null where there is none to keep.</summary>
internal sealed record RemovedFolder(string? Path);

/// <summary>
/// Removes gardens for good, and remembers their numbers in a file beside the backups, because a restored backup would bring them back (ADR 0047, 6B).
/// The numbers are random and say nothing of whose they were.
/// </summary>
internal sealed partial class RemovedGardens(RemovedFolder folder, AccountStore accounts, ILogger<RemovedGardens> log)
{
    private readonly string? _file = folder.Path is null ? null : Path.Combine(folder.Path, "removed-gardens.txt");

    /// <summary>Removes one whose seven days are over. The number is written first: if that fails nothing is removed, and it is tried again.</summary>
    public async Task RemoveAsync(Guid guest, CancellationToken cancellationToken)
    {
        if (_file is null)
        {
            LogNotRemembered();
        }
        else if (!(await ReadAsync(cancellationToken)).Contains(guest))
        {
            await using var file = new FileStream(_file, FileMode.Append, FileAccess.Write, FileShare.Read);
            await using (var writer = new StreamWriter(file, leaveOpen: true))
            {
                await writer.WriteAsync($"\n{guest}\n"); // on a line of its own even after one that was cut short
            }

            file.Flush(flushToDisk: true);
        }

        await accounts.DeleteAsync(guest, cancellationToken);
        LogRemoved();
    }

    /// <summary>Removes again whoever is in the file and in the database. Called before the program serves anybody.</summary>
    public async Task RemoveAgainAsync(CancellationToken cancellationToken)
    {
        foreach (var guest in await ReadAsync(cancellationToken))
        {
            if (await accounts.DeleteAgainAsync(guest, cancellationToken))
            {
                LogRemovedAgain();
            }
        }
    }

    private async Task<HashSet<Guid>> ReadAsync(CancellationToken cancellationToken) => _file is null || !File.Exists(_file)
        ? []
        : [.. (await File.ReadAllLinesAsync(_file, cancellationToken)).Select(line => Guid.TryParse(line, out var guest) ? guest : Guid.Empty).Where(guest => guest != Guid.Empty)];

    [LoggerMessage(LogLevel.Information, "Somebody who left is removed, with everything of theirs.")]
    private partial void LogRemoved();

    [LoggerMessage(LogLevel.Warning, "A restored backup held a garden that was removed. It is removed again.")]
    private partial void LogRemovedAgain();

    [LoggerMessage(LogLevel.Warning, "Host:RemovedFolder isn't set, so if a backup is restored, a garden that was removed comes back.")]
    private partial void LogNotRemembered();
}
