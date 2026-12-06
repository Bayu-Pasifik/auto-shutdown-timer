using System.Windows;
using Microsoft.Win32;

namespace AutoShutdownTimer.App.Services;

public static class ThemeService
{
    /// <param name="theme">"dark", "light", atau "system".</param>
    public static void Apply(string theme)
    {
        var light = theme switch
        {
            "light" => true,
            "system" => SystemUsesLightTheme(),
            _ => false,
        };
        var dicts = Application.Current.Resources.MergedDictionaries;
        var uri = new Uri(light ? "Themes/Light.xaml" : "Themes/Dark.xaml", UriKind.Relative);
        // Kamus tema selalu di indeks 0; Controls.xaml mengikuti.
        dicts[0] = new ResourceDictionary { Source = uri };
    }

    private static bool SystemUsesLightTheme()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return key?.GetValue("AppsUseLightTheme") is int v && v == 1;
    }
}
