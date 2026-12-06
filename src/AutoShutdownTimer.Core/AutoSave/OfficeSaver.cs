using System.Runtime.InteropServices;

namespace AutoShutdownTimer.Core.AutoSave;

public enum OfficeKind { Word, Excel, PowerPoint }

/// <summary>
/// Word/Excel/PowerPoint lewat COM (late binding). Hanya terhubung ke instance yang SUDAH berjalan;
/// tidak pernah meluncurkan Office. Dokumen bernama → <c>Save()</c>, dokumen baru → <c>SaveAs</c> ke folder AutoSave.
/// </summary>
public sealed class OfficeSaver : IAppSaver
{
    private readonly OfficeKind _kind;

    public OfficeSaver(OfficeKind kind) => _kind = kind;

    public string Name => _kind switch { OfficeKind.Word => "Word", OfficeKind.Excel => "Excel", _ => "PowerPoint" };

    public IReadOnlyList<string> Keys => _kind switch
    {
        OfficeKind.Word => ["winword"],
        OfficeKind.Excel => ["excel"],
        _ => ["powerpnt"],
    };

    private string ProgId => _kind switch { OfficeKind.Word => "Word.Application", OfficeKind.Excel => "Excel.Application", _ => "PowerPoint.Application" };
    private string Extension => _kind switch { OfficeKind.Word => ".docx", OfficeKind.Excel => ".xlsx", _ => ".pptx" };

    public Task<IReadOnlyList<SaveItem>> SaveAsync(SaveContext context, CancellationToken ct)
    {
        var tcs = new TaskCompletionSource<IReadOnlyList<SaveItem>>();
        // COM butuh apartment STA.
        var t = new Thread(() =>
        {
            try { tcs.SetResult(SaveCore(context, ct)); }
            catch (OperationCanceledException) { tcs.SetCanceled(); }
            catch (Exception ex) { tcs.SetException(ex); }
        }) { IsBackground = true, Name = "Office-" + Name };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        return tcs.Task;
    }

    private IReadOnlyList<SaveItem> SaveCore(SaveContext ctx, CancellationToken ct)
    {
        var items = new List<SaveItem>();
        var raw = ComRunning.TryGet(ProgId);
        if (raw is null) return items; // tidak berjalan
        try
        {
            dynamic app = raw;
            switch (_kind)
            {
                case OfficeKind.Word:
                    foreach (dynamic doc in app.Documents)
                    {
                        ct.ThrowIfCancellationRequested();
                        Add(items, Handle(ctx, () => !Convert.ToBoolean(doc.Saved), () => (string)doc.Name, () => (string)doc.Path,
                            () => doc.Save(), p => doc.SaveAs2(p), () => Convert.ToBoolean(doc.ReadOnly)));
                    }
                    break;
                case OfficeKind.Excel:
                    foreach (dynamic wb in app.Workbooks)
                    {
                        ct.ThrowIfCancellationRequested();
                        Add(items, Handle(ctx, () => !Convert.ToBoolean(wb.Saved), () => (string)wb.Name, () => (string)wb.Path,
                            () => wb.Save(), p => wb.SaveAs(p, 51), () => Convert.ToBoolean(wb.ReadOnly)));
                    }
                    break;
                default:
                    foreach (dynamic pr in app.Presentations)
                    {
                        ct.ThrowIfCancellationRequested();
                        // Saved dan ReadOnly bertipe MsoTriState: msoTrue = -1, msoFalse = 0.
                        Add(items, Handle(ctx, () => Convert.ToInt32(pr.Saved) == 0, () => (string)pr.Name, () => (string)pr.Path,
                            () => pr.Save(), p => pr.SaveAs(p), () => Convert.ToInt32(pr.ReadOnly) != 0));
                    }
                    break;
            }
        }
        catch (COMException ex)
        {
            items.Add(new SaveItem(Name, "(semua dokumen)", SaveOutcome.Failed, Message: $"{Name} sibuk atau menolak ({ex.Message.Trim()})"));
        }
        finally { Marshal.ReleaseComObject(raw); }
        return items;
    }

    private static void Add(List<SaveItem> list, SaveItem? item)
    {
        if (item is not null) list.Add(item);
    }

    /// <summary>Mengembalikan null bila dokumen sudah tersimpan.</summary>
    private SaveItem? Handle(SaveContext ctx, Func<bool> isDirty, Func<string> name, Func<string> path,
        Action save, Action<string> saveAs, Func<bool> readOnly)
    {
        string title;
        try
        {
            if (!isDirty()) return null;
            title = name();
        }
        catch (COMException ex)
        {
            return new SaveItem(Name, "(dokumen)", SaveOutcome.Failed, Message: ex.Message.Trim());
        }

        try
        {
            var dir = path();
            if (string.IsNullOrEmpty(dir))
            {
                // Dokumen baru → folder AutoSave.
                var target = ctx.Folders.NewFilePath(Name, Path.GetFileNameWithoutExtension(title), Extension);
                saveAs(target);
                return new SaveItem(Name, title, SaveOutcome.SavedNew, target);
            }
            if (readOnly())
                return new SaveItem(Name, title, SaveOutcome.Failed, Message: "dokumen hanya-baca, perubahan tidak bisa disimpan di tempat asal");
            save();
            return new SaveItem(Name, title, SaveOutcome.SavedInPlace, Path.Combine(dir, title));
        }
        catch (COMException ex)
        {
            return new SaveItem(Name, title, SaveOutcome.Failed, Message: ex.Message.Trim());
        }
    }
}

internal static class ComRunning
{
    [DllImport("ole32.dll")]
    private static extern int CLSIDFromProgID([MarshalAs(UnmanagedType.LPWStr)] string progId, out Guid clsid);

    [DllImport("oleaut32.dll")]
    private static extern int GetActiveObject(ref Guid clsid, IntPtr reserved, [MarshalAs(UnmanagedType.IUnknown)] out object? unk);

    /// <summary>Objek COM dari instance yang sedang berjalan, atau null bila tidak ada.</summary>
    public static object? TryGet(string progId)
    {
        if (CLSIDFromProgID(progId, out var clsid) != 0) return null;
        return GetActiveObject(ref clsid, IntPtr.Zero, out var obj) == 0 ? obj : null;
    }
}
