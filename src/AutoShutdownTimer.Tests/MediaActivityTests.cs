using AutoShutdownTimer.Core.Timing;

namespace AutoShutdownTimer.Tests;

public class MediaActivityTests
{
    private sealed class FakeAudio : IAudioLevelSource { public float Peak; public float GetPeak() => Peak; }

    [Fact]
    public void Silent_IsNotPlaying()
    {
        var t = new MediaActivityTracker(new FakeClock(), new FakeAudio());
        t.Sample();
        Assert.False(t.IsMediaPlaying);
    }

    [Fact]
    public void Sound_IsPlaying_AndSurvivesShortGaps_ThenExpires()
    {
        var clock = new FakeClock();
        var audio = new FakeAudio { Peak = 0.2f };
        var t = new MediaActivityTracker(clock, audio);
        t.Sample();
        Assert.True(t.IsMediaPlaying);

        audio.Peak = 0f; // jeda
        clock.Advance(TimeSpan.FromSeconds(10)); t.Sample();
        Assert.True(t.IsMediaPlaying);

        clock.Advance(TimeSpan.FromSeconds(15)); t.Sample();
        Assert.False(t.IsMediaPlaying);
    }

    [Fact]
    public void VeryQuietNoise_BelowThreshold_IsIgnored()
    {
        var t = new MediaActivityTracker(new FakeClock(), new FakeAudio { Peak = 0.0005f });
        t.Sample();
        Assert.False(t.IsMediaPlaying);
    }

    [Fact]
    public void IdleMonitor_IsSuppressed_WhileMediaPlays()
    {
        var clock = new FakeClock();
        var audio = new FakeAudio { Peak = 0.3f };
        var media = new MediaActivityTracker(clock, audio);
        var idle = new FakeIdle { Idle = TimeSpan.FromHours(1) };
        var mon = new IdleMonitor(idle) { Enabled = true, Threshold = TimeSpan.FromMinutes(30), SuppressWhen = () => media.IsMediaPlaying };
        var hits = 0;
        mon.ThresholdReached += (_, _) => hits++;

        media.Sample(); mon.Check();
        Assert.Equal(0, hits);

        audio.Peak = 0; clock.Advance(TimeSpan.FromSeconds(30)); media.Sample(); mon.Check();
        Assert.Equal(1, hits);
    }
}
