using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;

namespace PCBooster.UI.ViewModels;

public partial class MainViewModel : BaseViewModel
{
    [ObservableProperty]
    private BaseViewModel _currentView = null!;

    [ObservableProperty]
    private string _currentViewName = "Dashboard";

    public DashboardViewModel DashboardVm { get; }
    public CleanupViewModel CleanupVm { get; }
    public ServicesViewModel ServicesVm { get; }
    public StartupViewModel StartupVm { get; }
    public TweaksViewModel TweaksVm { get; }
    public LogViewModel LogVm { get; }

    public MainViewModel(
        DashboardViewModel dashboard,
        CleanupViewModel cleanup,
        ServicesViewModel services,
        StartupViewModel startup,
        TweaksViewModel tweaks,
        LogViewModel log)
    {
        DashboardVm = dashboard;
        CleanupVm = cleanup;
        ServicesVm = services;
        StartupVm = startup;
        TweaksVm = tweaks;
        LogVm = log;
        CurrentView = DashboardVm;
    }

    [RelayCommand]
    private void NavigateTo(string viewName)
    {
        CurrentViewName = viewName;
        CurrentView = viewName switch
        {
            "Dashboard" => DashboardVm,
            "Cleanup" => CleanupVm,
            "Services" => ServicesVm,
            "Startup" => StartupVm,
            "Tweaks" => TweaksVm,
            "Logs" => LogVm,
            _ => DashboardVm
        };
    }
}
