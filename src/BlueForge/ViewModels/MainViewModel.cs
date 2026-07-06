using System.Windows;
using BlueForge.Common;
using BlueForge.Models;
using BlueForge.Services;

namespace BlueForge.ViewModels;

/// <summary>
/// Top-level ViewModel hosting the connection bar and all feature tabs. Wires cross-cutting
/// events (e.g. sent packets flowing into Packet History) without the tabs needing to know
/// about each other directly.
/// </summary>
public sealed class MainViewModel : ViewModelBase
{
    private readonly IBleConnectionService _connection;
    private readonly IAppLogService _log;

    public ScannerViewModel Scanner { get; }
    public GattExplorerViewModel GattExplorer { get; }
    public NotificationsViewModel Notifications { get; }
    public WriteConsoleViewModel WriteConsole { get; }
    public PacketLoggerViewModel PacketLogger { get; }
    public PacketHistoryViewModel PacketHistory { get; }
    public ProtocolAnalyzerViewModel ProtocolAnalyzer { get; }
    public BruteForceViewModel BruteForce { get; }
    public PacketBuilderViewModel PacketBuilder { get; }
    public AppLogsViewModel AppLogs { get; }

    private DeviceInfoModel? _connectedDevice;
    public DeviceInfoModel? ConnectedDevice
    {
        get => _connectedDevice;
        private set => SetProperty(ref _connectedDevice, value);
    }

    private ConnectionState _connectionState = ConnectionState.Disconnected;
    public ConnectionState ConnectionStateValue
    {
        get => _connectionState;
        private set
        {
            SetProperty(ref _connectionState, value);
            OnPropertyChanged(nameof(ConnectionStatusText));
            OnPropertyChanged(nameof(IsConnected));
            RaiseCanExecuteChanged();
        }
    }

    public bool IsConnected => ConnectionStateValue == ConnectionState.Connected;

    public string ConnectionStatusText => ConnectionStateValue switch
    {
        ConnectionState.Disconnected => "Disconnected",
        ConnectionState.Connecting => "Connecting...",
        ConnectionState.Connected => $"Connected: {ConnectedDevice?.Name} ({ConnectedDevice?.MacAddress})",
        ConnectionState.Reconnecting => "Reconnecting...",
        _ => "Unknown"
    };

    private bool _autoReconnect;
    public bool AutoReconnect
    {
        get => _autoReconnect;
        set
        {
            SetProperty(ref _autoReconnect, value);
            _connection.AutoReconnectEnabled = value;
        }
    }

    public AsyncRelayCommand DisconnectCommand { get; }

    public MainViewModel(
        IBleConnectionService connection,
        IAppLogService log,
        ScannerViewModel scanner,
        GattExplorerViewModel gattExplorer,
        NotificationsViewModel notifications,
        WriteConsoleViewModel writeConsole,
        PacketLoggerViewModel packetLogger,
        PacketHistoryViewModel packetHistory,
        ProtocolAnalyzerViewModel protocolAnalyzer,
        BruteForceViewModel bruteForce,
        PacketBuilderViewModel packetBuilder,
        AppLogsViewModel appLogs)
    {
        _connection = connection;
        _log = log;

        Scanner = scanner;
        GattExplorer = gattExplorer;
        Notifications = notifications;
        WriteConsole = writeConsole;
        PacketLogger = packetLogger;
        PacketHistory = packetHistory;
        ProtocolAnalyzer = protocolAnalyzer;
        BruteForce = bruteForce;
        PacketBuilder = packetBuilder;
        AppLogs = appLogs;

        DisconnectCommand = new AsyncRelayCommand(async () => await _connection.DisconnectAsync(), () => IsConnected);

        Scanner.ConnectRequested += OnConnectRequested;
        WriteConsole.PacketSent += (_, data) => PacketHistory.AddSentPacket(data);
        _connection.StateChanged += (_, state) => Application.Current?.Dispatcher.Invoke(() => ConnectionStateValue = state);
    }

    private async void OnConnectRequested(object? sender, DeviceInfoModel device)
    {
        Scanner.StopScanCommand.Execute(null);
        ConnectedDevice = device;
        var ok = await _connection.ConnectAsync(device.BluetoothAddress);
        if (ok)
        {
            await GattExplorer.DiscoverAsync();
        }
        else
        {
            ConnectedDevice = null;
        }
    }

    private void RaiseCanExecuteChanged()
    {
        DisconnectCommand.RaiseCanExecuteChanged();
    }
}
