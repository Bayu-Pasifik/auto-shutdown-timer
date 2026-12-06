using System.Collections.ObjectModel;
using System.Globalization;
using AutoShutdownTimer.App.Services;
using AutoShutdownTimer.Core.Timing;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AutoShutdownTimer.App.ViewModels;

public sealed partial class DayToggle : ObservableObject
{
    public DayToggle(DayOfWeek day, string name, bool on) { Day = day; Name = name; _isOn = on; }
    public DayOfWeek Day { get; }
    public string Name { get; }
    [ObservableProperty] private bool _isOn;
}

public sealed record ThemeOption(string Key, string Label)
{
    public override string ToString() => Label;
    public static readonly ThemeOption[] All = [new("dark", "Gelap"), new("light", "Terang"), new("system", "Ikuti sistem")];
}

public sealed record WarningOption(int Seconds, string Label)
{
    public override string ToString() => Label;
    public static readonly WarningOption[] All = [new(15, "15 detik"), new(30, "30 detik"), new(60, "60 detik"), new(120, "120 detik")];
}

/// <summary>Jadwal, idle, dan pengaturan umum. Setiap perubahan langsung disimpan.</summary>
public sealed partial class ConfigViewModel : ObservableObject
{
    private static readonly (DayOfWeek, string)[] DayNames =
    [
        (DayOfWeek.Monday, "Sen"), (DayOfWeek.Tuesday, "Sel"), (DayOfWeek.Wednesday, "Rab"),
        (DayOfWeek.Thursday, "Kam"), (DayOfWeek.Friday, "Jum"), (DayOfWeek.Saturday, "Sab"), (DayOfWeek.Sunday, "Min"),
    ];

    private readonly AppController _c;
    private bool _loading = true;
    private string _timeText;

    public ConfigViewModel(AppController controller)
    {
        _c = controller;
        var s = _c.Settings;
        Days = new ObservableCollection<DayToggle>(DayNames.Select(d => new DayToggle(d.Item1, d.Item2, s.Schedule.Days.Contains(d.Item1))));
        foreach (var d in Days) d.PropertyChanged += (_, _) => OnDaysChanged();
        _scheduleEnabled = s.Schedule.Enabled;
        _timeText = s.Schedule.Time.ToString("HH:mm", CultureInfo.InvariantCulture);
        _scheduleAction = ActionOption.For(s.Schedule.Action);
        _idleEnabled = s.Idle.Enabled;
        _idleMinutes = s.Idle.Minutes;
        _idleAction = ActionOption.For(s.Idle.Action);
        _autostart = s.Autostart;
        _forceClose = s.ForceCloseApps;
        _warning = WarningOption.All.FirstOrDefault(w => w.Seconds == s.WarningSeconds) ?? WarningOption.All[2];
        _theme = ThemeOption.All.FirstOrDefault(t => t.Key == s.Theme) ?? ThemeOption.All[0];
        InitAutoSave();
        InitHotkeys();
        InitIdleExtras();
        InitHistory();
        _loading = false;
        RefreshNext();
    }

    public ObservableCollection<DayToggle> Days { get; }
    public ActionOption[] Actions => ActionOption.Full;
    public WarningOption[] WarningOptions => WarningOption.All;
    public ThemeOption[] Themes => ThemeOption.All;

    [ObservableProperty] private bool _scheduleEnabled;
    [ObservableProperty] private ActionOption _scheduleAction;
    [ObservableProperty] private string _nextText = "";
    [ObservableProperty] private bool _timeInvalid;
    [ObservableProperty] private bool _idleEnabled;
    [ObservableProperty] private int _idleMinutes;
    [ObservableProperty] private ActionOption _idleAction;
    [ObservableProperty] private bool _autostart;
    [ObservableProperty] private bool _forceClose;
    [ObservableProperty] private WarningOption _warning;
    [ObservableProperty] private ThemeOption _theme;

    public string TimeText
    {
        get => _timeText;
        set
        {
            if (!SetProperty(ref _timeText, value)) return;
            if (TimeOnly.TryParseExact(value?.Trim(), ["H:mm", "HH:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var t))
            {
                TimeInvalid = false;
                _c.Settings.Schedule.Time = t;
                Commit();
            }
            else TimeInvalid = true;
            RefreshNext();
        }
    }

    public string IdleLabel => $"{IdleMinutes} menit";

    partial void OnScheduleEnabledChanged(bool value) { _c.Settings.Schedule.Enabled = value; Commit(); RefreshNext(); }
    partial void OnScheduleActionChanged(ActionOption value) { _c.Settings.Schedule.Action = value.Action; Commit(); }
    partial void OnIdleEnabledChanged(bool value) { _c.Settings.Idle.Enabled = value; Commit(); }
    partial void OnIdleActionChanged(ActionOption value) { _c.Settings.Idle.Action = value.Action; Commit(); }
    partial void OnIdleMinutesChanged(int value) { _c.Settings.Idle.Minutes = value; OnPropertyChanged(nameof(IdleLabel)); Commit(); }
    partial void OnAutostartChanged(bool value) { _c.Settings.Autostart = value; Commit(); }
    partial void OnForceCloseChanged(bool value) { _c.Settings.ForceCloseApps = value; Commit(); }
    partial void OnWarningChanged(WarningOption value) { _c.Settings.WarningSeconds = value.Seconds; Commit(); }
    partial void OnThemeChanged(ThemeOption value) { _c.Settings.Theme = value.Key; ThemeService.Apply(value.Key); Commit(); }

    private void OnDaysChanged()
    {
        _c.Settings.Schedule.Days = [.. Days.Where(d => d.IsOn).Select(d => d.Day)];
        Commit();
        RefreshNext();
    }

    private void Commit()
    {
        if (_loading) return;
        _c.ApplyAndSave();
    }

    public void RefreshNext()
    {
        var s = _c.Settings.Schedule;
        if (!s.Enabled) { NextText = "Jadwal nonaktif."; return; }
        if (s.Days.Count == 0) { NextText = "Pilih minimal satu hari."; return; }
        var next = ScheduleService.NextOccurrence(s, _c.Clock.LocalNow);
        NextText = next is { } n
            ? $"Berikutnya: {(n.Date == _c.Clock.LocalNow.Date ? "hari ini" : n.ToString("dddd, d MMM", CultureInfo.GetCultureInfo("id-ID")))} pukul {n:HH:mm}. Peringatan muncul {_c.Settings.WarningSeconds} detik sebelumnya."
            : "";
    }
}
