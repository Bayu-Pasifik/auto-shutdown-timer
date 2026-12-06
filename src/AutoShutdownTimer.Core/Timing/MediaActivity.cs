using NAudio.CoreAudioApi;

namespace AutoShutdownTimer.Core.Timing;

public interface IAudioLevelSource
{
    /// <summary>Puncak level audio keluaran saat ini (0..1).</summary>
    float GetPeak();
}

/// <summary>Level audio di perangkat keluaran default (WASAPI).</summary>
public sealed class WasapiAudioLevelSource : IAudioLevelSource, IDisposable
{
    private readonly MMDeviceEnumerator _enumerator = new();

    public float GetPeak()
    {
        try
        {
            using var device = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            return device.AudioMeterInformation.MasterPeakValue;
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            return 0f; // tidak ada perangkat keluaran
        }
    }

    public void Dispose() => _enumerator.Dispose();
}

/// <summary>
/// Menganggap "media sedang diputar" bila ada suara dalam <see cref="Window"/> terakhir.
/// Level audio berfluktuasi (jeda singkat antar suara), jadi dibutuhkan jendela waktu, bukan satu sampel.
/// </summary>
public sealed class MediaActivityTracker
{
    public static readonly TimeSpan DefaultWindow = TimeSpan.FromSeconds(20);
    public const float AudibleThreshold = 0.002f;

    private readonly IClock _clock;
    private readonly IAudioLevelSource _source;
    private DateTimeOffset? _lastAudible;

    public MediaActivityTracker(IClock clock, IAudioLevelSource source)
    {
        _clock = clock;
        _source = source;
    }

    public TimeSpan Window { get; set; } = DefaultWindow;

    /// <summary>Panggil sekitar tiap detik.</summary>
    public void Sample()
    {
        if (_source.GetPeak() > AudibleThreshold) _lastAudible = _clock.UtcNow;
    }

    public bool IsMediaPlaying => _lastAudible is { } t && _clock.UtcNow - t <= Window;
}
