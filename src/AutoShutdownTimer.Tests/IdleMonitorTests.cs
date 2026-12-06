using AutoShutdownTimer.Core.Timing;

namespace AutoShutdownTimer.Tests;

public class IdleMonitorTests
{
    private readonly FakeIdle _idle = new();

    private IdleMonitor Make(out List<int> hits)
    {
        var m = new IdleMonitor(_idle) { Enabled = true, Threshold = TimeSpan.FromMinutes(30) };
        var h = new List<int>();
        m.ThresholdReached += (_, _) => h.Add(1);
        hits = h;
        return m;
    }

    [Fact]
    public void FiresOnce_AfterThreshold_UntilActivity()
    {
        var m = Make(out var hits);
        _idle.Idle = TimeSpan.FromMinutes(31);
        m.Check(); m.Check();
        Assert.Single(hits);
        _idle.Idle = TimeSpan.FromSeconds(1); // aktivitas
        m.Check();
        _idle.Idle = TimeSpan.FromMinutes(31);
        m.Check();
        Assert.Equal(2, hits.Count);
    }

    [Fact]
    public void DoesNotFire_BelowThreshold_OrWhenDisabled()
    {
        var m = Make(out var hits);
        _idle.Idle = TimeSpan.FromMinutes(29);
        m.Check();
        m.Enabled = false;
        _idle.Idle = TimeSpan.FromHours(2);
        m.Check();
        Assert.Empty(hits);
    }

    [Fact]
    public void SuppressWhen_BlocksFiringWhileMediaPlays_ThenFiresWhenStopped()
    {
        var m = Make(out var hits);
        var playing = true;
        m.SuppressWhen = () => playing;
        _idle.Idle = TimeSpan.FromHours(1);
        m.Check();
        Assert.Empty(hits);
        playing = false;
        m.Check();
        Assert.Single(hits);
    }
}
