using System.Media;
using System.Windows;
using AutoShutdownTimer.App.Services;
using AutoShutdownTimer.App.ViewModels;
using AutoShutdownTimer.Core.Timing;

namespace AutoShutdownTimer.App.Views;

public partial class WarningWindow : Window
{
    private readonly AppController _c;
    private long _lastBeepSecond = -1;

    public WarningWindow(AppController controller)
    {
        InitializeComponent();
        _c = controller;
        Info.Text = "Aplikasi akan menyimpan pekerjaan Anda lebih dulu bila diaktifkan.";
        Loaded += (_, _) => { CancelButton.Focus(); SystemSounds.Exclamation.Play(); };
        Update();
    }

    public void Update()
    {
        var t = _c.Timer;
        Heading.Text = Services.ActionOption.Phrase(t.Action);
        var rem = t.Remaining;
        Count.Text = MainViewModel.Format(rem)[3..]; // mm:ss
        var sec = (long)Math.Ceiling(rem.TotalSeconds);
        if (sec <= 10 && sec > 0 && sec != _lastBeepSecond)
        {
            _lastBeepSecond = sec;
            SystemSounds.Beep.Play();
        }
    }

    private void OnCancel(object sender, RoutedEventArgs e) => _c.Cancel();
    private void OnPostpone(object sender, RoutedEventArgs e) => _c.Postpone(TimeSpan.FromMinutes(15));
}
