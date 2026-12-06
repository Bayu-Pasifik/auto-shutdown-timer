using AutoShutdownTimer.Core.Text;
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
    private HotkeyService? _hotkeys;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _single = SingleInstance.TryAcquire(() => Dispatcher.BeginInvoke(ShowMain));
        if (_single is null) { Shutdown(); return; }

        var settingsPath = Environment.GetEnvironmentVariable("AST_SETTINGS");
        var dry = Environment.GetEnvironmentVariable("AST_DRY_RUN");
        _controller = new AppController(
            new SettingsStore(string.IsNullOrEmpty(settingsPath) ? null : settingsPath),
            string.IsNullOrEmpty(dry) ? null : new DryRunPowerService(dry),
            idleProvider: Environment.GetEnvironmentVariable("AST_FAKE_IDLE") is { Length: > 0 } fake ? new FileIdleProvider(fake) : null);
        ThemeService.Apply(_controller.Settings.Theme);
        LocService.Apply(_controller.Settings.Language);

        _main = new MainWindow(new MainViewModel(_controller));
        _tray = new TrayService(_controller, ShowMain, Quit);
        _controller.Notice += (_, msg) => Dispatcher.BeginInvoke(() => _tray.Balloon(T.Get("app.title"), msg));
        _controller.Timer.StateChanged += (_, _) => OnTimerState();
        _controller.Timer.Ticked += (_, _) => _warning?.Update();
        _controller.SaveStatus += (_, s) => _warning?.SetStatus(s);

        _hotkeys = new HotkeyService();
        _hotkeys.Pressed += (_, id) => OnHotkey(id);
        _controller.SettingsApplied += (_, _) => ApplyHotkeys();
        ApplyHotkeys();

        _controller.Start();
        if (_controller.StartupRestore == RestoreOutcome.Stale)
            _tray.Balloon(T.Get("notify.stale.title"), T.Get("notify.stale.text"));

        var tray = e.Args.Contains("--tray");
        if (!tray) ShowMain();
        OnTimerState();
    }

    private void ShowMain() => _main?.ShowAndActivate();

    private void ApplyHotkeys()
    {
        if (_controller is null || _hotkeys is null) return;
        Register(HotkeyService.StartId, _controller.Settings.Hotkeys.Start, "mulai");
        Register(HotkeyService.CancelId, _controller.Settings.Hotkeys.Cancel, "batal");
    }

    private void Register(int id, string text, string label)
    {
        if (!Core.Hotkeys.HotkeyParser.TryParse(text, out var hk, out _)) { _hotkeys!.Unregister(id); return; }
        if (!_hotkeys!.Register(id, hk))
            _tray?.Balloon(T.Get("notify.hotkey.title"), T.Get("notify.hotkey.text", label, hk));
    }

    private void OnHotkey(int id)
    {
        if (_controller is null) return;
        if (id == HotkeyService.StartId && _controller.Timer.State == TimerState.Idle)
        {
            var minutes = Math.Clamp(_controller.Settings.LastDurationMinutes, 1, 24 * 60);
            _controller.StartTimer(TimeSpan.FromMinutes(minutes), _controller.Settings.DefaultAction);
            _tray?.Balloon(T.Get("notify.started.title"), T.Get("notify.started.text", minutes, Services.ActionOption.For(_controller.Settings.DefaultAction).Label));
        }
        else if (id == HotkeyService.CancelId && _controller.Timer.State != TimerState.Idle)
        {
            _controller.Cancel();
            _tray?.Balloon(T.Get("notify.cancelled.title"), T.Get("notify.cancelled.text"));
        }
    }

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
                _tray?.Balloon(T.Get("notify.warning.title"), T.Get("notify.soon", Services.ActionOption.Phrase(_controller.Timer.Action)));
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
        _hotkeys?.Dispose();
        _tray?.Dispose();
        _controller?.Dispose();
        _single?.Dispose();
        Shutdown();
    }
}
