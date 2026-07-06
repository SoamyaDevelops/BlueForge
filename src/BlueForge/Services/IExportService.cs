using BlueForge.Models;

namespace BlueForge.Services;

/// <summary>Exports packet/log collections to TXT or JSON files on disk.</summary>
public interface IExportService
{
    Task ExportPacketsAsTxtAsync(IEnumerable<PacketEntry> packets, string filePath);
    Task ExportPacketsAsJsonAsync(IEnumerable<PacketEntry> packets, string filePath);
    Task ExportLogsAsTxtAsync(IEnumerable<LogEntry> logs, string filePath);
}
