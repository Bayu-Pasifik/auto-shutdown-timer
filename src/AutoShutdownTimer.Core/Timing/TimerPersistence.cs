using AutoShutdownTimer.Core.Settings;

namespace AutoShutdownTimer.Core.Timing;

public enum RestoreOutcome
{
    /// <summary>Tidak ada timer tersimpan.</summary>
    None,
    /// <summary>Timer dilanjutkan.</summary>
    Resumed,
    /// <summary>Waktu sudah lewat jauh; tanya pengguna sebelum eksekusi (<see cref="TimerPersistence.Pending"/>).</summary>
    Stale,
}

/// <summary>Menyimpan timer aktif ke settings agar bertahan setelah aplikasi ditutup/dibuka lagi (F8).</summary>
public sealed class TimerPersistence
{
    public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(10);

    private readonly CountdownTimer _timer;
    private readonly SettingsStore _store;
    private readonly AppSettings _settings;
    private readonly IClock _clock;

    public TimerPersistence(CountdownTimer timer, SettingsStore store, AppSettings settings, IClock clock)
    {
        _timer = timer; _store = store; _settings = settings; _clock = clock;
        _timer.StateChanged += (_, _) => Persist();
    }

    public ActiveTimerRecord? Pending { get; private set; }

    public RestoreOutcome Restore()
    {
        var rec = _settings.ActiveTimer;
        if (rec is null) return RestoreOutcome.None;
        if (_clock.UtcNow - rec.EndsAtUtc > StaleAfter)
        {
            Pending = rec;
            _settings.ActiveTimer = null;
            _store.Save(_settings);
            return RestoreOutcome.Stale;
        }
        _timer.Restore(rec.EndsAtUtc, rec.Action);
        return RestoreOutcome.Resumed;
    }

    private void Persist()
    {
        // Hanya timer yang benar-benar berjalan yang disimpan; Paused/Executing/Idle dihapus.
        _settings.ActiveTimer = _timer.State is TimerState.Running or TimerState.Warning && _timer.EndsAtUtc is { } e
            ? new ActiveTimerRecord { EndsAtUtc = e, Action = _timer.Action }
            : null;
        _store.Save(_settings);
    }
}
