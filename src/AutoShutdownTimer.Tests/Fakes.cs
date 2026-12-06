using AutoShutdownTimer.Core.Power;
using AutoShutdownTimer.Core.Timing;

namespace AutoShutdownTimer.Tests;

public sealed class FakeClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
    public DateTime? Local { get; set; }
    public DateTime LocalNow => Local ?? UtcNow.DateTime;
    public void Advance(TimeSpan t) { UtcNow += t; if (Local is { } l) Local = l + t; }
}

public sealed class FakeIdle : IIdleProvider
{
    public TimeSpan Idle { get; set; }
    public TimeSpan GetIdleTime() => Idle;
}

public sealed class FakePower : IPowerActionService
{
    public List<(PowerAction, bool)> Calls { get; } = [];
    public bool Result { get; set; } = true;
    public bool Execute(PowerAction action, bool force) { Calls.Add((action, force)); return Result; }
}

public sealed class TempDir : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ast-" + Guid.NewGuid().ToString("N"));
    public TempDir() => Directory.CreateDirectory(Path);
    public void Dispose() { try { Directory.Delete(Path, true); } catch (IOException) { } }
}
