using AutoShutdownTimer.Core.Power;
using AutoShutdownTimer.Core.Settings;

namespace AutoShutdownTimer.Core.Timing;

/// <summary>Jadwal harian. Waktu dihitung dalam jam lokal sehingga aman terhadap pergantian DST.</summary>
public sealed class ScheduleService
{
    private readonly IClock _clock;
    private DateTime? _lastFired;

    public ScheduleService(IClock clock) => _clock = clock;

    public ScheduleSettings Settings { get; set; } = new();

    public event EventHandler<PowerAction>? Due;

    /// <summary>Kejadian berikutnya setelah <paramref name="from"/> (jam lokal), atau null bila nonaktif.</summary>
    public static DateTime? NextOccurrence(ScheduleSettings s, DateTime from)
    {
        if (!s.Enabled || s.Days.Count == 0) return null;
        for (int i = 0; i <= 7; i++)
        {
            var day = from.Date.AddDays(i);
            if (!s.Days.Contains(day.DayOfWeek)) continue;
            var at = day + s.Time.ToTimeSpan();
            if (at > from) return at;
        }
        return null;
    }

    /// <summary>Panggil berkala. Memicu <see cref="Due"/> sekali per kejadian.</summary>
    public void Check()
    {
        var s = Settings;
        if (!s.Enabled) return;
        var now = _clock.LocalNow;
        var today = now.Date + s.Time.ToTimeSpan();
        if (!s.Days.Contains(now.DayOfWeek)) return;
        // Jendela 2 menit supaya pemeriksaan yang telat sedikit tidak terlewat, tanpa memicu jadwal lama.
        if (now >= today && now < today.AddMinutes(2) && _lastFired != today)
        {
            _lastFired = today;
            Due?.Invoke(this, s.Action);
        }
    }
}
