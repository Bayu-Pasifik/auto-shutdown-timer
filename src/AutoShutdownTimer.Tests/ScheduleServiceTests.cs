using AutoShutdownTimer.Core.Power;
using AutoShutdownTimer.Core.Settings;
using AutoShutdownTimer.Core.Timing;

namespace AutoShutdownTimer.Tests;

public class ScheduleServiceTests
{
    private static ScheduleSettings Sched(params DayOfWeek[] days) => new()
    {
        Enabled = true,
        Time = new TimeOnly(23, 30),
        Days = days.Length == 0 ? [.. Enum.GetValues<DayOfWeek>()] : [.. days],
        Action = PowerAction.Hibernate,
    };

    [Fact]
    public void Next_IsToday_WhenTimeNotPassed()
    {
        var from = new DateTime(2026, 12, 7, 20, 0, 0); // Senin
        Assert.Equal(new DateTime(2026, 12, 7, 23, 30, 0), ScheduleService.NextOccurrence(Sched(), from));
    }

    [Fact]
    public void Next_SkipsToNextActiveDay()
    {
        var from = new DateTime(2026, 12, 7, 23, 45, 0); // Senin lewat 23:30
        Assert.Equal(new DateTime(2026, 12, 9, 23, 30, 0), ScheduleService.NextOccurrence(Sched(DayOfWeek.Wednesday), from));
    }

    [Fact]
    public void Next_NullWhenDisabledOrNoDays()
    {
        var s = Sched(); s.Enabled = false;
        Assert.Null(ScheduleService.NextOccurrence(s, DateTime.Now));
        var s2 = Sched(); s2.Days.Clear();
        Assert.Null(ScheduleService.NextOccurrence(s2, DateTime.Now));
    }

    [Fact]
    public void Check_FiresOncePerOccurrence()
    {
        var clock = new FakeClock { Local = new DateTime(2026, 12, 7, 23, 29, 50) };
        var svc = new ScheduleService(clock) { Settings = Sched() };
        var fired = new List<PowerAction>();
        svc.Due += (_, a) => fired.Add(a);
        svc.Check();
        Assert.Empty(fired);
        clock.Advance(TimeSpan.FromSeconds(15));
        svc.Check(); svc.Check();
        Assert.Equal([PowerAction.Hibernate], fired);
        clock.Advance(TimeSpan.FromDays(1));
        svc.Check();
        Assert.Equal(2, fired.Count);
    }

    [Fact]
    public void Check_IgnoresStaleOccurrence_AndInactiveDays()
    {
        var clock = new FakeClock { Local = new DateTime(2026, 12, 7, 23, 40, 0) }; // 10 menit lewat
        var svc = new ScheduleService(clock) { Settings = Sched() };
        var count = 0;
        svc.Due += (_, _) => count++;
        svc.Check();
        Assert.Equal(0, count);

        clock.Local = new DateTime(2026, 12, 8, 23, 30, 5); // Selasa, hanya Rabu aktif
        svc.Settings = Sched(DayOfWeek.Wednesday);
        svc.Check();
        Assert.Equal(0, count);
    }
}
