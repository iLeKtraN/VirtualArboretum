using System.Globalization;

namespace VirtualArboretum.Api;

/// <summary>Writes the log to one file a day (UTC), as well as to the console, and keeps 14 days (ADR 0026, H5).</summary>
internal sealed class DailyLogFiles : ILoggerProvider
{
    private const int DaysKept = 14;

    private readonly string _folder;
    private readonly TimeProvider _clock;
    private readonly Lock _gate = new();
    private StreamWriter? _file;
    private DateOnly _day;

    public DailyLogFiles(string folder, TimeProvider clock)
    {
        (_folder, _clock) = (folder, clock);
        Directory.CreateDirectory(folder);
    }

    public ILogger CreateLogger(string categoryName) => new Logger(this, categoryName);

    public void Dispose()
    {
        lock (_gate)
        {
            _file?.Dispose();
            _file = null;
        }
    }

    private static string NameOf(DateOnly day) => string.Create(CultureInfo.InvariantCulture, $"arboretum-{day:yyyy-MM-dd}.log");

    private void Write(LogLevel level, string category, string message, Exception? problem)
    {
        var now = _clock.GetUtcNow();
        var line = string.Create(CultureInfo.InvariantCulture, $"{now:yyyy-MM-dd'T'HH:mm:ss.fff'Z'} {level} {category}: {message}");
        lock (_gate)
        {
            // A full disk must not stop the program: the console still gets the line.
            try
            {
                var today = DateOnly.FromDateTime(now.UtcDateTime);
                if (_file is null || _day != today)
                {
                    _file?.Dispose();
                    _file = null;
                    _file = new StreamWriter(Path.Combine(_folder, NameOf(today)), append: true) { AutoFlush = true };
                    _day = today;
                    RemoveOld(today);
                }

                _file.WriteLine(problem is null ? line : $"{line}{System.Environment.NewLine}{problem}");
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    private void RemoveOld(DateOnly today)
    {
        var oldest = NameOf(today.AddDays(1 - DaysKept));
        foreach (var path in Directory.GetFiles(_folder, "arboretum-????-??-??.log"))
        {
            if (string.CompareOrdinal(Path.GetFileName(path), oldest) < 0)
            {
                File.Delete(path);
            }
        }
    }

    private sealed class Logger(DailyLogFiles files, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            files.Write(logLevel, category, formatter(state, exception), exception);
    }
}
