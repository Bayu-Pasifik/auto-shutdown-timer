using AutoShutdownTimer.Core.Text;
using System.IO;
using System.Windows.Threading;
using AutoShutdownTimer.Core.AutoSave;
using AutoShutdownTimer.Core.Power;
using AutoShutdownTimer.Core.Settings;
using AutoShutdownTimer.Core.Timing;
using Microsoft.Win32;

namespace AutoShutdownTimer.App.Services;

public enum TriggerSource { Manual, Schedule, Idle }

/// <summary>Menyatukan timer, jadwal, idle, daya, dan settings; digerakkan oleh DispatcherTimer.</summary>
public sealed class AppController : IDisposable
{
    private readonly DispatcherTimer _ticker = new(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(250) };
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private int _tickCount;
    private bool _executing;

    private readonly IIdleProvider _idleProvider;

    public AppController(SettingsStore store, IPowerActionService? power = null, IClock? clock = null, IIdleProvider? idleProvider = null)
    {
        Store = store;
        Settings = store.Load();
        Clock = clock ?? SystemClock.Instance;
        Power = power ?? new PowerActionService();
        Timer = new CountdownTimer(Clock, Settings.WarningSeconds);
        Persistence = new TimerPersistence(Timer, Store, Settings, Clock);
        Schedule = new ScheduleService(Clock);
        _idleProvider = idleProvider ?? new Win32IdleProvider();
        Idle = new IdleMonitor(_idleProvider);
        MonitorIdle = new IdleMonitor(_idleProvider);
        Media = new MediaActivityTracker(Clock, new WasapiAudioLevelSource());
        Idle.SuppressWhen = MediaSuppresses;
        MonitorIdle.SuppressWhen = MediaSuppresses;
        MonitorIdle.ThresholdReached += (_, _) => TurnMonitorOff();
        Autostart = new AutostartService();
        Log = new HistoryLog(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(store.Path)!, "history.jsonl"), Clock);
        AutoSave = new AutoSaveCoordinator(
            [new OfficeSaver(OfficeKind.Word), new OfficeSaver(OfficeKind.Excel), new OfficeSaver(OfficeKind.PowerPoint), .. EditorWindowSaver.Defaults()],
            Clock);
        BeforeExecute = AutoSaveBeforeActionAsync;

        Timer.Elapsed += (_, action) => _ = OnElapsedAsync(action);
        Schedule.Due += (_, action) => Trigger(TriggerSource.Schedule, action);
        Idle.ThresholdReached += (_, _) => Trigger(TriggerSource.Idle, Settings.Idle.Action);
        _ticker.Tick += (_, _) => OnTick();
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        ApplySettings();
    }

    public SettingsStore Store { get; }
    public AppSettings Settings { get; }
    public IClock Clock { get; }
    public IPowerActionService Power { get; }
    public CountdownTimer Timer { get; }
    public TimerPersistence Persistence { get; }
    public ScheduleService Schedule { get; }
    public IdleMonitor Idle { get; }

    /// <summary>Idle terpisah untuk mematikan layar saja (F11), lebih cepat dari shutdown.</summary>
    public IdleMonitor MonitorIdle { get; }
    public MediaActivityTracker Media { get; }
    public AutostartService Autostart { get; }
    public AutoSaveCoordinator AutoSave { get; }
    public HistoryLog Log { get; }

    /// <summary>Riwayat berubah (untuk menyegarkan tampilan).</summary>
    public event EventHandler? HistoryChanged;

    private void Record(HistoryKind kind, string message)
    {
        Log.Add(kind, message);
        HistoryChanged?.Invoke(this, EventArgs.Empty);
    }
    public SaveReport? LastReport { get; private set; }

    /// <summary>Status singkat proses simpan otomatis (untuk jendela peringatan).</summary>
    public event EventHandler<string>? SaveStatus;

    /// <summary>Sumber peringatan yang sedang berjalan (untuk membatalkan peringatan idle saat ada aktivitas).</summary>
    public TriggerSource WarningSource { get; private set; } = TriggerSource.Manual;

    /// <summary>Hasil pemulihan timer saat startup.</summary>
    public RestoreOutcome StartupRestore { get; private set; }

    /// <summary>Hook sebelum aksi dijalankan (mis. simpan otomatis). Mengembalikan false untuk membatalkan aksi.</summary>
    public Func<PowerAction, Task<bool>>? BeforeExecute { get; set; }

    /// <summary>Dipanggil bila aksi daya gagal atau dibatalkan oleh hook.</summary>
    public event EventHandler<string>? Notice;

    public void Start()
    {
        StartupRestore = Persistence.Restore();
        _ticker.Start();
    }

    public void ApplySettings()
    {
        Timer.WarningSeconds = Settings.WarningSeconds;
        Schedule.Settings = Settings.Schedule;
        Idle.Enabled = Settings.Idle.Enabled;
        Idle.Threshold = TimeSpan.FromMinutes(Settings.Idle.Minutes);
        MonitorIdle.Enabled = Settings.Idle.MonitorOffMinutes > 0;
        MonitorIdle.Threshold = TimeSpan.FromMinutes(Math.Max(1, Settings.Idle.MonitorOffMinutes));
        try
        {
            var exe = Environment.ProcessPath;
            if (exe is not null && Autostart.IsEnabled != Settings.Autostart)
                Autostart.Set(Settings.Autostart, exe);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            Notice?.Invoke(this, T.Get("notice.autostart"));
        }
    }

    public void SaveSettings()
    {
        try { Store.Save(Settings); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Notice?.Invoke(this, T.Get("notice.savesettings"));
        }
    }

    /// <summary>Dipicu setelah pengaturan berubah (mis. untuk mendaftar ulang hotkey).</summary>
    public event EventHandler? SettingsApplied;

    public void ApplyAndSave()
    {
        ApplySettings();
        SaveSettings();
        SettingsApplied?.Invoke(this, EventArgs.Empty);
    }

    public void StartTimer(TimeSpan duration, PowerAction action)
    {
        WarningSource = TriggerSource.Manual;
        Settings.LastDurationMinutes = (int)Math.Round(duration.TotalMinutes);
        Timer.Start(duration, action);
        Record(HistoryKind.Start, T.Get("history.start", (int)Math.Round(duration.TotalMinutes), ActionOption.For(action).Label));
    }

    public void Cancel()
    {
        if (Timer.Cancel()) Record(HistoryKind.Cancel, T.Get("history.cancel"));
    }

    public void Postpone(TimeSpan extra)
    {
        WarningSource = TriggerSource.Manual;
        if (Timer.Postpone(extra)) Record(HistoryKind.Postpone, T.Get("history.postpone", (int)extra.TotalMinutes));
    }

    /// <summary>Jalankan simpan otomatis sekarang (juga dipakai tombol "Simpan sekarang").</summary>
    public async Task<SaveReport> RunAutoSaveAsync()
    {
        var progress = new Progress<string>(s => SaveStatus?.Invoke(this, s));
        var custom = Settings.AutoSave.CustomEditors.Select(EditorWindowSaver.FromCustom).OfType<EditorWindowSaver>().ToList();
        var report = await AutoSave.RunAsync(Settings.AutoSave, progress: progress, extraSavers: custom);
        LastReport = report;
        if (report.Items.Count > 0) Record(HistoryKind.Saved, T.Get("history.saved", report.Summary));
        if (report.Folder is not null)
        {
            Settings.LastReportPath = System.IO.Path.Combine(report.Folder, "report.txt");
            SaveSettings();
        }
        return report;
    }

    private async Task<bool> AutoSaveBeforeActionAsync(PowerAction action)
    {
        if (!Settings.AutoSave.Enabled || action == PowerAction.MonitorOff) return true;
        var report = await RunAutoSaveAsync();
        if (!AutoSavePolicy.ShouldProceed(report, Settings.AutoSave.OnFailure))
        {
            Notice?.Invoke(this, T.Get("notice.blocked", report.FailedCount));
            return false;
        }
        return true;
    }

    private void Trigger(TriggerSource source, PowerAction action)
    {
        if (Timer.State is TimerState.Warning or TimerState.Executing) return;
        WarningSource = source;
        Timer.BeginWarning(action);
        Record(source == TriggerSource.Idle ? HistoryKind.Idle : HistoryKind.Schedule,
            T.Get(source == TriggerSource.Idle ? "history.idle" : "history.schedule", ActionOption.For(action).Label));
    }

    private bool MediaSuppresses() => Settings.Idle.PauseWhenMediaPlaying && Media.IsMediaPlaying;

    private void TurnMonitorOff()
    {
        if (Power.Execute(PowerAction.MonitorOff, false)) Record(HistoryKind.Monitor, T.Get("history.monitor"));
    }

    private void OnTick()
    {
        Timer.Tick();
        _tickCount++;
        if (_tickCount % 4 == 0 && (Idle.Enabled || MonitorIdle.Enabled)) Media.Sample(); // tiap 1 detik
        if (_tickCount % 20 == 0) // tiap 5 detik
        {
            Idle.Check();
            MonitorIdle.Check();
            Schedule.Check();
            // Peringatan karena idle dibatalkan bila pengguna kembali aktif.
            if (Timer.State == TimerState.Warning && WarningSource == TriggerSource.Idle
                && (_idleProvider.GetIdleTime() < TimeSpan.FromSeconds(5) || MediaSuppresses()))
                Timer.Cancel();
        }
    }

    private void OnPowerModeChanged(object? sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode != PowerModes.Resume) return;
        _dispatcher.BeginInvoke(() => Timer.NotifyResumed());
    }

    private async Task OnElapsedAsync(PowerAction action)
    {
        if (_executing) return;
        _executing = true;
        try
        {
            if (BeforeExecute is not null && !await BeforeExecute(action))
            {
                Notice?.Invoke(this, T.Get("notice.blocked2"));
                Record(HistoryKind.Blocked, T.Get("history.blocked"));
                return;
            }
            Record(HistoryKind.Execute, T.Get("history.execute", ActionOption.For(action).Label));
            if (!Power.Execute(action, Settings.ForceCloseApps))
                Notice?.Invoke(this, T.Get("notice.powerfail"));
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Notice?.Invoke(this, T.Get("notice.powerfail2", ex.Message));
        }
        finally
        {
            Timer.Finish();
            _executing = false;
        }
    }

    public void Dispose()
    {
        _ticker.Stop();
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
    }
}
