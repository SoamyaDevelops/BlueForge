using BlueForge.Models;

namespace BlueForge.Services;

/// <summary>Central application event log (scan/connect/disconnect/write/rx/tx/errors...).</summary>
public interface IAppLogService
{
    event EventHandler<LogEntry>? EntryLogged;
    IReadOnlyList<LogEntry> Entries { get; }
    void Log(AppLogLevel level, string category, string message);
    void Info(string category, string message) => Log(AppLogLevel.Info, category, message);
    void Success(string category, string message) => Log(AppLogLevel.Success, category, message);
    void Warning(string category, string message) => Log(AppLogLevel.Warning, category, message);
    void Error(string category, string message) => Log(AppLogLevel.Error, category, message);
    void Clear();
}
