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
    private bool _saving;

    public WarningWindow(AppController controller)
    {
        InitializeComponent();
        _c = controller;
        Info.Text = _c.Settings.AutoSave.Enabled
            ? "Pekerjaan yang belum tersimpan akan disimpan otomatis lebih dulu."
            : "Simpan pekerjaan Anda sekarang.";
        Loaded += (_, _) => { CancelButton.Focus(); SystemSounds.Exclamation.Play(); };
        Update();
    }

    public void Update()
    {
        if (_saving) return;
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

    /// <summary>Mode menyimpan: waktu sudah habis, aplikasi sedang menyimpan dokumen sebelum aksi daya.</summary>
    public void ShowSaving()
    {
        _saving = true;
        Heading.Text = "Menyimpan pekerjaan…";
        Count.Visibility = Visibility.Collapsed;
        Info.Text = "Mohon tunggu.";
        CancelButton.IsEnabled = false;
        PostponeButton.IsEnabled = false;
    }

    public void SetStatus(string text)
    {
        if (_saving) Info.Text = text;
    }

    private void OnCancel(object sender, RoutedEventArgs e) => _c.Cancel();
    private void OnPostpone(object sender, RoutedEventArgs e) => _c.Postpone(TimeSpan.FromMinutes(15));
}
