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

    public AppController(SettingsStore store, IPowerActionService? power = null, IClock? clock = null)
    {
        Store = store;
        Settings = store.Load();
        Clock = clock ?? SystemClock.Instance;
        Power = power ?? new PowerActionService();
        Timer = new CountdownTimer(Clock, Settings.WarningSeconds);
        Persistence = new TimerPersistence(Timer, Store, Settings, Clock);
        Schedule = new ScheduleService(Clock);
        Idle = new IdleMonitor(new Win32IdleProvider());
        Autostart = new AutostartService();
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
    public AutostartService Autostart { get; }
    public AutoSaveCoordinator AutoSave { get; }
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
        try
        {
            var exe = Environment.ProcessPath;
            if (exe is not null && Autostart.IsEnabled != Settings.Autostart)
                Autostart.Set(Settings.Autostart, exe);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            Notice?.Invoke(this, "Gagal mengubah pengaturan mulai bersama Windows.");
        }
    }

    public void SaveSettings()
    {
        try { Store.Save(Settings); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Notice?.Invoke(this, "Gagal menyimpan pengaturan.");
        }
    }

    public void ApplyAndSave()
    {
        ApplySettings();
        SaveSettings();
    }

    public void StartTimer(TimeSpan duration, PowerAction action)
    {
        WarningSource = TriggerSource.Manual;
        Timer.Start(duration, action);
    }

    public void Cancel() => Timer.Cancel();

    public void Postpone(TimeSpan extra)
    {
        WarningSource = TriggerSource.Manual;
        Timer.Postpone(extra);
    }

    /// <summary>Jalankan simpan otomatis sekarang (juga dipakai tombol "Simpan sekarang").</summary>
    public async Task<SaveReport> RunAutoSaveAsync()
    {
        var progress = new Progress<string>(s => SaveStatus?.Invoke(this, s));
        var report = await AutoSave.RunAsync(Settings.AutoSave, progress: progress);
        LastReport = report;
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
            Notice?.Invoke(this, $"Tidak dimatikan: {report.FailedCount} dokumen gagal disimpan. Lihat laporan di tray.");
            return false;
        }
        return true;
    }

    private void Trigger(TriggerSource source, PowerAction action)
    {
        if (Timer.State is TimerState.Warning or TimerState.Executing) return;
        WarningSource = source;
        Timer.BeginWarning(action);
    }

    private void OnTick()
    {
        Timer.Tick();
        _tickCount++;
        if (_tickCount % 20 == 0) // tiap 5 detik
        {
            Idle.Check();
            Schedule.Check();
            // Peringatan karena idle dibatalkan bila pengguna kembali aktif.
            if (Timer.State == TimerState.Warning && WarningSource == TriggerSource.Idle
                && new Win32IdleProvider().GetIdleTime() < TimeSpan.FromSeconds(5))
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
                Notice?.Invoke(this, "Aksi dibatalkan karena ada pekerjaan yang gagal disimpan.");
                return;
            }
            if (!Power.Execute(action, Settings.ForceCloseApps))
                Notice?.Invoke(this, "Gagal menjalankan aksi daya.");
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Notice?.Invoke(this, "Gagal menjalankan aksi daya: " + ex.Message);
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
