using AutoShutdownTimer.Core.Power;

namespace AutoShutdownTimer.Core.Settings;

public sealed class ScheduleSettings
{
    public bool Enabled { get; set; }
    public TimeOnly Time { get; set; } = new(23, 30);
    public HashSet<DayOfWeek> Days { get; set; } = [.. Enum.GetValues<DayOfWeek>()];
    public PowerAction Action { get; set; } = PowerAction.Shutdown;
}

public sealed class IdleSettings
{
    public bool Enabled { get; set; }
    public int Minutes { get; set; } = 30;
    public bool PauseWhenMediaPlaying { get; set; } = true;
    public PowerAction Action { get; set; } = PowerAction.Shutdown;
    /// <summary>Matikan layar saja setelah N menit idle; 0 = nonaktif (F11).</summary>
    public int MonitorOffMinutes { get; set; }
}

public enum SaveFailurePolicy { CancelShutdown, Continue }

public sealed class AutoSaveSettings
{
    public bool Enabled { get; set; } = true;
    public string Folder { get; set; } = @"D:\AutoSave";
    public SaveFailurePolicy OnFailure { get; set; } = SaveFailurePolicy.CancelShutdown;
    public int TimeoutPerAppSec { get; set; } = 10;
    public List<string> Apps { get; set; } = ["winword", "excel", "powerpnt", "notepad", "notepad++", "code"];
    /// <summary>Editor tambahan dari pengguna; yang Enabled ikut disimpan selama simpan otomatis aktif.</summary>
    public List<AutoShutdownTimer.Core.AutoSave.CustomEditor> CustomEditors { get; set; } = [];
}

public sealed class HotkeySettings
{
    public string Start { get; set; } = "Ctrl+Alt+S";
    public string Cancel { get; set; } = "Ctrl+Alt+C";
}

public sealed class ActiveTimerRecord
{
    public DateTimeOffset EndsAtUtc { get; set; }
    public PowerAction Action { get; set; }
}

public sealed class AppSettings
{
    public const int CurrentSchema = 1;

    public int SchemaVersion { get; set; } = CurrentSchema;
    public PowerAction DefaultAction { get; set; } = PowerAction.Shutdown;
    public int WarningSeconds { get; set; } = 60;
    public bool ForceCloseApps { get; set; } = true;
    public bool Autostart { get; set; }
    public string Theme { get; set; } = "dark";
    public string Language { get; set; } = "id";
    public List<int> PresetsMinutes { get; set; } = [15, 30, 60, 90, 120];
    public ScheduleSettings Schedule { get; set; } = new();
    public IdleSettings Idle { get; set; } = new();
    public AutoSaveSettings AutoSave { get; set; } = new();
    public HotkeySettings Hotkeys { get; set; } = new();
    public string? LastReportPath { get; set; }
    /// <summary>Durasi timer terakhir (menit), dipakai hotkey "mulai timer terakhir".</summary>
    public int LastDurationMinutes { get; set; } = 60;
    public ActiveTimerRecord? ActiveTimer { get; set; }
}
