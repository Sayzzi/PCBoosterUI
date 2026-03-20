using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCBooster.Core;
using PCBooster.Core.Models;
using PCBooster.Core.Safety;
using PCBooster.Core.SystemInfo;

namespace PCBooster.UI.ViewModels;

public partial class DashboardViewModel : BaseViewModel, IDisposable
{
    private readonly ISystemMonitor _monitor;
    private readonly FullBoostOrchestrator _orchestrator;
    private readonly ActionLog _actionLog;
    private readonly Dispatcher _dispatcher;

    [ObservableProperty] private double _cpuUsage;
    [ObservableProperty] private string _cpuUsageText = "0%";
    [ObservableProperty] private double _ramUsage;
    [ObservableProperty] private string _ramUsageText = "0 / 0 GB";
    [ObservableProperty] private double _diskSpeed;
    [ObservableProperty] private string _diskSpeedText = "0 MB/s";
    [ObservableProperty] private string _uptimeText = "0:00:00";
    [ObservableProperty] private bool _isBoostRunning;
    [ObservableProperty] private string _boostProgressText = string.Empty;
    [ObservableProperty] private double _boostProgressPercent;
    [ObservableProperty] private bool _showBoostResult;
    [ObservableProperty] private string _boostResultText = string.Empty;

    public ObservableCollection<RecentActivityItem> RecentActivities { get; } = [];

    public DashboardViewModel(
        ISystemMonitor monitor,
        FullBoostOrchestrator orchestrator,
        ActionLog actionLog)
    {
        _monitor = monitor;
        _orchestrator = orchestrator;
        _actionLog = actionLog;
        _dispatcher = Application.Current.Dispatcher;

        _monitor.SnapshotUpdated += OnSnapshotUpdated;
        _monitor.Start();

        LoadRecentActivities();
    }

    private void OnSnapshotUpdated(object? sender, SystemSnapshot snapshot)
    {
        _dispatcher.BeginInvoke(() =>
        {
            CpuUsage = snapshot.CpuUsagePercent;
            CpuUsageText = $"{snapshot.CpuUsagePercent:0}%";

            RamUsage = snapshot.RamUsagePercent;
            RamUsageText = $"{snapshot.RamUsedFormatted} / {snapshot.RamTotalFormatted}";

            double totalDisk = snapshot.DiskReadSpeedMBps + snapshot.DiskWriteSpeedMBps;
            DiskSpeed = Math.Min(totalDisk, 100);
            DiskSpeedText = $"{totalDisk:0.#} MB/s";

            UptimeText = $"{snapshot.Uptime.Days}d {snapshot.Uptime.Hours:00}:{snapshot.Uptime.Minutes:00}:{snapshot.Uptime.Seconds:00}";
        });
    }

    [RelayCommand]
    private async Task RunFullBoostAsync()
    {
        if (IsBoostRunning) return;

        IsBoostRunning = true;
        ShowBoostResult = false;
        BoostProgressPercent = 0;

        var progress = new Progress<BoostProgress>(p =>
        {
            _dispatcher.BeginInvoke(() =>
            {
                BoostProgressText = $"{p.CurrentStep} ({p.StepNumber}/{p.TotalSteps})";
                BoostProgressPercent = p.PercentComplete;
            });
        });

        try
        {
            var report = await _orchestrator.RunFullBoostAsync(progress);
            BoostResultText = $"Boost Complete!\n" +
                              $"Freed: {report.TotalBytesFreedFormatted}\n" +
                              $"Actions: {report.ActionsPerformed}\n" +
                              $"Services disabled: {report.ServicesDisabled}\n" +
                              $"Startup items disabled: {report.StartupItemsDisabled}\n" +
                              $"Tweaks applied: {report.TweaksApplied}\n" +
                              $"Duration: {report.Duration.TotalSeconds:0.#}s";
            ShowBoostResult = true;
            LoadRecentActivities();
        }
        catch (Exception ex)
        {
            BoostResultText = $"Boost failed: {ex.Message}";
            ShowBoostResult = true;
        }
        finally
        {
            IsBoostRunning = false;
        }
    }

    private void LoadRecentActivities()
    {
        RecentActivities.Clear();
        foreach (var entry in _actionLog.GetRecent(5))
        {
            RecentActivities.Add(new RecentActivityItem
            {
                Timestamp = entry.Timestamp.ToString("HH:mm:ss"),
                Description = entry.Detail,
                Icon = entry.ActionType switch
                {
                    ActionType.Error => "\u274C",
                    ActionType.Warning => "\u26A0",
                    _ => "\u2705"
                }
            });
        }
    }

    [RelayCommand]
    private void DismissBoostResult()
    {
        ShowBoostResult = false;
    }

    public void Dispose()
    {
        _monitor.SnapshotUpdated -= OnSnapshotUpdated;
        _monitor.Stop();
    }
}

public sealed class RecentActivityItem
{
    public string Timestamp { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
}
