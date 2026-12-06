using System.Text;

namespace AutoShutdownTimer.Core.AutoSave;

public enum SaveOutcome
{
    /// <summary>Dokumen bernama disimpan di lokasi aslinya.</summary>
    SavedInPlace,
    /// <summary>Dokumen baru disimpan ke folder AutoSave.</summary>
    SavedNew,
    /// <summary>Tidak disimpan oleh aplikasi ini, tetapi aplikasi punya pemulihan sendiri (hot-exit/snapshot).</summary>
    Protected,
    /// <summary>Informasi saja: tidak bisa ditangani otomatis.</summary>
    Unsupported,
    Failed,
}

public sealed record SaveItem(string App, string Title, SaveOutcome Outcome, string? Path = null, string? Message = null);

public sealed class SaveReport
{
    public DateTimeOffset StartedAt { get; set; }
    public string? Folder { get; set; }
    public bool UsedFallbackFolder { get; set; }
    public List<SaveItem> Items { get; set; } = [];

    public bool HasFailures => Items.Any(i => i.Outcome == SaveOutcome.Failed);
    public int SavedCount => Items.Count(i => i.Outcome is SaveOutcome.SavedInPlace or SaveOutcome.SavedNew);
    public int FailedCount => Items.Count(i => i.Outcome == SaveOutcome.Failed);

    public string Summary =>
        Items.Count == 0 ? "Tidak ada pekerjaan yang perlu disimpan."
        : $"{SavedCount} disimpan, {FailedCount} gagal" + (Items.Any(i => i.Outcome is SaveOutcome.Protected or SaveOutcome.Unsupported) ? ", ada catatan." : ".");

    public string ToText()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Laporan simpan otomatis — {StartedAt.LocalDateTime:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine(Summary);
        if (Folder is not null) sb.AppendLine($"Folder: {Folder}{(UsedFallbackFolder ? " (folder cadangan; folder yang dipilih tidak bisa dibuat)" : "")}");
        sb.AppendLine();
        foreach (var i in Items)
        {
            var label = i.Outcome switch
            {
                SaveOutcome.SavedInPlace => "DISIMPAN",
                SaveOutcome.SavedNew => "DISIMPAN (BARU)",
                SaveOutcome.Protected => "DILINDUNGI",
                SaveOutcome.Unsupported => "CATATAN",
                _ => "GAGAL",
            };
            sb.Append($"[{label}] {i.App}: {i.Title}");
            if (i.Path is not null) sb.Append($" → {i.Path}");
            if (i.Message is not null) sb.Append($" ({i.Message})");
            sb.AppendLine();
        }
        return sb.ToString();
    }
}

public static class AutoSavePolicy
{
    /// <summary>Apakah aksi daya boleh dilanjutkan setelah simpan otomatis (F18).</summary>
    public static bool ShouldProceed(SaveReport report, Settings.SaveFailurePolicy policy) =>
        !report.HasFailures || policy == Settings.SaveFailurePolicy.Continue;
}
