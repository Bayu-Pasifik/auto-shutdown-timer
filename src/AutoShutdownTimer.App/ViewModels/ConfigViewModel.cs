using System.Collections.ObjectModel;
using System.Globalization;
using AutoShutdownTimer.App.Services;
using AutoShutdownTimer.Core.Text;
using AutoShutdownTimer.Core.Timing;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AutoShutdownTimer.App.ViewModels;

public sealed partial class DayToggle : ObservableObject
{
    private readonly string _key;
    public DayToggle(DayOfWeek day, string key, bool on)
    {
        Day = day; _key = key; _isOn = on;
        LocService.LanguageChanged += (_, _) => OnPropertyChanged(nameof(Name));
    }
    public DayOfWeek Day { get; }
    public string Name => AutoShutdownTimer.Core.Text.T.Get(_key);
    [ObservableProperty] private bool _isOn;
}

public sealed class ThemeOption : LocOption
{
    private ThemeOption(string key, string labelKey) : base(labelKey) => Key = key;
    public string Key { get; }
    public static readonly ThemeOption[] All = [new("dark", "theme.dark"), new("light", "theme.light"), new("system", "theme.system")];
}

public sealed class LanguageOption : LocOption
{
    private LanguageOption(string key, string labelKey) : base(labelKey) => Key = key;
    public string Key { get; }
    public static readonly LanguageOption[] All = [new("id", "lang.id"), new("en", "lang.en")];
}

public sealed class WarningOption : LocOption
{
    private WarningOption(int seconds) : base("opt.seconds", seconds) => Seconds = seconds;
    public int Seconds { get; }
    public static readonly WarningOption[] All = [new(15), new(30), new(60), new(120)];
}

/// <summary>Jadwal, idle, dan pengaturan umum. Setiap perubahan langsung disimpan.</summary>
public sealed partial class ConfigViewModel : ObservableObject
{
    private static readonly (DayOfWeek, string)[] DayNames =
    [
        (DayOfWeek.Monday, "day.mon"), (DayOfWeek.Tuesday, "day.tue"), (DayOfWeek.Wednesday, "day.wed"),
        (DayOfWeek.Thursday, "day.thu"), (DayOfWeek.Friday, "day.fri"), (DayOfWeek.Saturday, "day.sat"), (DayOfWeek.Sunday, "day.sun"),
    ];

    private readonly AppController _c;
    private bool _loading = true;
    private string _timeText;

    public ConfigViewModel(AppController controller)
    {
        _c = controller;
        var s = _c.Settings;
        Days = new ObservableCollection<DayToggle>(DayNames.Select(d => new DayToggle(d.Item1, d.Item2, s.Schedule.Days.Contains(d.Item1))));
        LocService.LanguageChanged += (_, _) => RefreshNext();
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
        _language = LanguageOption.All.FirstOrDefault(l => l.Key == s.Language) ?? LanguageOption.All[0];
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
    public LanguageOption[] Languages => LanguageOption.All;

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
    [ObservableProperty] private LanguageOption _language;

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

    public string IdleLabel => T.Get("idle.label", IdleMinutes);

    partial void OnScheduleEnabledChanged(bool value) { _c.Settings.Schedule.Enabled = value; Commit(); RefreshNext(); }
    partial void OnScheduleActionChanged(ActionOption value) { _c.Settings.Schedule.Action = value.Action; Commit(); }
    partial void OnIdleEnabledChanged(bool value) { _c.Settings.Idle.Enabled = value; Commit(); }
    partial void OnIdleActionChanged(ActionOption value) { _c.Settings.Idle.Action = value.Action; Commit(); }
    partial void OnIdleMinutesChanged(int value) { _c.Settings.Idle.Minutes = value; OnPropertyChanged(nameof(IdleLabel)); Commit(); }
    partial void OnAutostartChanged(bool value) { _c.Settings.Autostart = value; Commit(); }
    partial void OnForceCloseChanged(bool value) { _c.Settings.ForceCloseApps = value; Commit(); }
    partial void OnWarningChanged(WarningOption value) { _c.Settings.WarningSeconds = value.Seconds; Commit(); }
    partial void OnLanguageChanged(LanguageOption value)
    {
        _c.Settings.Language = value.Key;
        LocService.Apply(value.Key);
        Commit();
    }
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
        if (!s.Enabled) { NextText = T.Get("schedule.off"); return; }
        if (s.Days.Count == 0) { NextText = T.Get("schedule.nodays"); return; }
        var next = ScheduleService.NextOccurrence(s, _c.Clock.LocalNow);
        NextText = next is { } n
            ? T.Get("schedule.next", n.Date == _c.Clock.LocalNow.Date ? T.Get("schedule.today") : n.ToString("dddd, d MMM", T.Culture),
                n.ToString("HH:mm"), _c.Settings.WarningSeconds)
            : "";
    }
}
