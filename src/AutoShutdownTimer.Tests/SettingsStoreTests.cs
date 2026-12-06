using AutoShutdownTimer.Core.Power;
using AutoShutdownTimer.Core.Settings;
using AutoShutdownTimer.Core.Timing;

namespace AutoShutdownTimer.Tests;

public class SettingsStoreTests
{
    [Fact]
    public void Load_ReturnsDefaults_WhenMissing()
    {
        using var d = new TempDir();
        var s = new SettingsStore(Path.Combine(d.Path, "settings.json")).Load();
        Assert.Equal(60, s.WarningSeconds);
        Assert.Equal(@"D:\AutoSave", s.AutoSave.Folder);
    }

    [Fact]
    public void SaveLoad_RoundTrips()
    {
        using var d = new TempDir();
        var store = new SettingsStore(Path.Combine(d.Path, "sub", "settings.json"));
        var s = new AppSettings { DefaultAction = PowerAction.Hibernate, Theme = "light" };
        s.Schedule.Enabled = true;
        s.Schedule.Time = new TimeOnly(22, 15);
        s.Schedule.Days = [DayOfWeek.Friday];
        store.Save(s);
        store.Save(s); // timpa file yang sudah ada
        var back = store.Load();
        Assert.Equal(PowerAction.Hibernate, back.DefaultAction);
        Assert.Equal(new TimeOnly(22, 15), back.Schedule.Time);
        Assert.Equal([DayOfWeek.Friday], back.Schedule.Days);
        Assert.False(File.Exists(store.Path + ".tmp"));
    }

    [Fact]
    public void Load_CorruptFile_IsMovedToBak_AndDefaultsReturned()
    {
        using var d = new TempDir();
        var path = Path.Combine(d.Path, "settings.json");
        File.WriteAllText(path, "{ bukan json");
        var store = new SettingsStore(path);
        var s = store.Load();
        Assert.True(store.RecoveredFromCorruption);
        Assert.Equal(60, s.WarningSeconds);
        Assert.True(File.Exists(path + ".bak"));
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void Load_ClampsInvalidValues()
    {
        using var d = new TempDir();
        var path = Path.Combine(d.Path, "settings.json");
        File.WriteAllText(path, """{ "warningSeconds": 99999, "idle": { "minutes": -4 }, "presetsMinutes": [] }""");
        var s = new SettingsStore(path).Load();
        Assert.Equal(600, s.WarningSeconds);
        Assert.Equal(1, s.Idle.Minutes);
        Assert.NotEmpty(s.PresetsMinutes);
    }
}

public class TimerPersistenceTests
{
    private readonly FakeClock _clock = new();

    private (CountdownTimer timer, TimerPersistence p, SettingsStore store, TempDir dir) Make(AppSettings? s = null)
    {
        var dir = new TempDir();
        var store = new SettingsStore(Path.Combine(dir.Path, "settings.json"));
        s ??= new AppSettings();
        var timer = new CountdownTimer(_clock);
        return (timer, new TimerPersistence(timer, store, s, _clock), store, dir);
    }

    [Fact]
    public void RunningTimer_IsSaved_AndRestoredByNewInstance()
    {
        var (timer, _, store, dir) = Make();
        using (dir)
        {
            timer.Start(TimeSpan.FromMinutes(45), PowerAction.Restart);
            var saved = store.Load();
            Assert.NotNull(saved.ActiveTimer);

            var timer2 = new CountdownTimer(_clock);
            var p2 = new TimerPersistence(timer2, store, saved, _clock);
            Assert.Equal(RestoreOutcome.Resumed, p2.Restore());
            Assert.Equal(PowerAction.Restart, timer2.Action);
            Assert.Equal(TimeSpan.FromMinutes(45), timer2.Remaining);
        }
    }

    [Fact]
    public void Cancel_ClearsSavedTimer()
    {
        var (timer, _, store, dir) = Make();
        using (dir)
        {
            timer.Start(TimeSpan.FromMinutes(5), PowerAction.Shutdown);
            timer.Cancel();
            Assert.Null(store.Load().ActiveTimer);
        }
    }

    [Fact]
    public void LongExpiredTimer_IsStale_NotExecuted()
    {
        var settings = new AppSettings
        {
            ActiveTimer = new ActiveTimerRecord { EndsAtUtc = _clock.UtcNow.AddHours(-2), Action = PowerAction.Shutdown },
        };
        var (timer, p, _, dir) = Make(settings);
        using (dir)
        {
            Assert.Equal(RestoreOutcome.Stale, p.Restore());
            Assert.Equal(TimerState.Idle, timer.State);
            Assert.NotNull(p.Pending);
        }
    }

    [Fact]
    public void RecentlyExpiredTimer_GetsGraceWarning()
    {
        var settings = new AppSettings
        {
            ActiveTimer = new ActiveTimerRecord { EndsAtUtc = _clock.UtcNow.AddMinutes(-3), Action = PowerAction.Shutdown },
        };
        var (timer, p, _, dir) = Make(settings);
        using (dir)
        {
            Assert.Equal(RestoreOutcome.Resumed, p.Restore());
            Assert.Equal(TimerState.Warning, timer.State);
        }
    }

    [Fact]
    public void NoSavedTimer_ReturnsNone()
    {
        var (_, p, _, dir) = Make();
        using (dir) Assert.Equal(RestoreOutcome.None, p.Restore());
    }
}
