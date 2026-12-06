using System.Text.Json;
using System.Text.Json.Serialization;

namespace AutoShutdownTimer.Core.Settings;

public enum HistoryKind { Start, Schedule, Idle, Cancel, Postpone, Execute, Saved, Blocked, Monitor }

public sealed record HistoryEntry(DateTimeOffset At, HistoryKind Kind, string Message);

/// <summary>Riwayat aksi (F12): satu JSON per baris, otomatis dipangkas agar tidak membesar.</summary>
public sealed class HistoryLog
{
    private const int MaxLines = 300;
    private const int KeepLines = 200;

    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _path;
    private readonly Timing.IClock _clock;
    private readonly object _lock = new();

    public HistoryLog(string path, Timing.IClock? clock = null)
    {
        _path = path;
        _clock = clock ?? Timing.SystemClock.Instance;
    }

    public void Add(HistoryKind kind, string message)
    {
        var line = JsonSerializer.Serialize(new HistoryEntry(_clock.UtcNow, kind, message), Options);
        lock (_lock)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                File.AppendAllText(_path, line + Environment.NewLine);
                Trim();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Riwayat bersifat tambahan: gagal menulis tidak boleh mengganggu timer.
            }
        }
    }

    /// <summary>Entri terbaru lebih dulu.</summary>
    public IReadOnlyList<HistoryEntry> ReadLast(int count)
    {
        lock (_lock)
        {
            if (!File.Exists(_path)) return [];
            string[] lines;
            try { lines = File.ReadAllLines(_path); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return []; }
            var list = new List<HistoryEntry>();
            for (int i = lines.Length - 1; i >= 0 && list.Count < count; i--)
            {
                try { if (JsonSerializer.Deserialize<HistoryEntry>(lines[i], Options) is { } e) list.Add(e); }
                catch (JsonException) { /* baris rusak dilewati */ }
            }
            return list;
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            try { if (File.Exists(_path)) File.Delete(_path); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    private void Trim()
    {
        var lines = File.ReadAllLines(_path);
        if (lines.Length <= MaxLines) return;
        File.WriteAllLines(_path, lines[^KeepLines..]);
    }
}
