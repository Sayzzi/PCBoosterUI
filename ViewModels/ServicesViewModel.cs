using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCBooster.Core.Models;
using PCBooster.Core.Safety;
using PCBooster.Core.Services;

namespace PCBooster.UI.ViewModels;

public partial class ServicesViewModel : BaseViewModel
{
    private readonly IWindowsServiceManager _serviceManager;
    private readonly ActionLog _actionLog;

    [ObservableProperty] private string _filterText = string.Empty;
    [ObservableProperty] private string _selectedFilter = "All";
    [ObservableProperty] private ServiceEntry? _selectedService;

    public ObservableCollection<ServiceEntry> Services { get; } = [];
    public ICollectionView ServicesView { get; private set; } = null!;

    public ServicesViewModel(IWindowsServiceManager serviceManager, ActionLog actionLog)
    {
        _serviceManager = serviceManager;
        _actionLog = actionLog;

        _ = LoadServicesAsync();
    }

    partial void OnFilterTextChanged(string value)
    {
        ServicesView?.Refresh();
    }

    partial void OnSelectedFilterChanged(string value)
    {
        ServicesView?.Refresh();
    }

    [RelayCommand]
    private async Task LoadServicesAsync()
    {
        IsBusy = true;
        StatusMessage = "Loading services...";

        try
        {
            var services = await _serviceManager.GetAllServicesAsync();
            Services.Clear();
            foreach (var svc in services) Services.Add(svc);

            ServicesView = CollectionViewSource.GetDefaultView(Services);
            ServicesView.Filter = FilterServices;
            OnPropertyChanged(nameof(ServicesView));
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
            StatusMessage = string.Empty;
        }
    }

    private bool FilterServices(object obj)
    {
        if (obj is not ServiceEntry svc) return false;

        // Text filter
        if (!string.IsNullOrWhiteSpace(FilterText))
        {
            bool matchesText = svc.DisplayName.Contains(FilterText, StringComparison.OrdinalIgnoreCase) ||
                               svc.ServiceName.Contains(FilterText, StringComparison.OrdinalIgnoreCase);
            if (!matchesText) return false;
        }

        // Category filter
        return SelectedFilter switch
        {
            "Recommended to Disable" => svc.Recommendation == ServiceRecommendation.Disable,
            "Running" => svc.Status == "Running",
            "Stopped" => svc.Status == "Stopped",
            _ => true
        };
    }

    [RelayCommand]
    private void SetFilter(string filter)
    {
        SelectedFilter = filter;
    }

    [RelayCommand]
    private async Task ToggleServiceAsync(ServiceEntry? service)
    {
        if (service == null) return;

        try
        {
            if (service.Status == "Running")
            {
                StatusMessage = $"Disabling {service.DisplayName}...";
                await _serviceManager.DisableServiceAsync(service.ServiceName);
                service.Status = "Stopped";
                _actionLog.Log(ActionType.ServiceChange, $"Disabled service: {service.DisplayName}");
            }
            else
            {
                StatusMessage = $"Enabling {service.DisplayName}...";
                await _serviceManager.EnableServiceAsync(service.ServiceName);
                service.Status = "Running";
                _actionLog.Log(ActionType.ServiceChange, $"Enabled service: {service.DisplayName}");
            }

            ServicesView?.Refresh();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
            _actionLog.LogError($"Service toggle: {service.DisplayName}", ex.Message);
        }
        finally
        {
            StatusMessage = string.Empty;
        }
    }

    [RelayCommand]
    private async Task ApplyAllRecommendedAsync()
    {
        IsBusy = true;
        StatusMessage = "Disabling recommended services...";

        try
        {
            var progress = new Progress<string>(s => StatusMessage = s);
            int count = await _serviceManager.DisableRecommendedServicesAsync(progress);
            StatusMessage = $"Disabled {count} services";
            _actionLog.Log(ActionType.ServiceChange, $"Bulk disabled {count} recommended services");
            await LoadServicesAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
