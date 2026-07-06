using System.Windows;
using BlueForge.Common;
using BlueForge.Configuration;
using BlueForge.Models;
using BlueForge.Services;

namespace BlueForge.ViewModels;

public sealed class WriteConsoleViewModel : ViewModelBase
{
    private readonly IBleConnectionService _connection;
    private readonly IAppLogService _log;

    private string _hexInput = "A5 01 01";
    public string HexInput
    {
        get => _hexInput;
        set { if (SetProperty(ref _hexInput, value)) ValidateInput(); }
    }

    private string _validationMessage = string.Empty;
    public string ValidationMessage
    {
        get => _validationMessage;
        private set => SetProperty(ref _validationMessage, value);
    }

    private bool _isValid = true;
    public bool IsValid
    {
        get => _isValid;
        private set => SetProperty(ref _isValid, value);
    }

    public AsyncRelayCommand SendCommand { get; }

    public event EventHandler<byte[]>? PacketSent;

    public WriteConsoleViewModel(IBleConnectionService connection, IAppLogService log)
    {
        _connection = connection;
        _log = log;
        SendCommand = new AsyncRelayCommand(SendAsync, () => IsValid && _connection.State == ConnectionState.Connected);
        _connection.StateChanged += (_, _) => Application.Current?.Dispatcher.Invoke(SendCommand.RaiseCanExecuteChanged);
        ValidateInput();
    }

    private void ValidateInput()
    {
        if (HexUtils.TryParseHex(HexInput, out _))
        {
            IsValid = true;
            ValidationMessage = string.Empty;
        }
        else
        {
            IsValid = false;
            ValidationMessage = "Invalid hex. Use pairs like: A5 01 01";
        }
        SendCommand.RaiseCanExecuteChanged();
    }

    private async Task SendAsync()
    {
        if (!HexUtils.TryParseHex(HexInput, out var bytes)) return;
        var success = await _connection.WriteWithoutResponseAsync(TargetDevice.ServiceUuid, TargetDevice.WriteCharacteristicUuid, bytes);
        if (success) PacketSent?.Invoke(this, bytes);
    }
}
