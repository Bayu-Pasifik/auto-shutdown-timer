using AutoShutdownTimer.Core.Text;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AutoShutdownTimer.App.Services;

/// <summary>Item pilihan (ComboBox) dengan label yang ikut berganti saat bahasa diubah.</summary>
public class LocOption : ObservableObject
{
    private readonly string _key;
    private readonly object[] _args;

    public LocOption(string key, params object[] args)
    {
        _key = key;
        _args = args;
        LocService.LanguageChanged += (_, _) => OnPropertyChanged(nameof(Label));
    }

    public string Label => T.Get(_key, _args);
    public override string ToString() => Label;
}
