using CommunityToolkit.Mvvm.ComponentModel;

namespace AutoShutdownTimer.App.ViewModels;

public sealed record MonitorOffOption(int Minutes, string Label)
{
    public override string ToString() => Label;
    public static readonly MonitorOffOption[] All =
    [
        new(0, "Nonaktif"), new(2, "2 menit"), new(5, "5 menit"), new(10, "10 menit"), new(15, "15 menit"), new(30, "30 menit"),
    ];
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
            ? "Deteksi media aktif saat mode idle atau matikan-layar dipakai."
            : _c.Media.IsMediaPlaying ? "Media terdeteksi: sedang memutar suara." : "Media tidak terdeteksi.";
        if (text != MediaStatus) MediaStatus = text;
    }
}
