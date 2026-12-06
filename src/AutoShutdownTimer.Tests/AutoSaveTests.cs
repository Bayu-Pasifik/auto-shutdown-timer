using AutoShutdownTimer.Core.AutoSave;
using AutoShutdownTimer.Core.Settings;

namespace AutoShutdownTimer.Tests;

public class FolderServiceTests
{
    private readonly FakeClock _clock = new() { Local = new DateTime(2026, 12, 6, 23, 30, 12) };

    [Fact]
    public void NewFilePath_UsesSessionAppFolder_AndTimestamp()
    {
        using var d = new TempDir();
        var f = new FolderService(d.Path, _clock);
        var p = f.NewFilePath("Word", "Dokumen1", ".docx");
        Assert.Equal(Path.Combine(d.Path, "2026-12-06_2330", "Word", "Dokumen1_233012.docx"), p);
        Assert.True(Directory.Exists(Path.GetDirectoryName(p)));
    }

    [Fact]
    public void NewFilePath_NeverOverwrites_ExistingFile()
    {
        using var d = new TempDir();
        var f = new FolderService(d.Path, _clock);
        var first = f.NewFilePath("Notepad", "Untitled", "txt");
        File.WriteAllText(first, "x");
        var second = f.NewFilePath("Notepad", "Untitled", "txt");
        Assert.NotEqual(first, second);
        Assert.EndsWith("-2.txt", second);
    }

    [Theory]
    [InlineData("a:b*c?.txt", "a_b_c_.txt")]
    [InlineData("   ", "Untitled")]
    [InlineData("...", "Untitled")]
    public void Sanitize_RemovesInvalidChars(string input, string expected) =>
        Assert.Equal(expected, FolderService.Sanitize(input));

    [Fact]
    public void Sanitize_TruncatesLongNames() =>
        Assert.True(FolderService.Sanitize(new string('x', 300)).Length <= 60);

    [Fact]
    public void UnusableRoot_FallsBack()
    {
        using var d = new TempDir();
        var blocker = Path.Combine(d.Path, "file.txt");
        File.WriteAllText(blocker, "x");
        // Folder di dalam sebuah FILE tidak mungkin dibuat.
        var f = new FolderService(Path.Combine(blocker, "AutoSave"), _clock, Path.Combine(d.Path, "fallback"));
        var p = f.NewFilePath("Word", "Doc", ".docx");
        Assert.True(f.UsedFallback);
        Assert.StartsWith(Path.Combine(d.Path, "fallback"), p);
    }

    [Fact]
    public void MissingDrive_FallsBack_WithoutThrowing()
    {
        using var d = new TempDir();
        var free = DriveInfo.GetDrives().Select(x => x.Name[0]).ToHashSet();
        var letter = "ZYXWVUTSRQ".First(c => !free.Contains(c));
        var f = new FolderService($@"{letter}:\AutoSave", _clock, Path.Combine(d.Path, "fb"));
        Assert.StartsWith(Path.Combine(d.Path, "fb"), f.Root);
        Assert.True(f.UsedFallback);
    }
}

public class HotExitTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData("{ \"editor.fontSize\": 14 }", true)]
    [InlineData("{ \"files.hotExit\": \"onExit\" }", true)]
    [InlineData("{ // komentar\n \"files.hotExit\" : \"off\" }", false)]
    public void VsCode(string? json, bool expected) => Assert.Equal(expected, HotExit.VsCodeEnabled(json));

    [Theory]
    [InlineData(null, true)]
    [InlineData("<Backup isSnapshotMode=\"yes\" />", true)]
    [InlineData("<Backup isSnapshotMode=\"no\" />", false)]
    public void NotepadPlusPlus(string? xml, bool expected) => Assert.Equal(expected, HotExit.NotepadPlusPlusEnabled(xml));
}

[Collection("Localization")]
public class SaveReportTests
{
    [Fact]
    public void Summary_AndText_DescribeOutcomes()
    {
        var r = new SaveReport
        {
            StartedAt = DateTimeOffset.UtcNow,
            Folder = @"D:\AutoSave\x",
            Items =
            [
                new("Word", "Dokumen1", SaveOutcome.SavedNew, @"D:\AutoSave\x\Word\Dokumen1.docx"),
                new("Excel", "Book1", SaveOutcome.Failed, Message: "sibuk"),
            ],
        };
        Assert.True(r.HasFailures);
        Assert.Equal("1 disimpan, 1 gagal.", r.Summary);
        var text = r.ToText();
        Assert.Contains("[DISIMPAN (BARU)] Word: Dokumen1", text);
        Assert.Contains("[GAGAL] Excel: Book1 (sibuk)", text);
        Assert.Equal("Tidak ada pekerjaan yang perlu disimpan.", new SaveReport().Summary);
    }
}

public class AutoSaveCoordinatorTests
{
    private sealed class FakeSaver(string name, string key, Func<SaveContext, CancellationToken, Task<IReadOnlyList<SaveItem>>> run) : IAppSaver
    {
        public string Name => name;
        public IReadOnlyList<string> Keys { get; } = [key];
        public int Calls;
        public Task<IReadOnlyList<SaveItem>> SaveAsync(SaveContext c, CancellationToken ct) { Calls++; return run(c, ct); }
    }

    private static Task<IReadOnlyList<SaveItem>> Done(params SaveItem[] items) => Task.FromResult<IReadOnlyList<SaveItem>>(items);

    private readonly FakeClock _clock = new() { Local = new DateTime(2026, 12, 6, 23, 30, 0) };

    private static AutoSaveSettings Cfg(string folder, params string[] apps) =>
        new() { Folder = folder, Apps = [.. apps], TimeoutPerAppSec = 1 };

    [Fact]
    public async Task RunsOnlySelectedApps_AndWritesReportFiles()
    {
        using var d = new TempDir();
        var word = new FakeSaver("Word", "winword", (_, _) => Done(new SaveItem("Word", "Doc1", SaveOutcome.SavedNew, "p")));
        var xl = new FakeSaver("Excel", "excel", (_, _) => Done());
        var c = new AutoSaveCoordinator([word, xl], _clock);
        var r = await c.RunAsync(Cfg(d.Path, "winword"));
        Assert.Equal(1, word.Calls);
        Assert.Equal(0, xl.Calls);
        Assert.False(r.HasFailures);
        Assert.True(File.Exists(Path.Combine(d.Path, "2026-12-06_2330", "report.txt")));
        Assert.True(File.Exists(Path.Combine(d.Path, "2026-12-06_2330", "report.json")));
    }

    [Fact]
    public async Task NothingToSave_CreatesNoFolders()
    {
        using var d = new TempDir();
        var root = Path.Combine(d.Path, "AutoSave");
        var c = new AutoSaveCoordinator([new FakeSaver("Word", "winword", (_, _) => Done())], _clock);
        var r = await c.RunAsync(Cfg(root, "winword"));
        Assert.Empty(r.Items);
        Assert.False(Directory.Exists(root));
    }

    [Fact]
    public async Task HangingSaver_TimesOut_AsFailure_AndOthersStillRun()
    {
        using var d = new TempDir();
        var hang = new FakeSaver("Notepad", "notepad", async (_, _) => { await Task.Delay(TimeSpan.FromSeconds(30)); return []; });
        var ok = new FakeSaver("Word", "winword", (_, _) => Done(new SaveItem("Word", "D", SaveOutcome.SavedInPlace)));
        var c = new AutoSaveCoordinator([hang, ok], _clock);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var r = await c.RunAsync(Cfg(d.Path, "notepad", "winword"));
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(8));
        Assert.True(r.HasFailures);
        Assert.Contains(r.Items, i => i.App == "Notepad" && i.Outcome == SaveOutcome.Failed);
        Assert.Contains(r.Items, i => i.App == "Word" && i.Outcome == SaveOutcome.SavedInPlace);
    }

    [Fact]
    public async Task ThrowingSaver_IsReportedAsFailure()
    {
        using var d = new TempDir();
        var bad = new FakeSaver("Excel", "excel", (_, _) => throw new InvalidOperationException("boom"));
        var r = await new AutoSaveCoordinator([bad], _clock).RunAsync(Cfg(d.Path, "excel"));
        Assert.Single(r.Items);
        Assert.Equal(SaveOutcome.Failed, r.Items[0].Outcome);
        Assert.Contains("boom", r.Items[0].Message);
    }

    [Fact]
    public async Task TotalTimeout_MarksRemainingSaversAsFailed()
    {
        using var d = new TempDir();
        var slow = new FakeSaver("A", "a", async (_, ct) => { await Task.Delay(TimeSpan.FromSeconds(30), ct); return []; });
        var next = new FakeSaver("B", "b", (_, _) => Done());
        var cfg = Cfg(d.Path, "a", "b"); cfg.TimeoutPerAppSec = 60;
        var r = await new AutoSaveCoordinator([slow, next], _clock).RunAsync(cfg, totalTimeout: TimeSpan.FromMilliseconds(300));
        Assert.True(r.HasFailures);
        Assert.Equal(0, next.Calls);
        Assert.Contains(r.Items, i => i.App == "B" && i.Outcome == SaveOutcome.Failed);
    }

    [Fact]
    public async Task Saver_CanCreateNewFiles_ThroughContext()
    {
        using var d = new TempDir();
        string? made = null;
        var s = new FakeSaver("Notepad", "notepad", (ctx, _) =>
        {
            made = ctx.Folders.NewFilePath("Notepad", "Untitled", ".txt");
            File.WriteAllText(made, "isi");
            return Done(new SaveItem("Notepad", "Untitled", SaveOutcome.SavedNew, made));
        });
        var r = await new AutoSaveCoordinator([s], _clock).RunAsync(Cfg(d.Path, "notepad"));
        Assert.True(File.Exists(made));
        Assert.StartsWith(d.Path, r.Folder);
    }
}

public class AutoSavePolicyTests
{
    private static SaveReport With(SaveOutcome o) => new() { Items = [new("X", "y", o)] };

    [Theory]
    [InlineData(SaveOutcome.SavedNew, SaveFailurePolicy.CancelShutdown, true)]
    [InlineData(SaveOutcome.SavedInPlace, SaveFailurePolicy.CancelShutdown, true)]
    [InlineData(SaveOutcome.Protected, SaveFailurePolicy.CancelShutdown, true)]
    [InlineData(SaveOutcome.Unsupported, SaveFailurePolicy.CancelShutdown, true)]
    [InlineData(SaveOutcome.Failed, SaveFailurePolicy.CancelShutdown, false)]
    [InlineData(SaveOutcome.Failed, SaveFailurePolicy.Continue, true)]
    public void ShouldProceed_FollowsFailurePolicy(SaveOutcome o, SaveFailurePolicy p, bool expected) =>
        Assert.Equal(expected, AutoSavePolicy.ShouldProceed(With(o), p));

    [Fact]
    public void EmptyReport_Proceeds() =>
        Assert.True(AutoSavePolicy.ShouldProceed(new SaveReport(), SaveFailurePolicy.CancelShutdown));
}
