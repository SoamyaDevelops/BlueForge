using System.Collections.Concurrent;
using BlueForge.Models;

namespace BlueForge.Services;

public sealed class AppLogService : IAppLogService
{
    private readonly ConcurrentQueue<LogEntry> _entries = new();
    private readonly object _lock = new();
    private readonly List<LogEntry> _snapshot = new();

    public event EventHandler<LogEntry>? EntryLogged;

    public IReadOnlyList<LogEntry> Entries
    {
        get { lock (_lock) { return _snapshot.ToList(); } }
    }

    public void Log(AppLogLevel level, string category, string message)
    {
        var entry = new LogEntry
        {
            Timestamp = DateTimeOffset.Now,
            Level = level,
            Category = category,
            Message = message
        };
        _entries.Enqueue(entry);
        lock (_lock) { _snapshot.Add(entry); }
        EntryLogged?.Invoke(this, entry);
    }

    public void Clear()
    {
        lock (_lock) { _snapshot.Clear(); }
        while (_entries.TryDequeue(out _)) { }
    }
}
