using AutoShutdownTimer.Core.Settings;

namespace AutoShutdownTimer.Tests;

public class HistoryLogTests
{
    [Fact]
    public void AddAndRead_NewestFirst()
    {
        using var d = new TempDir();
        var log = new HistoryLog(Path.Combine(d.Path, "h.jsonl"), new FakeClock());
        log.Add(HistoryKind.Start, "satu");
        log.Add(HistoryKind.Cancel, "dua");
        var r = log.ReadLast(10);
        Assert.Equal(["dua", "satu"], r.Select(e => e.Message));
        Assert.Equal(HistoryKind.Cancel, r[0].Kind);
    }

    [Fact]
    public void ReadLast_LimitsCount_AndMissingFileIsEmpty()
    {
        using var d = new TempDir();
        var log = new HistoryLog(Path.Combine(d.Path, "h.jsonl"));
        Assert.Empty(log.ReadLast(5));
        for (int i = 0; i < 12; i++) log.Add(HistoryKind.Start, "m" + i);
        Assert.Equal(5, log.ReadLast(5).Count);
        Assert.Equal("m11", log.ReadLast(1)[0].Message);
    }

    [Fact]
    public void Trims_WhenTooLong()
    {
        using var d = new TempDir();
        var path = Path.Combine(d.Path, "h.jsonl");
        var log = new HistoryLog(path);
        for (int i = 0; i < 350; i++) log.Add(HistoryKind.Start, "m" + i);
        var lines = File.ReadAllLines(path).Length;
        Assert.InRange(lines, 100, 300);
        Assert.Equal("m349", log.ReadLast(1)[0].Message);
    }

    [Fact]
    public void CorruptLines_AreSkipped_AndClearWorks()
    {
        using var d = new TempDir();
        var path = Path.Combine(d.Path, "h.jsonl");
        var log = new HistoryLog(path);
        log.Add(HistoryKind.Start, "ok");
        File.AppendAllText(path, "bukan json\n");
        Assert.Single(log.ReadLast(10));
        log.Clear();
        Assert.Empty(log.ReadLast(10));
        log.Add(HistoryKind.Start, "lagi");
        Assert.Single(log.ReadLast(10));
    }
}
