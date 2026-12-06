using AutoShutdownTimer.Core.Power;

namespace AutoShutdownTimer.Core.Timing;

public enum TimerState { Idle, Running, Paused, Warning, Executing }

/// <summary>
/// Timer hitung mundur berbasis waktu akhir absolut. Tidak punya thread sendiri:
/// pemanggil memanggil <see cref="Tick"/> berkala (mis. tiap 250 ms) sehingga mudah diuji.
/// </summary>
public sealed class CountdownTimer
{
    public static readonly TimeSpan MinDuration = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(24);
    public static readonly TimeSpan ResumeGrace = TimeSpan.FromSeconds(10);

    private readonly IClock _clock;
    private TimeSpan _pausedRemaining;

    public CountdownTimer(IClock clock, int warningSeconds = 60)
    {
        _clock = clock;
        WarningSeconds = warningSeconds;
    }

    public TimerState State { get; private set; } = TimerState.Idle;
    public PowerAction Action { get; private set; } = PowerAction.Shutdown;
    public DateTimeOffset? EndsAtUtc { get; private set; }
    public TimeSpan Total { get; private set; }
    public int WarningSeconds { get; set; }

    public TimeSpan Remaining => State switch
    {
        TimerState.Running or TimerState.Warning => Max0(EndsAtUtc!.Value - _clock.UtcNow),
        TimerState.Paused => _pausedRemaining,
        _ => TimeSpan.Zero,
    };

    public event EventHandler? StateChanged;
    public event EventHandler? Ticked;
    /// <summary>Waktu habis. Pemanggil harus menjalankan aksi lalu memanggil <see cref="Finish"/>.</summary>
    public event EventHandler<PowerAction>? Elapsed;

    public void Start(TimeSpan duration, PowerAction action)
    {
        if (duration < MinDuration || duration > MaxDuration)
            throw new ArgumentOutOfRangeException(nameof(duration), "Durasi harus 1 menit sampai 24 jam.");
        Begin(_clock.UtcNow + duration, duration, action, TimerState.Running);
    }

    /// <summary>Pulihkan timer yang tersimpan (waktu akhir absolut).</summary>
    public void Restore(DateTimeOffset endsAtUtc, PowerAction action)
    {
        var remaining = Max0(endsAtUtc - _clock.UtcNow);
        Begin(endsAtUtc, remaining, action, TimerState.Running);
        NotifyResumed();
    }

    /// <summary>Mulai peringatan langsung (dipakai jadwal dan idle).</summary>
    public void BeginWarning(PowerAction action, TimeSpan? lead = null)
    {
        var d = lead ?? TimeSpan.FromSeconds(Math.Max(WarningSeconds, 1));
        Begin(_clock.UtcNow + d, d, action, TimerState.Warning);
    }

    public void Pause()
    {
        if (State != TimerState.Running) return;
        _pausedRemaining = Remaining;
        EndsAtUtc = null;
        SetState(TimerState.Paused);
    }

    public void Resume()
    {
        if (State != TimerState.Paused) return;
        EndsAtUtc = _clock.UtcNow + _pausedRemaining;
        SetState(TimerState.Running);
    }

    /// <summary>Batalkan. Selalu berhasil sampai aksi mulai dieksekusi (FR6).</summary>
    public bool Cancel()
    {
        if (State is TimerState.Idle or TimerState.Executing) return false;
        Reset();
        return true;
    }

    /// <summary>Tunda: sisa waktu menjadi <paramref name="extra"/> dari sekarang.</summary>
    public bool Postpone(TimeSpan extra)
    {
        if (State is not (TimerState.Running or TimerState.Warning)) return false;
        EndsAtUtc = _clock.UtcNow + extra;
        Total = extra;
        SetState(TimerState.Running);
        return true;
    }

    /// <summary>Setelah komputer bangun dari sleep: bila waktu sudah lewat, beri jeda singkat sebelum aksi (FR2).</summary>
    public void NotifyResumed()
    {
        if (State is not (TimerState.Running or TimerState.Warning)) return;
        if (EndsAtUtc!.Value - _clock.UtcNow < ResumeGrace)
        {
            EndsAtUtc = _clock.UtcNow + ResumeGrace;
            SetState(TimerState.Warning);
        }
    }

    /// <summary>Panggil setelah aksi dijalankan (mis. Sleep selesai) atau gagal.</summary>
    public void Finish() => Reset();

    public void Tick()
    {
        if (State is TimerState.Running or TimerState.Warning)
        {
            var rem = Remaining;
            if (rem <= TimeSpan.Zero)
            {
                SetState(TimerState.Executing);
                Ticked?.Invoke(this, EventArgs.Empty);
                Elapsed?.Invoke(this, Action);
                return;
            }
            if (State == TimerState.Running && WarningSeconds > 0 && rem <= TimeSpan.FromSeconds(WarningSeconds))
                SetState(TimerState.Warning);
        }
        Ticked?.Invoke(this, EventArgs.Empty);
    }

    private void Begin(DateTimeOffset endsAt, TimeSpan total, PowerAction action, TimerState state)
    {
        EndsAtUtc = endsAt;
        Total = total;
        Action = action;
        SetState(state);
    }

    private void Reset()
    {
        EndsAtUtc = null;
        Total = TimeSpan.Zero;
        _pausedRemaining = TimeSpan.Zero;
        SetState(TimerState.Idle);
    }

    private void SetState(TimerState s)
    {
        if (State == s) { StateChanged?.Invoke(this, EventArgs.Empty); return; }
        State = s;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private static TimeSpan Max0(TimeSpan t) => t < TimeSpan.Zero ? TimeSpan.Zero : t;
}
