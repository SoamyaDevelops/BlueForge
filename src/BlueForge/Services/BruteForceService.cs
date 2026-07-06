using BlueForge.Common;
using BlueForge.Models;

namespace BlueForge.Services;

public sealed class BruteForceService : IBruteForceService
{
    private readonly IBleConnectionService _connection;
    private readonly IAppLogService _log;

    private CancellationTokenSource? _cts;
    private ManualResetEventSlim _pauseGate = new(true);
    private BruteForceState _state = BruteForceState.Idle;
    private volatile bool _unexpectedNotificationFlag;
    private BruteForceSettings? _activeSettings;

    public event EventHandler<BruteForceState>? StateChanged;
    public event EventHandler<(ulong currentValue, ulong totalCount, ulong sentCount)>? ProgressChanged;

    public BruteForceState State
    {
        get => _state;
        private set
        {
            _state = value;
            StateChanged?.Invoke(this, value);
        }
    }

    public BruteForceService(IBleConnectionService connection, IAppLogService log)
    {
        _connection = connection;
        _log = log;
        _connection.StateChanged += (_, s) =>
        {
            if (s == ConnectionState.Disconnected && State == BruteForceState.Running)
            {
                RequestStop(BruteForceState.StoppedByDisconnect, "Connection lost during brute force sweep.");
            }
        };
    }

    public void NotifyUnexpectedNotificationObserved()
    {
        _unexpectedNotificationFlag = true;
    }

    public async Task StartAsync(Guid serviceUuid, Guid characteristicUuid, BruteForceSettings settings)
    {
        if (State == BruteForceState.Running) return;

        _activeSettings = settings;
        _cts = new CancellationTokenSource();
        _pauseGate = new ManualResetEventSlim(true);
        _unexpectedNotificationFlag = false;

        if (settings.DelayMs < 50)
        {
            _log.Warning("BruteForce", $"Requested delay {settings.DelayMs}ms is below the 50ms safety floor; clamping to 50ms.");
            settings.DelayMs = 50;
        }

        var token = _cts.Token;
        State = BruteForceState.Running;
        _log.Info("BruteForce", $"Sweep started: keySize={settings.KeySize}, delay={settings.DelayMs}ms, range=0x{settings.RangeStart:X}-0x{settings.RangeEnd:X}.");

        ulong total = settings.RangeEnd - settings.RangeStart + 1;
        ulong sent = 0;

        try
        {
            for (ulong value = settings.RangeStart; value <= settings.RangeEnd; value++)
            {
                token.ThrowIfCancellationRequested();
                _pauseGate.Wait(token);

                if (settings.StopOnUnexpectedNotification && _unexpectedNotificationFlag)
                {
                    RequestStop(BruteForceState.StoppedByUnexpectedNotification, "Unexpected notification observed during sweep.");
                    break;
                }

                if (_connection.State != ConnectionState.Connected)
                {
                    RequestStop(BruteForceState.StoppedByDisconnect, "Device not connected.");
                    break;
                }

                var packet = BuildPacket(settings, value);
                var success = await _connection.WriteWithoutResponseAsync(serviceUuid, characteristicUuid, packet);
                if (!success)
                {
                    _log.Warning("BruteForce", $"Write failed for value 0x{value:X}; continuing sweep.");
                }

                sent++;
                ProgressChanged?.Invoke(this, (value, total, sent));

                await Task.Delay(settings.DelayMs, token);

                if (value == settings.RangeEnd) break; // avoid overflow wraparound on ulong.MaxValue
            }

            if (State == BruteForceState.Running)
            {
                State = BruteForceState.Completed;
                _log.Success("BruteForce", $"Sweep completed. {sent} packet(s) sent.");
            }
        }
        catch (OperationCanceledException)
        {
            // Explicit stop already set the state.
        }
        catch (Exception ex)
        {
            if (settings.StopOnException)
            {
                RequestStop(BruteForceState.StoppedByException, $"Exception during sweep: {ex.Message}");
            }
        }
    }

    private static byte[] BuildPacket(BruteForceSettings settings, ulong value)
    {
        int byteCount = (int)settings.KeySize;
        var valueBytes = new byte[byteCount];
        for (int i = 0; i < byteCount; i++)
        {
            valueBytes[byteCount - 1 - i] = (byte)((value >> (8 * i)) & 0xFF);
        }

        var result = new byte[settings.PrefixBytes.Length + byteCount + settings.SuffixBytes.Length];
        Buffer.BlockCopy(settings.PrefixBytes, 0, result, 0, settings.PrefixBytes.Length);
        Buffer.BlockCopy(valueBytes, 0, result, settings.PrefixBytes.Length, byteCount);
        Buffer.BlockCopy(settings.SuffixBytes, 0, result, settings.PrefixBytes.Length + byteCount, settings.SuffixBytes.Length);
        return result;
    }

    public void Pause()
    {
        if (State != BruteForceState.Running) return;
        _pauseGate.Reset();
        State = BruteForceState.Paused;
        _log.Info("BruteForce", "Sweep paused.");
    }

    public void Resume()
    {
        if (State != BruteForceState.Paused) return;
        State = BruteForceState.Running;
        _pauseGate.Set();
        _log.Info("BruteForce", "Sweep resumed.");
    }

    public void Stop()
    {
        RequestStop(BruteForceState.StoppedByUser, "Sweep stopped by user.");
    }

    private void RequestStop(BruteForceState reason, string message)
    {
        State = reason;
        _pauseGate.Set();
        _cts?.Cancel();
        _log.Warning("BruteForce", message);
    }
}
