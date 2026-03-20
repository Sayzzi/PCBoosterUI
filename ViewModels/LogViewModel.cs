using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCBooster.Core.Safety;

namespace PCBooster.UI.ViewModels;

public partial class LogViewModel : BaseViewModel
{
    private readonly ActionLog _actionLog;

    public ObservableCollection<LogEntryViewModel> LogEntries { get; } = [];

    public LogViewModel(ActionLog actionLog)
    {
        _actionLog = actionLog;
        LoadEntries();
    }

    [RelayCommand]
    private void Refresh()
    {
        LoadEntries();
    }

    private void LoadEntries()
    {
        LogEntries.Clear();
        foreach (var entry in _actionLog.Entries.OrderByDescending(e => e.Timestamp))
        {
            LogEntries.Add(new LogEntryViewModel
            {
                Timestamp = entry.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"),
                Detail = entry.Detail,
                Result = entry.Result,
                BytesFreed = entry.BytesFreed > 0
                    ? PCBooster.Core.Models.CleanupResult.FormatBytes(entry.BytesFreed)
                    : string.Empty,
                Icon = entry.ActionType switch
                {
                    ActionType.Error => "\u274C",
                    ActionType.Warning => "\u26A0\uFE0F",
                    _ => "\u2705"
                },
                Color = entry.ActionType switch
                {
                    ActionType.Error => "#FF5252",
                    ActionType.Warning => "#FFD740",
                    _ => "#00E676"
                }
            });
        }
    }

    [RelayCommand]
    private async Task ExportAsCsvAsync()
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv",
            DefaultExt = ".csv",
            FileName = $"PCBooster_Log_{DateTime.Now:yyyyMMdd_HHmmss}"
        };

        if (dialog.ShowDialog() == true)
        {
            await _actionLog.ExportAsCsvAsync(dialog.FileName);
            StatusMessage = $"Log exported to {dialog.FileName}";
        }
    }

    [RelayCommand]
    private async Task ExportAsTxtAsync()
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "Text files (*.txt)|*.txt",
            DefaultExt = ".txt",
            FileName = $"PCBooster_Log_{DateTime.Now:yyyyMMdd_HHmmss}"
        };

        if (dialog.ShowDialog() == true)
        {
            await _actionLog.ExportAsTxtAsync(dialog.FileName);
            StatusMessage = $"Log exported to {dialog.FileName}";
        }
    }

    [RelayCommand]
    private void ClearLog()
    {
        _actionLog.Clear();
        LogEntries.Clear();
    }
}

public sealed class LogEntryViewModel
{
    public string Timestamp { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string Result { get; set; } = string.Empty;
    public string BytesFreed { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
}
