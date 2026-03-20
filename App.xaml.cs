using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using PCBooster.Core;
using PCBooster.Core.Cleanup;
using PCBooster.Core.Safety;
using PCBooster.Core.Services;
using PCBooster.Core.Startup;
using PCBooster.Core.SystemInfo;
using PCBooster.Core.Tweaks;
using PCBooster.UI.ViewModels;

namespace PCBooster.UI;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var serviceCollection = new ServiceCollection();
        ConfigureServices(serviceCollection);
        Services = serviceCollection.BuildServiceProvider();

        var mainWindow = new MainWindow
        {
            DataContext = Services.GetRequiredService<MainViewModel>()
        };
        mainWindow.Show();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // Core Services
        services.AddSingleton<ITempFileCleaner, TempFileCleaner>();
        services.AddSingleton<BrowserCacheCleaner>();
        services.AddSingleton<DuplicateFileFinder>();
        services.AddSingleton<LargeFileScanner>();
        services.AddSingleton<RecycleBinCleaner>();
        services.AddSingleton<IWindowsServiceManager, WindowsServiceManager>();
        services.AddSingleton<IStartupManager, StartupManager>();
        services.AddSingleton<ISystemMonitor, SystemMonitor>();
        services.AddSingleton<ITweakEngine, TweakEngine>();
        services.AddSingleton<IRestorePointService, RestorePointService>();
        services.AddSingleton<UndoManager>();
        services.AddSingleton<ActionLog>();
        services.AddSingleton<FullBoostOrchestrator>();

        // ViewModels
        services.AddSingleton<MainViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<CleanupViewModel>();
        services.AddTransient<ServicesViewModel>();
        services.AddTransient<StartupViewModel>();
        services.AddTransient<TweaksViewModel>();
        services.AddTransient<LogViewModel>();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (Services is IDisposable disposable)
            disposable.Dispose();
        base.OnExit(e);
    }
}
