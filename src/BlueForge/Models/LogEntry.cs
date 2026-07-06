namespace BlueForge.Models;

/// <summary>A single application-level log line (scan/connect/write/error/etc).</summary>
public sealed class LogEntry
{
    public required DateTimeOffset Timestamp { get; init; }
    public required AppLogLevel Level { get; init; }
    public required string Category { get; init; }
    public required string Message { get; init; }

    public string TimestampDisplay => Timestamp.ToLocalTime().ToString("HH:mm:ss.fff");
    public string Display => $"[{TimestampDisplay}] [{Level}] [{Category}] {Message}";
}
