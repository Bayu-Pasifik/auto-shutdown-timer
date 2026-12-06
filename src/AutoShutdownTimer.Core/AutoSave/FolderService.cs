using System.Text;
using AutoShutdownTimer.Core.Timing;

namespace AutoShutdownTimer.Core.AutoSave;

/// <summary>Menentukan folder sesi <c>Root\yyyy-MM-dd_HHmm\&lt;App&gt;\</c> dan nama file unik. Tidak menimpa file yang ada.</summary>
public sealed class FolderService
{
    private readonly IClock _clock;
    private readonly string _configuredRoot;
    private readonly string _fallbackRoot;
    private string? _root;
    private string? _session;

    public FolderService(string configuredRoot, IClock clock, string? fallbackRoot = null)
    {
        _configuredRoot = configuredRoot;
        _clock = clock;
        _fallbackRoot = fallbackRoot ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "AutoSave");
    }

    public bool UsedFallback { get; private set; }

    /// <summary>Folder akar yang dipakai: folder pilihan pengguna, atau cadangan bila drive/folder tidak bisa dibuat.</summary>
    public string Root => _root ??= ResolveRoot();

    /// <summary>Folder sesi (dibuat saat pertama kali diminta).</summary>
    public string Session
    {
        get
        {
            if (_session is not null) return _session;
            var name = _clock.LocalNow.ToString("yyyy-MM-dd_HHmm");
            var path = Path.Combine(Root, name);
            Directory.CreateDirectory(path);
            return _session = path;
        }
    }

    public bool SessionCreated => _session is not null;

    /// <summary>Path file baru yang unik, mis. <c>Session\Word\Dokumen1_233012.docx</c>.</summary>
    public string NewFilePath(string app, string title, string extension)
    {
        var dir = Path.Combine(Session, Sanitize(app));
        Directory.CreateDirectory(dir);
        var stem = $"{Sanitize(title)}_{_clock.LocalNow:HHmmss}";
        var ext = extension.StartsWith('.') ? extension : "." + extension;
        var path = Path.Combine(dir, stem + ext);
        for (int n = 2; File.Exists(path); n++)
            path = Path.Combine(dir, $"{stem}-{n}{ext}");
        return path;
    }

    public static string Sanitize(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var sb = new StringBuilder();
        foreach (var ch in name.Trim())
            sb.Append(Array.IndexOf(invalid, ch) >= 0 || char.IsControl(ch) ? '_' : ch);
        var s = sb.ToString().Trim(' ', '.', '_');
        if (s.Length > 60) s = s[..60].TrimEnd(' ', '.', '_');
        return s.Length == 0 ? "Untitled" : s;
    }

    private string ResolveRoot()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_configuredRoot)) throw new ArgumentException("kosong");
            var full = Path.GetFullPath(_configuredRoot);
            Directory.CreateDirectory(full);
            return full;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            UsedFallback = true;
            Directory.CreateDirectory(_fallbackRoot);
            return _fallbackRoot;
        }
    }
}
