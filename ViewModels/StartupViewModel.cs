using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCBooster.Core.Safety;
using PCBooster.Core.Startup;

namespace PCBooster.UI.ViewModels;

public partial class StartupViewModel : BaseViewModel
{
    private readonly IStartupManager _startupManager;
    private readonly ActionLog _actionLog;

    [ObservableProperty] private string _sortBy = "Impact";
    [ObservableProperty] private StartupEntry? _selectedEntry;

    public ObservableCollection<StartupEntry> Entries { get; } = [];
    public ICollectionView EntriesView { get; private set; } = null!;

    public StartupViewModel(IStartupManager startupManager, ActionLog actionLog)
    {
        _startupManager = startupManager;
        _actionLog = actionLog;

        _ = LoadEntriesAsync();
    }

    [RelayCommand]
    private async Task LoadEntriesAsync()
    {
        IsBusy = true;
        try
        {
            var entries = await _startupManager.GetStartupEntriesAsync();
            Entries.Clear();
            foreach (var e in entries) Entries.Add(e);

            EntriesView = CollectionViewSource.GetDefaultView(Entries);
            ApplySorting();
            OnPropertyChanged(nameof(EntriesView));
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

    partial void OnSortByChanged(string value)
    {
        ApplySorting();
    }

    private void ApplySorting()
    {
        if (EntriesView == null) return;

        EntriesView.SortDescriptions.Clear();
        var direction = SortBy == "Impact" ? ListSortDirection.Descending : ListSortDirection.Ascending;
        EntriesView.SortDescriptions.Add(new SortDescription(SortBy, direction));
    }

    [RelayCommand]
    private void SetSort(string sort)
    {
        SortBy = sort;
    }

    [RelayCommand]
    private async Task ToggleEntryAsync(StartupEntry? entry)
    {
        if (entry == null) return;

        try
        {
            if (entry.IsEnabled)
            {
                StatusMessage = $"Disabling {entry.Name}...";
                await _startupManager.DisableEntryAsync(entry);
                _actionLog.Log(Safety.ActionType.StartupChange, $"Disabled startup: {entry.Name}");
            }
            else
            {
                StatusMessage = $"Enabling {entry.Name}...";
                await _startupManager.EnableEntryAsync(entry);
                _actionLog.Log(Safety.ActionType.StartupChange, $"Enabled startup: {entry.Name}");
            }

            EntriesView?.Refresh();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            StatusMessage = string.Empty;
        }
    }

    [RelayCommand]
    private void OpenFileLocation(StartupEntry? entry)
    {
        if (entry == null) return;

        try
        {
            string path = entry.Path.Trim('"').Split(' ')[0];
            if (File.Exists(path))
            {
                Process.Start("explorer.exe", $"/select,\"{path}\"");
            }
        }
        catch { /* ignore */ }
    }

    [RelayCommand]
    private async Task DisableAllHighImpactAsync()
    {
        IsBusy = true;
        StatusMessage = "Disabling high-impact startup items...";

        try
        {
            var progress = new Progress<string>(s => StatusMessage = s);
            int count = await _startupManager.DisableHighImpactStartupsAsync(progress);
            StatusMessage = $"Disabled {count} high-impact items";
            _actionLog.Log(Safety.ActionType.StartupChange, $"Bulk disabled {count} high-impact startups");
            await LoadEntriesAsync();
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
