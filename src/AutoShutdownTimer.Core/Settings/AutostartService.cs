using Microsoft.Win32;

namespace AutoShutdownTimer.Core.Settings;

/// <summary>Mulai bersama Windows lewat HKCU\...\Run (tanpa hak admin).</summary>
public sealed class AutostartService
{
    public const string DefaultKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string DefaultValueName = "AutoShutdownTimer";

    private readonly string _keyPath;
    private readonly string _valueName;

    public AutostartService(string keyPath = DefaultKeyPath, string valueName = DefaultValueName)
    {
        _keyPath = keyPath;
        _valueName = valueName;
    }

    public bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(_keyPath);
            return key?.GetValue(_valueName) is string;
        }
    }

    public void Enable(string exePath)
    {
        using var key = Registry.CurrentUser.CreateSubKey(_keyPath);
        key.SetValue(_valueName, $"\"{exePath}\" --tray");
    }

    public void Disable()
    {
        using var key = Registry.CurrentUser.OpenSubKey(_keyPath, writable: true);
        key?.DeleteValue(_valueName, throwOnMissingValue: false);
    }

    public void Set(bool enabled, string exePath)
    {
        if (enabled) Enable(exePath);
        else Disable();
    }
}
