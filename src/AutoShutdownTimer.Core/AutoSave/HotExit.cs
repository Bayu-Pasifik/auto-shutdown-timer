using System.Text.RegularExpressions;

namespace AutoShutdownTimer.Core.AutoSave;

/// <summary>Memeriksa apakah editor punya pemulihan sendiri (hot-exit/snapshot) agar tab yang tidak aktif tetap aman.</summary>
public static partial class HotExit
{
    [GeneratedRegex("\"files\\.hotExit\"\\s*:\\s*\"(?<v>[A-Za-z]+)\"")]
    private static partial Regex VsCodeRegex();

    [GeneratedRegex("isSnapshotMode\\s*=\\s*\"(?<v>yes|no)\"", RegexOptions.IgnoreCase)]
    private static partial Regex NppRegex();

    /// <summary>VS Code: aktif kecuali <c>files.hotExit</c> bernilai "off".</summary>
    public static bool VsCodeEnabled(string? settingsJson)
    {
        if (string.IsNullOrWhiteSpace(settingsJson)) return true;
        var m = VsCodeRegex().Match(settingsJson);
        return !m.Success || !m.Groups["v"].Value.Equals("off", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Notepad++: snapshot aktif secara default; mati bila <c>isSnapshotMode="no"</c>.</summary>
    public static bool NotepadPlusPlusEnabled(string? configXml)
    {
        if (string.IsNullOrWhiteSpace(configXml)) return true;
        var m = NppRegex().Match(configXml);
        return !m.Success || m.Groups["v"].Value.Equals("yes", StringComparison.OrdinalIgnoreCase);
    }

    public static string? ReadVsCodeSettings() => ReadOrNull(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Code", "User", "settings.json"));

    public static string? ReadNppConfig() => ReadOrNull(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Notepad++", "config.xml"));

    private static string? ReadOrNull(string path)
    {
        try { return File.Exists(path) ? File.ReadAllText(path) : null; }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }
}
