using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
using BlueForge.Common;
using BlueForge.Configuration;
using BlueForge.Models;
using BlueForge.Services;

namespace BlueForge.ViewModels;

public sealed class BruteForceViewModel : ViewModelBase
{
    private readonly IBruteForceService _bruteForce;
    private readonly IBleConnectionService _connection;
    private readonly IAppLogService _log;
    private readonly IAudioCaptureService _audio;

    private readonly List<(DateTime Time, float Level)> _audioHistory = new();
    private readonly List<(DateTime Time, ulong Command)> _commandHistory = new();

    public PointCollection AudioGraphPoints { get; private set; } = new PointCollection();
    public ObservableCollection<AudioMarker> CommandMarkers { get; } = new();

    public class AudioMarker
    {
        public double CanvasLeft { get; set; }
        public string Text { get; set; } = "";
    }

    private bool _isAudioGraphEnabled;
    public bool IsAudioGraphEnabled
    {
        get => _isAudioGraphEnabled;
        set
        {
            if (SetProperty(ref _isAudioGraphEnabled, value))
            {
                if (value) _audio.Start();
                else { _audio.Stop(); _audioHistory.Clear(); _commandHistory.Clear(); }
            }
        }
    }

    public IReadOnlyList<BruteForceKeySize> KeySizes { get; } = Enum.GetValues<BruteForceKeySize>();
    public IReadOnlyList<int> DelayOptionsMs { get; } = new[] { 100, 250, 500, 1000 };

    private BruteForceKeySize _keySize = BruteForceKeySize.OneByte;
    public BruteForceKeySize KeySize
    {
        get => _keySize;
        set
        {
            if (SetProperty(ref _keySize, value)) UpdateDefaultRange();
        }
    }

    private int _delayMs = 250;
    public int DelayMs
    {
        get => _delayMs;
        set => SetProperty(ref _delayMs, value);
    }

    private string _rangeStartHex = "00";
    public string RangeStartHex
    {
        get => _rangeStartHex;
        set => SetProperty(ref _rangeStartHex, value);
    }

    private string _rangeEndHex = "FF";
    public string RangeEndHex
    {
        get => _rangeEndHex;
        set => SetProperty(ref _rangeEndHex, value);
    }

    private string _prefixHex = string.Empty;
    public string PrefixHex
    {
        get => _prefixHex;
        set => SetProperty(ref _prefixHex, value);
    }

    private string _suffixHex = string.Empty;
    public string SuffixHex
    {
        get => _suffixHex;
        set => SetProperty(ref _suffixHex, value);
    }

    private bool _stopOnDisconnect = true;
    public bool StopOnDisconnect
    {
        get => _stopOnDisconnect;
        set => SetProperty(ref _stopOnDisconnect, value);
    }

    private bool _stopOnException = true;
    public bool StopOnException
    {
        get => _stopOnException;
        set => SetProperty(ref _stopOnException, value);
    }

    private bool _stopOnUnexpectedNotification;
    public bool StopOnUnexpectedNotification
    {
        get => _stopOnUnexpectedNotification;
        set => SetProperty(ref _stopOnUnexpectedNotification, value);
    }

    private BruteForceState _state = BruteForceState.Idle;
    public BruteForceState State
    {
        get => _state;
        private set
        {
            SetProperty(ref _state, value);
            OnPropertyChanged(nameof(IsRunning));
            OnPropertyChanged(nameof(IsPaused));
            RaiseCanExecuteChanged();
        }
    }

    public bool IsRunning => State == BruteForceState.Running;
    public bool IsPaused => State == BruteForceState.Paused;

    private ulong _currentValue;
    public ulong CurrentValue
    {
        get => _currentValue;
        private set => SetProperty(ref _currentValue, value);
    }

    private double _progressPercent;
    public double ProgressPercent
    {
        get => _progressPercent;
        private set => SetProperty(ref _progressPercent, value);
    }

    private string _statusText = "Idle";
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public AsyncRelayCommand StartCommand { get; }
    public RelayCommand PauseCommand { get; }
    public RelayCommand ResumeCommand { get; }
    public RelayCommand StopCommand { get; }
    public AsyncRelayCommand RestartCommand { get; }

    public BruteForceViewModel(IBruteForceService bruteForce, IBleConnectionService connection, IAppLogService log, IAudioCaptureService audio)
    {
        _bruteForce = bruteForce;
        _connection = connection;
        _log = log;
        _audio = audio;

        _audio.AudioLevelUpdated += OnAudioLevelUpdated;

        StartCommand = new AsyncRelayCommand(StartAsync, () => !IsRunning && !IsPaused && _connection.State == ConnectionState.Connected);
        PauseCommand = new RelayCommand(() => _bruteForce.Pause(), () => IsRunning);
        ResumeCommand = new RelayCommand(() => _bruteForce.Resume(), () => IsPaused);
        StopCommand = new RelayCommand(() => _bruteForce.Stop(), () => IsRunning || IsPaused);
        RestartCommand = new AsyncRelayCommand(async () => {
            if (IsRunning || IsPaused) _bruteForce.Stop();
            await StartAsync();
        }, () => _connection.State == ConnectionState.Connected);

        _bruteForce.StateChanged += (_, s) => Application.Current?.Dispatcher.Invoke(() =>
        {
            State = s;
            StatusText = s switch
            {
                BruteForceState.Idle => "Idle",
                BruteForceState.Running => "Running sweep...",
                BruteForceState.Paused => "Paused",
                BruteForceState.StoppedByUser => "Stopped by user",
                BruteForceState.StoppedByDisconnect => "Stopped: device disconnected",
                BruteForceState.StoppedByException => "Stopped: exception occurred",
                BruteForceState.StoppedByUnexpectedNotification => "Stopped: unexpected notification",
                BruteForceState.Completed => "Sweep completed",
                _ => s.ToString()
            };
        });

        _bruteForce.ProgressChanged += (_, progress) => Application.Current?.Dispatcher.Invoke(() =>
        {
            CurrentValue = progress.currentValue;
            ProgressPercent = progress.totalCount == 0 ? 0 : Math.Round(progress.sentCount * 100.0 / progress.totalCount, 1);
            if (IsAudioGraphEnabled)
            {
                _commandHistory.Add((DateTime.UtcNow, progress.currentValue));
            }
        });

        _connection.StateChanged += (_, _) => Application.Current?.Dispatcher.Invoke(RaiseCanExecuteChanged);
    }

    private void UpdateDefaultRange()
    {
        RangeStartHex = "00".PadLeft((int)KeySize * 2, '0');
        RangeEndHex = new string('F', (int)KeySize * 2);
    }

    private Task StartAsync()
    {
        if (!ulong.TryParse(RangeStartHex, System.Globalization.NumberStyles.HexNumber, null, out var start) ||
            !ulong.TryParse(RangeEndHex, System.Globalization.NumberStyles.HexNumber, null, out var end) ||
            start > end)
        {
            _log.Error("BruteForce", "Invalid range specified.");
            return Task.CompletedTask;
        }

        var prefixOk = HexUtils.TryParseHex(PrefixHex, out var prefixBytes);
        var suffixOk = HexUtils.TryParseHex(SuffixHex, out var suffixBytes);
        if (!prefixOk || !suffixOk)
        {
            _log.Error("BruteForce", "Invalid prefix/suffix hex.");
            return Task.CompletedTask;
        }

        var settings = new BruteForceSettings
        {
            KeySize = KeySize,
            DelayMs = DelayMs,
            RangeStart = start,
            RangeEnd = end,
            PrefixBytes = prefixBytes,
            SuffixBytes = suffixBytes,
            StopOnDisconnect = StopOnDisconnect,
            StopOnException = StopOnException,
            StopOnUnexpectedNotification = StopOnUnexpectedNotification
        };

        _ = Task.Run(() => _bruteForce.StartAsync(TargetDevice.ServiceUuid, TargetDevice.WriteCharacteristicUuid, settings));
        return Task.CompletedTask;
    }

    private void RaiseCanExecuteChanged()
    {
        StartCommand.RaiseCanExecuteChanged();
        PauseCommand.RaiseCanExecuteChanged();
        ResumeCommand.RaiseCanExecuteChanged();
        StopCommand.RaiseCanExecuteChanged();
        RestartCommand.RaiseCanExecuteChanged();
    }

    private void OnAudioLevelUpdated(object? sender, float level)
    {
        Application.Current?.Dispatcher.InvokeAsync(() =>
        {
            var now = DateTime.UtcNow;
            _audioHistory.Add((now, level));

            // Keep last 10 seconds
            var cutoff = now.AddSeconds(-10);
            _audioHistory.RemoveAll(x => x.Time < cutoff);
            _commandHistory.RemoveAll(x => x.Time < cutoff);

            UpdateGraph(now, cutoff);
        });
    }

    private void UpdateGraph(DateTime now, DateTime cutoff)
    {
        var duration = (now - cutoff).TotalMilliseconds;
        if (duration <= 0) return;

        double canvasWidth = 600; // Arbitrary internal width for scaling
        double canvasHeight = 100;

        var points = new PointCollection();
        foreach (var p in _audioHistory)
        {
            double x = ((p.Time - cutoff).TotalMilliseconds / duration) * canvasWidth;
            double y = canvasHeight - (Math.Min(p.Level * 3.0, 1.0) * canvasHeight); // multiply by 3 to boost visual signal
            points.Add(new Point(x, y));
        }

        AudioGraphPoints = points;
        OnPropertyChanged(nameof(AudioGraphPoints));

        CommandMarkers.Clear();
        foreach (var c in _commandHistory)
        {
            double x = ((c.Time - cutoff).TotalMilliseconds / duration) * canvasWidth;
            CommandMarkers.Add(new AudioMarker { CanvasLeft = x, Text = c.Command.ToString("X2") });
        }
    }
}
