using AutoShutdownTimer.Core.Text;
using AutoShutdownTimer.Core.Hotkeys;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AutoShutdownTimer.App.ViewModels;

/// <summary>Pengaturan hotkey global. Hanya kombinasi yang valid dan berbeda yang disimpan.</summary>
public sealed partial class ConfigViewModel
{
    private string _startHotkey = "";
    private string _cancelHotkey = "";

    [ObservableProperty] private string _hotkeyError = "";

    public string StartHotkey
    {
        get => _startHotkey;
        set { if (SetProperty(ref _startHotkey, value)) ApplyHotkeys(); }
    }

    public string CancelHotkey
    {
        get => _cancelHotkey;
        set { if (SetProperty(ref _cancelHotkey, value)) ApplyHotkeys(); }
    }

    private void InitHotkeys()
    {
        _startHotkey = _c.Settings.Hotkeys.Start;
        _cancelHotkey = _c.Settings.Hotkeys.Cancel;
    }

    private void ApplyHotkeys()
    {
        if (_loading) return;
        if (!HotkeyParser.TryParse(_startHotkey, out var start, out var e1)) { HotkeyError = T.Get("hotkey.start.prefix", e1); return; }
        if (!HotkeyParser.TryParse(_cancelHotkey, out var cancel, out var e2)) { HotkeyError = T.Get("hotkey.cancel.prefix", e2); return; }
        if (start == cancel) { HotkeyError = T.Get("hotkey.same"); return; }
        HotkeyError = "";
        _c.Settings.Hotkeys.Start = start.ToString();
        _c.Settings.Hotkeys.Cancel = cancel.ToString();
        Commit();
    }
}
