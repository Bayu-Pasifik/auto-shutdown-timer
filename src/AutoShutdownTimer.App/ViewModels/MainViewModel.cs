using AutoShutdownTimer.Core.Text;
using System.Collections.ObjectModel;
using AutoShutdownTimer.App.Services;
using AutoShutdownTimer.Core.Timing;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AutoShutdownTimer.App.ViewModels;

public sealed partial class PresetItem : ObservableObject
{
    public PresetItem(int minutes) => Minutes = minutes;
    public int Minutes { get; }
    public string Label => $"{Minutes}m";
    [ObservableProperty] private bool _isSelected;
}

public sealed partial class MainViewModel : ObservableObject
{
    private readonly AppController _c;

    public MainViewModel(AppController controller)
    {
        _c = controller;
        Config = new ConfigViewModel(controller);
        Presets = new ObservableCollection<PresetItem>(_c.Settings.PresetsMinutes.Select(m => new PresetItem(m)));
        _selectedAction = ActionOption.For(_c.Settings.DefaultAction);
        LocService.LanguageChanged += (_, _) => Refresh();
        SelectPreset(_c.Settings.PresetsMinutes.Contains(60) ? 60 : _c.Settings.PresetsMinutes[0]);
        _c.Timer.Ticked += (_, _) => Refresh();
        _c.Timer.StateChanged += (_, _) => Refresh();
        Refresh();
    }

    public ConfigViewModel Config { get; }
    public ObservableCollection<PresetItem> Presets { get; }
    public ActionOption[] Actions => ActionOption.All;

    [ObservableProperty] private int _hours;
    [ObservableProperty] private int _minutes;
    [ObservableProperty] private ActionOption _selectedAction;
    [ObservableProperty] private string _displayTime = "00:00:00";
    [ObservableProperty] private string _subText = "";
    [ObservableProperty] private double _progress;
    [ObservableProperty] private bool _isIdleState = true;
    [ObservableProperty] private bool _isWarning;
    [ObservableProperty] private string _validationMessage = "";
    [ObservableProperty] private string _pauseText = T.Get("btn.pause");
    [ObservableProperty] private bool _isSettingsOpen;

    public TimeSpan ChosenDuration => TimeSpan.FromMinutes((double)Hours * 60 + Minutes);

    partial void OnHoursChanged(int value) => OnDurationEdited();
    partial void OnMinutesChanged(int value) => OnDurationEdited();

    partial void OnSelectedActionChanged(ActionOption value)
    {
        if (_c.Settings.DefaultAction == value.Action) return;
        _c.Settings.DefaultAction = value.Action;
        _c.SaveSettings();
        Refresh();
    }

    private void OnDurationEdited()
    {
        var total = (int)ChosenDuration.TotalMinutes;
        foreach (var p in Presets) p.IsSelected = p.Minutes == total;
        Refresh();
        StartCommand.NotifyCanExecuteChanged();
    }

    private string? Validate()
    {
        if (Hours < 0 || Minutes < 0 || Minutes > 59) return T.Get("valid.minutes");
        var d = ChosenDuration;
        if (d < CountdownTimer.MinDuration) return T.Get("valid.min");
        if (d > CountdownTimer.MaxDuration) return T.Get("valid.max");
        return null;
    }

    [RelayCommand]
    private void SelectPreset(int minutes)
    {
        if (!IsIdleState) return;
        Hours = minutes / 60;
        Minutes = minutes % 60;
    }

    private bool CanStart() => IsIdleState && Validate() is null;

    [RelayCommand(CanExecute = nameof(CanStart))]
    private void Start() => _c.StartTimer(ChosenDuration, SelectedAction.Action);

    [RelayCommand(CanExecute = nameof(CanOperate))]
    private void PauseResume()
    {
        if (_c.Timer.State == TimerState.Paused) _c.Timer.Resume();
        else _c.Timer.Pause();
    }

    [RelayCommand(CanExecute = nameof(CanOperate))]
    private void Cancel() => _c.Cancel();

    private bool CanOperate() => !IsIdleState && _c.Timer.State != TimerState.Executing;

    [RelayCommand]
    private void ToggleSettings() => IsSettingsOpen = !IsSettingsOpen;

    public void Refresh()
    {
        var t = _c.Timer;
        IsIdleState = t.State == TimerState.Idle;
        IsWarning = t.State == TimerState.Warning;
        var err = Validate();
        ValidationMessage = IsIdleState ? err ?? "" : "";

        var shown = IsIdleState ? ChosenDuration : t.Remaining;
        DisplayTime = Format(shown);
        PauseText = t.State == TimerState.Paused ? T.Get("btn.resume") : T.Get("btn.pause");
        Progress = !IsIdleState && t.Total > TimeSpan.Zero
            ? Math.Clamp(100 - t.Remaining.TotalSeconds / t.Total.TotalSeconds * 100, 0, 100) : 0;

        SubText = t.State switch
        {
            TimerState.Idle => T.Get("state.idle"),
            TimerState.Running => T.Get("state.running", ActionOption.For(t.Action).Label, DateTime.Now.Add(t.Remaining).ToString("HH:mm")),
            TimerState.Paused => T.Get("state.paused"),
            TimerState.Warning => T.Get("state.warning", ActionOption.Phrase(t.Action)),
            _ => T.Get("state.executing"),
        };

        StartCommand.NotifyCanExecuteChanged();
        PauseResumeCommand.NotifyCanExecuteChanged();
        CancelCommand.NotifyCanExecuteChanged();
    }

    public static string Format(TimeSpan t)
    {
        var s = (long)Math.Ceiling(t.TotalSeconds);
        return $"{s / 3600:00}:{s % 3600 / 60:00}:{s % 60:00}";
    }
}
