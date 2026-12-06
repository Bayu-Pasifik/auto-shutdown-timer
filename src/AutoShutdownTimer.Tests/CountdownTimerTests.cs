using AutoShutdownTimer.Core.Power;
using AutoShutdownTimer.Core.Timing;

namespace AutoShutdownTimer.Tests;

public class CountdownTimerTests
{
    private readonly FakeClock _clock = new();
    private CountdownTimer Make(int warn = 60) => new(_clock, warn);

    [Fact]
    public void Start_SetsRunningAndRemaining()
    {
        var t = Make();
        t.Start(TimeSpan.FromMinutes(30), PowerAction.Shutdown);
        Assert.Equal(TimerState.Running, t.State);
        Assert.Equal(TimeSpan.FromMinutes(30), t.Remaining);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(59)]
    [InlineData(86401)]
    public void Start_RejectsOutOfRange(int seconds) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Make().Start(TimeSpan.FromSeconds(seconds), PowerAction.Shutdown));

    [Fact]
    public void Tick_EntersWarning_AtWarningThreshold()
    {
        var t = Make(60);
        t.Start(TimeSpan.FromMinutes(5), PowerAction.Shutdown);
        _clock.Advance(TimeSpan.FromMinutes(3));
        t.Tick();
        Assert.Equal(TimerState.Running, t.State);
        _clock.Advance(TimeSpan.FromSeconds(61));
        t.Tick();
        Assert.Equal(TimerState.Warning, t.State);
    }

    [Fact]
    public void Tick_RaisesElapsedOnce_WhenTimeIsUp()
    {
        var t = Make();
        var fired = new List<PowerAction>();
        t.Elapsed += (_, a) => fired.Add(a);
        t.Start(TimeSpan.FromMinutes(1), PowerAction.Restart);
        _clock.Advance(TimeSpan.FromMinutes(1));
        t.Tick(); t.Tick();
        Assert.Equal([PowerAction.Restart], fired);
        Assert.Equal(TimerState.Executing, t.State);
    }

    [Fact]
    public void PauseResume_PreservesRemaining()
    {
        var t = Make();
        t.Start(TimeSpan.FromMinutes(10), PowerAction.Shutdown);
        _clock.Advance(TimeSpan.FromMinutes(4));
        t.Pause();
        _clock.Advance(TimeSpan.FromHours(2));
        Assert.Equal(TimeSpan.FromMinutes(6), t.Remaining);
        t.Resume();
        Assert.Equal(TimeSpan.FromMinutes(6), t.Remaining);
        Assert.Equal(TimerState.Running, t.State);
    }

    [Fact]
    public void Cancel_WorksInWarning_ButNotWhenExecuting()
    {
        var t = Make();
        t.BeginWarning(PowerAction.Shutdown);
        Assert.True(t.Cancel());
        Assert.Equal(TimerState.Idle, t.State);

        t.Start(TimeSpan.FromMinutes(1), PowerAction.Shutdown);
        _clock.Advance(TimeSpan.FromMinutes(1));
        t.Tick();
        Assert.False(t.Cancel());
    }

    [Fact]
    public void Postpone_ResetsRemainingToExtra()
    {
        var t = Make();
        t.BeginWarning(PowerAction.Shutdown);
        Assert.True(t.Postpone(TimeSpan.FromMinutes(15)));
        Assert.Equal(TimerState.Running, t.State);
        Assert.Equal(TimeSpan.FromMinutes(15), t.Remaining);
    }

    [Fact]
    public void NotifyResumed_OverdueGetsShortGraceInsteadOfInstantAction()
    {
        var t = Make();
        var fired = false;
        t.Elapsed += (_, _) => fired = true;
        t.Start(TimeSpan.FromMinutes(10), PowerAction.Shutdown);
        _clock.Advance(TimeSpan.FromHours(3)); // komputer tidur
        t.NotifyResumed();
        t.Tick();
        Assert.False(fired);
        Assert.Equal(TimerState.Warning, t.State);
        _clock.Advance(CountdownTimer.ResumeGrace);
        t.Tick();
        Assert.True(fired);
    }

    [Fact]
    public void Remaining_IsAbsolute_WhenClockJumpsForward()
    {
        var t = Make();
        t.Start(TimeSpan.FromHours(1), PowerAction.Shutdown);
        _clock.Advance(TimeSpan.FromMinutes(59));
        Assert.Equal(TimeSpan.FromMinutes(1), t.Remaining);
    }

    [Fact]
    public void Restore_ContinuesFromAbsoluteEnd()
    {
        var t = Make();
        t.Restore(_clock.UtcNow.AddMinutes(20), PowerAction.Hibernate);
        Assert.Equal(TimerState.Running, t.State);
        Assert.Equal(PowerAction.Hibernate, t.Action);
        Assert.Equal(TimeSpan.FromMinutes(20), t.Remaining);
    }
}
