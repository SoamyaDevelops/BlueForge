using BlueForge.Models;

namespace BlueForge.Services;

public enum BruteForceState
{
    Idle,
    Running,
    Paused,
    StoppedByUser,
    StoppedByDisconnect,
    StoppedByException,
    StoppedByUnexpectedNotification,
    Completed
}

/// <summary>
/// Sweeps a configurable byte-range across a target characteristic with an enforced inter-packet
/// delay. Never fires without an explicit delay and always halts on disconnect/exception/
/// unexpected-notification per the configured safety flags. Requires an explicit Start.
/// </summary>
public interface IBruteForceService
{
    event EventHandler<BruteForceState>? StateChanged;
    event EventHandler<(ulong currentValue, ulong totalCount, ulong sentCount)>? ProgressChanged;

    BruteForceState State { get; }

    Task StartAsync(Guid serviceUuid, Guid characteristicUuid, BruteForceSettings settings);
    void Pause();
    void Resume();
    void Stop();

    /// <summary>Call this whenever a notification arrives that was not expected as a direct response,
    /// so the engine can optionally treat it as an anomaly and halt.</summary>
    void NotifyUnexpectedNotificationObserved();
}
