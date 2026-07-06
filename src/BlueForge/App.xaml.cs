using System.Windows;
using BlueForge.Services;
using BlueForge.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace BlueForge;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        ConfigureServices(services);
        Services = services.BuildServiceProvider();

        var mainWindow = new MainWindow
        {
            DataContext = Services.GetRequiredService<MainViewModel>()
        };
        mainWindow.Show();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // Core BLE / cross-cutting services - singletons so state (connection, logs) is shared.
        services.AddSingleton<IAppLogService, AppLogService>();
        services.AddSingleton<IBleScannerService, BleScannerService>();
        services.AddSingleton<IBleConnectionService, BleConnectionService>();
        services.AddSingleton<IPacketLogService, PacketLogService>();
        services.AddSingleton<IExportService, ExportService>();
        services.AddSingleton<IProtocolAnalyzerService, ProtocolAnalyzerService>();
        services.AddSingleton<IBruteForceService, BruteForceService>();
        services.AddSingleton<IAudioCaptureService, AudioCaptureService>();

        // ViewModels - singletons for the lifetime of the app window since panels are always visible.
        services.AddSingleton<ScannerViewModel>();
        services.AddSingleton<GattExplorerViewModel>();
        services.AddSingleton<NotificationsViewModel>();
        services.AddSingleton<WriteConsoleViewModel>();
        services.AddSingleton<PacketLoggerViewModel>();
        services.AddSingleton<PacketHistoryViewModel>();
        services.AddSingleton<ProtocolAnalyzerViewModel>();
        services.AddSingleton<BruteForceViewModel>();
        services.AddSingleton<PacketBuilderViewModel>();
        services.AddSingleton<AppLogsViewModel>();
        services.AddSingleton<MainViewModel>();
    }
}
