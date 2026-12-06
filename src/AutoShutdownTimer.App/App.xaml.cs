using System.Windows;
using AutoShutdownTimer.App.Services;
using AutoShutdownTimer.App.ViewModels;
using AutoShutdownTimer.App.Views;
using AutoShutdownTimer.Core.Settings;
using AutoShutdownTimer.Core.Timing;

namespace AutoShutdownTimer.App;

public partial class App : Application
{
    private SingleInstance? _single;
    private AppController? _controller;
    private TrayService? _tray;
    private MainWindow? _main;
    private WarningWindow? _warning;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _single = SingleInstance.TryAcquire(() => Dispatcher.BeginInvoke(ShowMain));
        if (_single is null) { Shutdown(); return; }

        var settingsPath = Environment.GetEnvironmentVariable("AST_SETTINGS");
        var dry = Environment.GetEnvironmentVariable("AST_DRY_RUN");
        _controller = new AppController(
            new SettingsStore(string.IsNullOrEmpty(settingsPath) ? null : settingsPath),
            string.IsNullOrEmpty(dry) ? null : new DryRunPowerService(dry));
        ThemeService.Apply(_controller.Settings.Theme);

        _main = new MainWindow(new MainViewModel(_controller));
        _tray = new TrayService(_controller, ShowMain, Quit);
        _controller.Notice += (_, msg) => Dispatcher.BeginInvoke(() => _tray.Balloon("Auto Shutdown Timer", msg));
        _controller.Timer.StateChanged += (_, _) => OnTimerState();
        _controller.Timer.Ticked += (_, _) => _warning?.Update();
        _controller.SaveStatus += (_, s) => _warning?.SetStatus(s);

        _controller.Start();
        if (_controller.StartupRestore == RestoreOutcome.Stale)
            _tray.Balloon("Timer sebelumnya dibatalkan", "Waktunya sudah lewat jauh saat aplikasi tidak berjalan, jadi tidak dieksekusi.");

        var tray = e.Args.Contains("--tray");
        if (!tray) ShowMain();
        OnTimerState();
    }

    private void ShowMain() => _main?.ShowAndActivate();

    private void OnTimerState()
    {
        if (_controller is null || _main is null) return;
        _main.UpdateStateDot(_controller.Timer.State);
        if (_controller.Timer.State == TimerState.Executing)
        {
            if (_warning is null && _controller.Settings.AutoSave.Enabled)
            {
                _warning = new WarningWindow(_controller);
                _warning.Closed += (_, _) => _warning = null;
                _warning.Show();
            }
            _warning?.ShowSaving();
        }
        else if (_controller.Timer.State == TimerState.Warning)
        {
            if (_warning is null)
            {
                _warning = new WarningWindow(_controller);
                _warning.Closed += (_, _) => _warning = null;
                _warning.Show();
                _tray?.Balloon("Peringatan", Services.ActionOption.Phrase(_controller.Timer.Action) + " sebentar lagi.");
            }
        }
        else if (_warning is not null)
        {
            var w = _warning;
            _warning = null;
            w.Close();
        }
    }

    private void Quit()
    {
        if (_main is not null) _main.Quitting = true;
        _warning?.Close();
        _tray?.Dispose();
        _controller?.Dispose();
        _single?.Dispose();
        Shutdown();
    }
}
