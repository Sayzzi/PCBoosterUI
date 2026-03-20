using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCBooster.Core.Models;
using PCBooster.Core.Safety;
using PCBooster.Core.Tweaks;

namespace PCBooster.UI.ViewModels;

public partial class TweaksViewModel : BaseViewModel
{
    private readonly ITweakEngine _tweakEngine;
    private readonly ActionLog _actionLog;

    [ObservableProperty] private string _toastMessage = string.Empty;
    [ObservableProperty] private bool _showToast;

    public ObservableCollection<TweakCardViewModel> Tweaks { get; } = [];

    public TweaksViewModel(ITweakEngine tweakEngine, ActionLog actionLog)
    {
        _tweakEngine = tweakEngine;
        _actionLog = actionLog;

        LoadTweaks();
    }

    private void LoadTweaks()
    {
        Tweaks.Clear();
        foreach (var tweak in _tweakEngine.GetAllTweaks())
        {
            var card = new TweakCardViewModel(tweak, _actionLog, ShowToastNotification);
            Tweaks.Add(card);
        }
    }

    private async void ShowToastNotification(string message)
    {
        ToastMessage = message;
        ShowToast = true;
        await Task.Delay(3000);
        ShowToast = false;
    }
}

public partial class TweakCardViewModel : ObservableObject
{
    private readonly ITweak _tweak;
    private readonly ActionLog _actionLog;
    private readonly Action<string> _showToast;

    [ObservableProperty] private bool _isApplied;
    [ObservableProperty] private bool _isToggling;

    public string Name => _tweak.Name;
    public string Description => _tweak.Description;
    public RiskLevel Risk => _tweak.Risk;

    public string RiskText => Risk switch
    {
        RiskLevel.Safe => "Safe",
        RiskLevel.Optional => "Optional",
        RiskLevel.Risky => "Risky",
        _ => "Unknown"
    };

    public TweakCardViewModel(ITweak tweak, ActionLog actionLog, Action<string> showToast)
    {
        _tweak = tweak;
        _actionLog = actionLog;
        _showToast = showToast;
        _isApplied = tweak.IsApplied;
    }

    [RelayCommand]
    private async Task ToggleAsync()
    {
        if (IsToggling) return;
        IsToggling = true;

        try
        {
            if (IsApplied)
            {
                await _tweak.RevertAsync();
                IsApplied = false;
                _actionLog.Log(ActionType.TweakRevert, $"Reverted: {Name}");
                _showToast($"{Name} reverted");
            }
            else
            {
                await _tweak.ApplyAsync();
                IsApplied = true;
                _actionLog.Log(ActionType.TweakApply, $"Applied: {Name}");
                _showToast($"{Name} applied");
            }
        }
        catch (Exception ex)
        {
            _actionLog.LogError($"Tweak toggle: {Name}", ex.Message);
            _showToast($"Failed: {ex.Message}");
        }
        finally
        {
            IsToggling = false;
        }
    }
}
