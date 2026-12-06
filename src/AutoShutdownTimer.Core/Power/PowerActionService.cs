using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace AutoShutdownTimer.Core.Power;

/// <summary>Aksi daya lewat API Win32 (ExitWindowsEx, SetSuspendState, SC_MONITORPOWER).</summary>
public sealed class PowerActionService : IPowerActionService
{
    private const uint EWX_LOGOFF = 0x0;
    private const uint EWX_SHUTDOWN = 0x1;
    private const uint EWX_REBOOT = 0x2;
    private const uint EWX_FORCE = 0x4;
    private const uint EWX_POWEROFF = 0x8;
    private const uint EWX_FORCEIFHUNG = 0x10;
    private const uint SHTDN_REASON_FLAG_PLANNED = 0x80000000;

    private const int WM_SYSCOMMAND = 0x0112;
    private const int SC_MONITORPOWER = 0xF170;
    private static readonly IntPtr HWND_BROADCAST = new(0xFFFF);

    public bool Execute(PowerAction action, bool forceCloseApps)
    {
        try
        {
            return action switch
            {
                PowerAction.Shutdown => ExitWindows(EWX_SHUTDOWN | EWX_POWEROFF, forceCloseApps),
                PowerAction.Restart => ExitWindows(EWX_REBOOT, forceCloseApps),
                PowerAction.Sleep => SetSuspendState(false, false, false),
                PowerAction.Hibernate => SetSuspendState(true, false, false),
                PowerAction.MonitorOff => MonitorOff(),
                _ => false,
            };
        }
        catch (Exception ex) when (ex is Win32Exception or DllNotFoundException or EntryPointNotFoundException)
        {
            return Fallback(action, forceCloseApps);
        }
    }

    private static bool ExitWindows(uint flags, bool force)
    {
        EnablePrivilege("SeShutdownPrivilege");
        flags |= force ? EWX_FORCE : EWX_FORCEIFHUNG;
        if (ExitWindowsEx(flags, SHTDN_REASON_FLAG_PLANNED))
            return true;
        throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    private static bool MonitorOff()
    {
        // 2 = matikan layar. SendMessageTimeout agar tidak menggantung jika ada jendela tak responsif.
        SendMessageTimeout(HWND_BROADCAST, WM_SYSCOMMAND, new IntPtr(SC_MONITORPOWER), new IntPtr(2),
            0x2 /* SMTO_ABORTIFHUNG */, 1000, out _);
        return true;
    }

    /// <summary>Cadangan via shutdown.exe bila API langsung gagal.</summary>
    private static bool Fallback(PowerAction action, bool force)
    {
        string? args = action switch
        {
            PowerAction.Shutdown => force ? "/s /f /t 0" : "/s /t 0",
            PowerAction.Restart => force ? "/r /f /t 0" : "/r /t 0",
            PowerAction.Hibernate => "/h",
            _ => null,
        };
        if (args is null) return false;
        using var p = Process.Start(new ProcessStartInfo("shutdown.exe", args) { CreateNoWindow = true, UseShellExecute = false });
        return p is not null;
    }

    private static void EnablePrivilege(string name)
    {
        if (!OpenProcessToken(Process.GetCurrentProcess().Handle, 0x20 | 0x8, out var token))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        try
        {
            if (!LookupPrivilegeValue(null, name, out var luid))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            var tp = new TOKEN_PRIVILEGES { PrivilegeCount = 1, Luid = luid, Attributes = 0x2 };
            if (!AdjustTokenPrivileges(token, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero))
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        finally { CloseHandle(token); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LUID { public uint Low; public int High; }

    [StructLayout(LayoutKind.Sequential)]
    private struct TOKEN_PRIVILEGES { public int PrivilegeCount; public LUID Luid; public uint Attributes; }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool ExitWindowsEx(uint flags, uint reason);

    [DllImport("powrprof.dll", SetLastError = true)]
    private static extern bool SetSuspendState(bool hibernate, bool forceCritical, bool disableWakeEvent);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam, uint flags, uint timeout, out IntPtr result);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool LookupPrivilegeValue(string? system, string name, out LUID luid);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool AdjustTokenPrivileges(IntPtr token, bool disableAll, ref TOKEN_PRIVILEGES state, uint len, IntPtr prev, IntPtr retLen);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);
}
