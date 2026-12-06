namespace AutoShutdownTimer.Core.AutoSave;

/// <summary>
/// Editor teks buatan pengguna. Dikenali lewat nama proses; dokumen "belum tersimpan" dikenali dari penanda
/// (mis. "*") di awal atau akhir judul jendela.
/// </summary>
public sealed class CustomEditor
{
    public bool Enabled { get; set; } = true;
    public string Name { get; set; } = "";
    /// <summary>Nama proses tanpa ".exe" (seperti di Task Manager, tab Details).</summary>
    public string Process { get; set; } = "";
    public string DirtyMarker { get; set; } = "*";
    /// <summary>Teks akhir judul yang dibuang saat membuat nama file, mis. " - Sublime Text". Boleh kosong.</summary>
    public string TitleSuffix { get; set; } = "";
    public string Extension { get; set; } = ".txt";

    public static string NormalizeProcess(string? value)
    {
        var s = (value ?? "").Trim();
        return s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? s[..^4].TrimEnd() : s;
    }

    /// <summary>Valid bila proses dan penanda terisi. Penanda kosong akan menganggap semua jendela belum tersimpan.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsValid => NormalizeProcess(Process).Length > 0 && DirtyMarker.Trim().Length > 0;

    /// <summary>Penanda ada di awal judul, di akhir judul, atau tepat sebelum " - ".</summary>
    public bool IsDirty(string title)
    {
        var m = DirtyMarker.Trim();
        if (m.Length == 0 || string.IsNullOrWhiteSpace(title)) return false;
        var t = title.Trim();
        return t.StartsWith(m, StringComparison.Ordinal)
            || t.EndsWith(m, StringComparison.Ordinal)
            || t.Contains(m + " - ", StringComparison.Ordinal);
    }

    /// <summary>Nama dasar file dari judul jendela: tanpa penanda, tanpa sufiks aplikasi, tanpa ekstensi.</summary>
    public string BaseName(string title)
    {
        var m = DirtyMarker.Trim();
        var t = (title ?? "").Trim();
        if (m.Length > 0)
        {
            if (t.StartsWith(m, StringComparison.Ordinal)) t = t[m.Length..].TrimStart();
            t = t.Replace(m + " - ", " - ", StringComparison.Ordinal);
            if (t.EndsWith(m, StringComparison.Ordinal)) t = t[..^m.Length].TrimEnd();
        }

        var suffix = TitleSuffix.Trim().Length > 0 ? TitleSuffix : null;
        var i = suffix is null ? -1 : t.LastIndexOf(suffix, StringComparison.OrdinalIgnoreCase);
        if (i > 0) t = t[..i];
        else
        {
            // Tanpa sufiks yang cocok: ambil bagian pertama sebelum " - " ("file.txt - Editor").
            var sep = t.IndexOf(" - ", StringComparison.Ordinal);
            if (sep > 0) t = t[..sep];
        }
        return Path.GetFileNameWithoutExtension(t.Trim());
    }
}
