using System.Globalization;

namespace AutoShutdownTimer.Core.Text;

/// <summary>
/// Teks antarmuka dua bahasa (id/en). Satu sumber untuk kode dan XAML.
/// Kunci yang hilang di bahasa aktif jatuh ke Indonesia, lalu ke nama kunci itu sendiri.
/// </summary>
public static class T
{
    private static string _lang = "id";

    public static string Language
    {
        get => _lang;
        set => _lang = value == "en" ? "en" : "id";
    }

    public static IReadOnlyDictionary<string, string> Indonesian => Strings.Id;
    public static IReadOnlyDictionary<string, string> English => Strings.En;

    public static string Get(string key)
    {
        var primary = _lang == "en" ? Strings.En : Strings.Id;
        if (primary.TryGetValue(key, out var v)) return v;
        return Strings.Id.TryGetValue(key, out var fallback) ? fallback : key;
    }

    public static string Get(string key, params object?[] args) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), args);

    /// <summary>Budaya untuk format tanggal/hari sesuai bahasa aktif.</summary>
    public static CultureInfo Culture => CultureInfo.GetCultureInfo(_lang == "en" ? "en-US" : "id-ID");
}
