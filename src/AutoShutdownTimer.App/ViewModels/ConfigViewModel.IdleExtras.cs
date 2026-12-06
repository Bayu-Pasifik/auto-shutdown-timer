using AutoShutdownTimer.App.Services;
using AutoShutdownTimer.Core.Text;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AutoShutdownTimer.App.ViewModels;

public sealed class MonitorOffOption : LocOption
{
    public MonitorOffOption(int minutes) : base(minutes == 0 ? "opt.off" : "opt.minutes", minutes) => Minutes = minutes;
    public int Minutes { get; }
    public static readonly MonitorOffOption[] All = [new(0), new(2), new(5), new(10), new(15), new(30)];
}

/// <summary>Tab Idle: abaikan saat media diputar, dan matikan layar saja lebih cepat.</summary>
public sealed partial class ConfigViewModel
{
    [ObservableProperty] private bool _pauseWhenMedia;
    [ObservableProperty] private MonitorOffOption _monitorOff = MonitorOffOption.All[0];
    [ObservableProperty] private string _mediaStatus = "";

    public MonitorOffOption[] MonitorOffOptions => MonitorOffOption.All;

    private void InitIdleExtras()
    {
        PauseWhenMedia = _c.Settings.Idle.PauseWhenMediaPlaying;
        MonitorOff = MonitorOffOption.All.FirstOrDefault(o => o.Minutes == _c.Settings.Idle.MonitorOffMinutes) ?? MonitorOffOption.All[0];
        _c.Timer.Ticked += (_, _) => RefreshMedia();
        LocService.LanguageChanged += (_, _) => RefreshMedia();
    }

    partial void OnPauseWhenMediaChanged(bool value) { _c.Settings.Idle.PauseWhenMediaPlaying = value; Commit(); }
    partial void OnMonitorOffChanged(MonitorOffOption value)
    {
        if (_loading) return; // nilai tulisan-tangan di luar daftar jangan ditimpa saat inisialisasi
        _c.Settings.Idle.MonitorOffMinutes = value.Minutes;
        Commit();
    }

    private void RefreshMedia()
    {
        var text = !_c.Settings.Idle.Enabled && _c.Settings.Idle.MonitorOffMinutes == 0
            ? T.Get("media.inactive")
            : _c.Media.IsMediaPlaying ? T.Get("media.on") : T.Get("media.off");
        if (text != MediaStatus) MediaStatus = text;
    }
}
