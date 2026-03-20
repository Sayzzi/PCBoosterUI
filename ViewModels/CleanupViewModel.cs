using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCBooster.Core.Cleanup;
using PCBooster.Core.Models;
using PCBooster.Core.Safety;

namespace PCBooster.UI.ViewModels;

public partial class CleanupViewModel : BaseViewModel
{
    private readonly ITempFileCleaner _tempCleaner;
    private readonly BrowserCacheCleaner _browserCleaner;
    private readonly RecycleBinCleaner _recycleBinCleaner;
    private readonly DuplicateFileFinder _duplicateFinder;
    private readonly LargeFileScanner _largeScanner;
    private readonly ActionLog _actionLog;

    [ObservableProperty] private bool _cleanTempFiles = true;
    [ObservableProperty] private bool _cleanUpdateCache = true;
    [ObservableProperty] private bool _cleanBrowserCache = true;
    [ObservableProperty] private bool _cleanDnsCache = true;
    [ObservableProperty] private bool _cleanRecycleBin = true;
    [ObservableProperty] private bool _cleanMemoryDumps = true;
    [ObservableProperty] private bool _findDuplicates;
    [ObservableProperty] private bool _findLargeFiles;

    [ObservableProperty] private string _tempFilesSize = "Calculating...";
    [ObservableProperty] private string _browserCacheSize = "Calculating...";
    [ObservableProperty] private string _recycleBinSize = "Calculating...";
    [ObservableProperty] private string _resultText = string.Empty;
    [ObservableProperty] private bool _showResult;
    [ObservableProperty] private double _progressValue;
    [ObservableProperty] private bool _isScanning;
    [ObservableProperty] private string _scanStatusText = string.Empty;

    public ObservableCollection<DuplicateGroup> DuplicateGroups { get; } = [];
    public ObservableCollection<LargeFileInfo> LargeFiles { get; } = [];

    public CleanupViewModel(
        ITempFileCleaner tempCleaner,
        BrowserCacheCleaner browserCleaner,
        RecycleBinCleaner recycleBinCleaner,
        DuplicateFileFinder duplicateFinder,
        LargeFileScanner largeScanner,
        ActionLog actionLog)
    {
        _tempCleaner = tempCleaner;
        _browserCleaner = browserCleaner;
        _recycleBinCleaner = recycleBinCleaner;
        _duplicateFinder = duplicateFinder;
        _largeScanner = largeScanner;
        _actionLog = actionLog;

        _ = EstimateSizesAsync();
    }

    private async Task EstimateSizesAsync()
    {
        try
        {
            var tempTask = _tempCleaner.EstimateTempFilesSizeAsync();
            var browserTask = _browserCleaner.EstimateBrowserCacheSizeAsync();

            long tempSize = await tempTask;
            TempFilesSize = CleanupResult.FormatBytes(tempSize);

            long browserSize = await browserTask;
            BrowserCacheSize = CleanupResult.FormatBytes(browserSize);

            long recycleSize = _recycleBinCleaner.GetRecycleBinSize();
            RecycleBinSize = CleanupResult.FormatBytes(recycleSize);
        }
        catch
        {
            TempFilesSize = "N/A";
            BrowserCacheSize = "N/A";
            RecycleBinSize = "N/A";
        }
    }

    [RelayCommand]
    private async Task ScanFirstAsync()
    {
        IsScanning = true;
        ScanStatusText = "Scanning...";
        await EstimateSizesAsync();
        IsScanning = false;
        ScanStatusText = "Scan complete";
    }

    [RelayCommand]
    private async Task CleanSelectedAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        ShowResult = false;
        ProgressValue = 0;

        long totalFreed = 0;
        int totalFiles = 0;
        var errors = new List<string>();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int stepsDone = 0;
        int totalSteps = CountSelectedSteps();

        try
        {
            if (CleanTempFiles)
            {
                StatusMessage = "Cleaning temporary files...";
                var result = await _tempCleaner.CleanTempFilesAsync();
                totalFreed += result.BytesFreed;
                totalFiles += result.FilesDeleted;
                errors.AddRange(result.Errors);
                _actionLog.Log(Safety.ActionType.Cleanup, $"Temp files: {result.FilesDeleted} deleted", bytesFreed: result.BytesFreed);
                ProgressValue = (double)++stepsDone / totalSteps * 100;
            }

            if (CleanUpdateCache)
            {
                StatusMessage = "Cleaning Windows Update cache...";
                var result = await _tempCleaner.CleanWindowsUpdateCacheAsync();
                totalFreed += result.BytesFreed;
                totalFiles += result.FilesDeleted;
                errors.AddRange(result.Errors);
                _actionLog.Log(Safety.ActionType.Cleanup, $"Update cache: {result.FilesDeleted} deleted", bytesFreed: result.BytesFreed);
                ProgressValue = (double)++stepsDone / totalSteps * 100;
            }

            if (CleanBrowserCache)
            {
                StatusMessage = "Cleaning browser caches...";
                var results = await _browserCleaner.CleanAllBrowserCachesAsync();
                foreach (var r in results)
                {
                    totalFreed += r.BytesFreed;
                    totalFiles += r.FilesDeleted;
                    errors.AddRange(r.Errors);
                }
                _actionLog.Log(Safety.ActionType.Cleanup, $"Browser caches cleaned", bytesFreed: results.Sum(r => r.BytesFreed));
                ProgressValue = (double)++stepsDone / totalSteps * 100;
            }

            if (CleanDnsCache)
            {
                StatusMessage = "Flushing DNS cache...";
                await _tempCleaner.FlushDnsCacheAsync();
                _actionLog.Log(Safety.ActionType.Cleanup, "DNS cache flushed");
                ProgressValue = (double)++stepsDone / totalSteps * 100;
            }

            if (CleanRecycleBin)
            {
                StatusMessage = "Emptying Recycle Bin...";
                var result = await _recycleBinCleaner.EmptyRecycleBinAsync();
                totalFreed += result.BytesFreed;
                totalFiles += result.FilesDeleted;
                _actionLog.Log(Safety.ActionType.Cleanup, $"Recycle Bin emptied", bytesFreed: result.BytesFreed);
                ProgressValue = (double)++stepsDone / totalSteps * 100;
            }

            if (CleanMemoryDumps)
            {
                StatusMessage = "Cleaning memory dumps...";
                var result = await _tempCleaner.CleanMemoryDumpsAsync();
                totalFreed += result.BytesFreed;
                totalFiles += result.FilesDeleted;
                _actionLog.Log(Safety.ActionType.Cleanup, $"Memory dumps: {result.FilesDeleted} deleted", bytesFreed: result.BytesFreed);
                ProgressValue = (double)++stepsDone / totalSteps * 100;
            }

            sw.Stop();
            ResultText = $"Freed {CleanupResult.FormatBytes(totalFreed)} in {sw.Elapsed.TotalSeconds:0.#} seconds";
            ShowResult = true;
        }
        catch (Exception ex)
        {
            ResultText = $"Error: {ex.Message}";
            ShowResult = true;
        }
        finally
        {
            IsBusy = false;
            ProgressValue = 100;
            StatusMessage = string.Empty;
            _ = EstimateSizesAsync();
        }
    }

    [RelayCommand]
    private async Task ScanDuplicatesAsync()
    {
        // Use a folder browser dialog
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "Select folder to scan for duplicates"
        };

        if (dialog.ShowDialog() != true) return;

        IsScanning = true;
        DuplicateGroups.Clear();

        try
        {
            var progress = new Progress<string>(s => ScanStatusText = s);
            var groups = await _duplicateFinder.FindDuplicatesAsync(dialog.FolderName, progress);
            foreach (var g in groups) DuplicateGroups.Add(g);
        }
        catch (Exception ex)
        {
            ScanStatusText = $"Error: {ex.Message}";
        }
        finally
        {
            IsScanning = false;
        }
    }

    [RelayCommand]
    private async Task ScanLargeFilesAsync()
    {
        IsScanning = true;
        LargeFiles.Clear();

        try
        {
            var progress = new Progress<string>(s => ScanStatusText = s);
            var files = await _largeScanner.ScanAsync(progress: progress);
            foreach (var f in files) LargeFiles.Add(f);
        }
        catch (Exception ex)
        {
            ScanStatusText = $"Error: {ex.Message}";
        }
        finally
        {
            IsScanning = false;
        }
    }

    private int CountSelectedSteps()
    {
        int count = 0;
        if (CleanTempFiles) count++;
        if (CleanUpdateCache) count++;
        if (CleanBrowserCache) count++;
        if (CleanDnsCache) count++;
        if (CleanRecycleBin) count++;
        if (CleanMemoryDumps) count++;
        return Math.Max(count, 1);
    }
}
