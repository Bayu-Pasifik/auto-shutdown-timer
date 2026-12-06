namespace AutoShutdownTimer.Core.Timing;

/// <summary>Sumber waktu yang bisa diganti di test.</summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
    DateTime LocalNow => UtcNow.ToLocalTime().DateTime;
}

public sealed class SystemClock : IClock
{
    public static readonly SystemClock Instance = new();
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
