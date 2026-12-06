using System.Windows;
using AutoShutdownTimer.Core.Text;

namespace AutoShutdownTimer.App.Services;

/// <summary>Bahasa antarmuka: mengisi kamus resource "s.&lt;kunci&gt;" untuk XAML dan memberi tahu kode yang membuat teks sendiri.</summary>
public static class LocService
{
    public static event EventHandler? LanguageChanged;

    public static void Apply(string language)
    {
        T.Language = language;
        var res = Application.Current.Resources;
        foreach (var key in T.Indonesian.Keys)
            res["s." + key] = T.Get(key);
        LanguageChanged?.Invoke(null, EventArgs.Empty);
    }
}
