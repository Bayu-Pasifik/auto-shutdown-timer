using System.Windows.Interop;
using AutoShutdownTimer.Core.Hotkeys;

namespace AutoShutdownTimer.App.Services;

/// <summary>Hotkey global lewat RegisterHotKey pada jendela pesan tersembunyi.</summary>
public sealed class HotkeyService : IDisposable
{
    public const int StartId = 1;
    public const int CancelId = 2;
    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_NOREPEAT = 0x4000;

    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private readonly HwndSource _source;
    private readonly HashSet<int> _registered = [];

    public HotkeyService()
    {
        // Jendela pesan saja (HWND_MESSAGE = -3): tidak tampil, tidak masuk taskbar.
        _source = new HwndSource(new HwndSourceParameters("AutoShutdownTimerHotkeys") { ParentWindow = new IntPtr(-3) });
        _source.AddHook(Hook);
    }

    public event EventHandler<int>? Pressed;

    /// <summary>Daftarkan (mengganti yang lama). False bila kombinasi sudah dipakai aplikasi lain.</summary>
    public bool Register(int id, Hotkey hotkey)
    {
        Unregister(id);
        if (!RegisterHotKey(_source.Handle, id, (uint)hotkey.Mods | MOD_NOREPEAT, hotkey.VirtualKey)) return false;
        _registered.Add(id);
        return true;
    }

    public void Unregister(int id)
    {
        if (_registered.Remove(id)) UnregisterHotKey(_source.Handle, id);
    }

    private IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY)
        {
            Pressed?.Invoke(this, wParam.ToInt32());
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        foreach (var id in _registered.ToArray()) Unregister(id);
        _source.Dispose();
    }
}
