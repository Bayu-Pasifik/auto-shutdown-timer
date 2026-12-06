using System.Runtime.InteropServices;

namespace AutoShutdownTimer.Core.Timing;

public interface IIdleProvider
{
    TimeSpan GetIdleTime();
}

/// <summary>Idle sistem lewat GetLastInputInfo (aman terhadap overflow 32-bit).</summary>
public sealed class Win32IdleProvider : IIdleProvider
{
    [StructLayout(LayoutKind.Sequential)]
    private struct LASTINPUTINFO { public uint cbSize; public uint dwTime; }

    [DllImport("user32.dll")]
    private static extern bool GetLastInputInfo(ref LASTINPUTINFO info);

    public TimeSpan GetIdleTime()
    {
        var info = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf<LASTINPUTINFO>() };
        if (!GetLastInputInfo(ref info)) return TimeSpan.Zero;
        // Selisih unsigned 32-bit tetap benar walau TickCount melewati batas.
        uint delta = unchecked((uint)Environment.TickCount - info.dwTime);
        return TimeSpan.FromMilliseconds(delta);
    }
}

/// <summary>
/// Memicu <see cref="ThresholdReached"/> sekali ketika idle melewati ambang,
/// lalu menunggu aktivitas baru sebelum bisa memicu lagi.
/// </summary>
public sealed class IdleMonitor
{
    private readonly IIdleProvider _provider;
    private bool _fired;

    public IdleMonitor(IIdleProvider provider) => _provider = provider;

    public bool Enabled { get; set; }
    public TimeSpan Threshold { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>Bila mengembalikan true (mis. media sedang diputar), idle tidak dihitung.</summary>
    public Func<bool>? SuppressWhen { get; set; }

    public event EventHandler? ThresholdReached;

    public void Check()
    {
        if (!Enabled) { _fired = false; return; }
        var idle = _provider.GetIdleTime();
        if (idle < TimeSpan.FromSeconds(5)) _fired = false;
        if (_fired || idle < Threshold) return;
        if (SuppressWhen?.Invoke() == true) return;
        _fired = true;
        ThresholdReached?.Invoke(this, EventArgs.Empty);
    }
}
