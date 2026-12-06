using System.Text.Json;
using AutoShutdownTimer.Core.Text;
using AutoShutdownTimer.Core.Settings;
using AutoShutdownTimer.Core.Timing;

namespace AutoShutdownTimer.Core.AutoSave;

/// <summary>Menjalankan semua saver yang dipilih dengan batas waktu per aplikasi dan total, lalu menulis laporan.</summary>
public sealed class AutoSaveCoordinator
{
    public static readonly TimeSpan DefaultTotalTimeout = TimeSpan.FromSeconds(60);

    private readonly IReadOnlyList<IAppSaver> _savers;
    private readonly IClock _clock;

    public AutoSaveCoordinator(IEnumerable<IAppSaver> savers, IClock clock)
    {
        _savers = [.. savers];
        _clock = clock;
    }

    public async Task<SaveReport> RunAsync(AutoSaveSettings settings, TimeSpan? totalTimeout = null,
        IProgress<string>? progress = null, CancellationToken ct = default, IEnumerable<IAppSaver>? extraSavers = null)
    {
        var report = new SaveReport { StartedAt = _clock.UtcNow };
        var folders = new FolderService(settings.Folder, _clock);
        var ctx = new SaveContext(folders);
        var enabled = _savers
            .Where(s => s.Keys.Any(k => settings.Apps.Contains(k, StringComparer.OrdinalIgnoreCase)))
            .ToList();
        if (extraSavers is not null) enabled.AddRange(extraSavers); // editor kustom: sudah disaring oleh pemanggil

        using var total = CancellationTokenSource.CreateLinkedTokenSource(ct);
        total.CancelAfter(totalTimeout ?? DefaultTotalTimeout);
        var perApp = TimeSpan.FromSeconds(Math.Clamp(settings.TimeoutPerAppSec, 1, 120));

        for (int i = 0; i < enabled.Count; i++)
        {
            var saver = enabled[i];
            progress?.Report(T.Get("save.progress", saver.Name, i + 1, enabled.Count));
            if (total.IsCancellationRequested)
            {
                report.Items.Add(new SaveItem(saver.Name, T.Get("save.all"), SaveOutcome.Failed, Message: T.Get("save.err.timeouttotal")));
                continue;
            }
            report.Items.AddRange(await RunOneAsync(saver, ctx, perApp, total.Token));
        }

        if (folders.SessionCreated || report.Items.Count > 0)
        {
            try { Persist(report, folders); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                report.Items.Add(new SaveItem("Laporan", "report.txt", SaveOutcome.Unsupported, Message: T.Get("save.err.report", ex.Message)));
            }
        }
        return report;
    }

    private static async Task<IReadOnlyList<SaveItem>> RunOneAsync(IAppSaver saver, SaveContext ctx, TimeSpan perApp, CancellationToken total)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(total);
        cts.CancelAfter(perApp);
        Task<IReadOnlyList<SaveItem>> task;
        try { task = Task.Run(() => saver.SaveAsync(ctx, cts.Token), CancellationToken.None); }
        catch (Exception ex) { return [Fail(saver, ex.Message)]; }

        var done = await Task.WhenAny(task, Task.Delay(perApp + TimeSpan.FromSeconds(2), CancellationToken.None));
        if (done != task)
        {
            cts.Cancel();
            return [Fail(saver, T.Get("save.err.noresponse"))];
        }
        try { return await task; }
        catch (OperationCanceledException) { return [Fail(saver, T.Get("save.err.timeout"))]; }
        catch (Exception ex) { return [Fail(saver, ex.Message)]; }
    }

    private static SaveItem Fail(IAppSaver s, string msg) => new(s.Name, T.Get("save.all"), SaveOutcome.Failed, Message: msg);

    private static void Persist(SaveReport report, FolderService folders)
    {
        report.Folder = folders.Session;
        report.UsedFallbackFolder = folders.UsedFallback;
        var json = JsonSerializer.Serialize(report, new JsonSerializerOptions
        {
            WriteIndented = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
        });
        File.WriteAllText(Path.Combine(folders.Session, "report.json"), json);
        File.WriteAllText(Path.Combine(folders.Session, "report.txt"), report.ToText(), new System.Text.UTF8Encoding(true));
    }
}
