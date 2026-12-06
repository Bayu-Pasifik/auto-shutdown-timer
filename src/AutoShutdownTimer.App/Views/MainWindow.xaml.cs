using System.Windows;
using System.Windows.Media;
using AutoShutdownTimer.App.ViewModels;
using AutoShutdownTimer.Core.Timing;

namespace AutoShutdownTimer.App.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;

    public MainWindow(MainViewModel vm)
    {
        InitializeComponent();
        DataContext = _vm = vm;
        IsVisibleChanged += (_, _) =>
        {
            if (!IsVisible) Dispatcher.BeginInvoke(Services.MemoryTrim.Run, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        };
    }

    /// <summary>True saat aplikasi benar-benar keluar; selain itu tombol tutup hanya menyembunyikan ke tray.</summary>
    public bool Quitting { get; set; }

    public void ShowAndActivate()
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        Topmost = true; Topmost = false; // paksa ke depan
        Focus();
    }

    private void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void OnCloseToTray(object sender, RoutedEventArgs e) => Hide();
    private void OnCloseSettings(object sender, RoutedEventArgs e) => _vm.IsSettingsOpen = false;

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (!Quitting)
        {
            e.Cancel = true;
            Hide();
        }
        base.OnClosing(e);
    }

    /// <summary>Warna titik status di title bar.</summary>
    public void UpdateStateDot(TimerState state)
    {
        var key = state switch
        {
            TimerState.Running or TimerState.Paused => "AccentBrush",
            TimerState.Warning or TimerState.Executing => "WarnBrush",
            _ => "Text2Brush",
        };
        StateDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, key);
    }
}
