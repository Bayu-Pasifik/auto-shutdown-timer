using System.Text.Json;
using System.Text.Json.Serialization;

namespace AutoShutdownTimer.Core.Settings;

/// <summary>Baca/tulis settings.json secara atomik. File rusak dipindah ke .bak dan diganti default.</summary>
public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
    };

    public SettingsStore(string? path = null)
    {
        Path = path ?? System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AutoShutdownTimer", "settings.json");
    }

    public string Path { get; }

    /// <summary>True bila Load terakhir menemukan file rusak dan memakai default.</summary>
    public bool RecoveredFromCorruption { get; private set; }

    public AppSettings Load()
    {
        RecoveredFromCorruption = false;
        if (!File.Exists(Path)) return new AppSettings();
        try
        {
            var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(Path), Options);
            if (s is null) throw new JsonException("kosong");
            return Normalize(s);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            RecoveredFromCorruption = true;
            try { File.Move(Path, Path + ".bak", overwrite: true); } catch (IOException) { }
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
        var tmp = Path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(settings, Options));
        if (File.Exists(Path)) File.Replace(tmp, Path, null);
        else File.Move(tmp, Path);
    }

    private static AppSettings Normalize(AppSettings s)
    {
        s.WarningSeconds = Math.Clamp(s.WarningSeconds, 0, 600);
        s.Idle.Minutes = Math.Clamp(s.Idle.Minutes, 1, 600);
        if (s.PresetsMinutes.Count == 0) s.PresetsMinutes = [15, 30, 60, 90, 120];
        s.SchemaVersion = AppSettings.CurrentSchema;
        return s;
    }
}
