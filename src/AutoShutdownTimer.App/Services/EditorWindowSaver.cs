using System.Diagnostics;
using System.IO;
using AutoShutdownTimer.Core.AutoSave;

namespace AutoShutdownTimer.App.Services;

/// <summary>Profil aplikasi editor yang disimpan lewat Ctrl+S dan dialog Save As.</summary>
public sealed record EditorProfile(
    string Name,
    string[] Keys,
    string[] ProcessNames,
    string Extension,
    /// <summary>Judul jendela menandakan perubahan belum tersimpan.</summary>
    Func<string, bool> IsDirty,
    /// <summary>Nama dasar untuk file baru dari judul jendela.</summary>
    Func<string, string> BaseName,
    /// <summary>Catatan pemulihan sendiri aplikasi (hot-exit/snapshot), null bila tidak ada.</summary>
    Func<SaveItem?>? RecoveryNote = null);

/// <summary>
/// Menyimpan dokumen di jendela editor yang judulnya menandakan "belum tersimpan":
/// fokus → Ctrl+S → bila muncul dialog Save As, isi nama file di folder AutoSave. Tidak pernah menekan Replace/Timpa.
/// </summary>
public sealed class EditorWindowSaver : IAppSaver
{
    private readonly EditorProfile _p;

    public EditorWindowSaver(EditorProfile profile) => _p = profile;

    public string Name => _p.Name;
    public IReadOnlyList<string> Keys => _p.Keys;

    public static IReadOnlyList<EditorWindowSaver> Defaults() =>
    [
        new(new EditorProfile("Notepad", ["notepad"], ["notepad"], ".txt",
            t => t.StartsWith('*'), t => Strip(t, " - Notepad"))),
        new(new EditorProfile("Notepad++", ["notepad++"], ["notepad++"], ".txt",
            t => t.StartsWith('*'), t => Strip(t, " - Notepad++"),
            () => HotExit.NotepadPlusPlusEnabled(HotExit.ReadNppConfig())
                ? new SaveItem("Notepad++", "tab lain", SaveOutcome.Protected, Message: "snapshot sesi Notepad++ aktif")
                : new SaveItem("Notepad++", "tab lain", SaveOutcome.Unsupported, Message: "snapshot sesi nonaktif; hanya tab aktif yang disimpan"))),
        new(new EditorProfile("VS Code", ["code"], ["code"], ".txt",
            t => t.StartsWith('●') || t.StartsWith('*'), t => Strip(t, " - Visual Studio Code"),
            () => HotExit.VsCodeEnabled(HotExit.ReadVsCodeSettings())
                ? new SaveItem("VS Code", "tab lain", SaveOutcome.Protected, Message: "hot-exit VS Code aktif")
                : new SaveItem("VS Code", "tab lain", SaveOutcome.Unsupported, Message: "files.hotExit = off; hanya tab aktif yang disimpan"))),
    ];

    /// <summary>Saver untuk editor buatan pengguna; null bila entri tidak valid atau dimatikan.</summary>
    public static EditorWindowSaver? FromCustom(CustomEditor e)
    {
        if (!e.Enabled || !e.IsValid) return null;
        var proc = CustomEditor.NormalizeProcess(e.Process);
        var name = string.IsNullOrWhiteSpace(e.Name) ? proc : e.Name.Trim();
        var ext = string.IsNullOrWhiteSpace(e.Extension) ? ".txt" : e.Extension.Trim();
        return new(new EditorProfile(name, [proc.ToLowerInvariant()], [proc], ext, e.IsDirty, e.BaseName));
    }

    private static string Strip(string title, string suffix)
    {
        var t = title.TrimStart('*', '●', ' ');
        var i = t.LastIndexOf(suffix, StringComparison.OrdinalIgnoreCase);
        if (i > 0) t = t[..i];
        // VS Code: "file.txt - folder - Visual Studio Code" → ambil bagian pertama.
        var sep = t.IndexOf(" - ", StringComparison.Ordinal);
        if (sep > 0) t = t[..sep];
        return Path.GetFileNameWithoutExtension(t.Trim());
    }

    public Task<IReadOnlyList<SaveItem>> SaveAsync(SaveContext context, CancellationToken ct) =>
        Task.Run<IReadOnlyList<SaveItem>>(() => SaveCore(context, ct), ct);

    private List<SaveItem> SaveCore(SaveContext ctx, CancellationToken ct)
    {
        var items = new List<SaveItem>();
        var dirtyFound = false;
        foreach (var name in _p.ProcessNames)
        {
            foreach (var proc in Process.GetProcessesByName(name))
            {
                using (proc)
                {
                    foreach (var w in NativeWindows.WindowsOf(proc.Id, mainOnly: true))
                    {
                        ct.ThrowIfCancellationRequested();
                        if (!_p.IsDirty(w.Title)) continue;
                        dirtyFound = true;
                        items.Add(SaveWindow(ctx, proc.Id, w, ct));
                    }
                }
            }
        }
        if (dirtyFound && _p.RecoveryNote?.Invoke() is { } note) items.Add(note);
        return items;
    }

    private SaveItem SaveWindow(SaveContext ctx, int pid, NativeWindows.Win w, CancellationToken ct)
    {
        var title = w.Title.TrimStart('*', '●', ' ');
        if (!NativeWindows.Focus(w.Handle))
            return new SaveItem(Name, title, SaveOutcome.Failed, Message: "tidak bisa memfokuskan jendela");

        NativeWindows.CtrlS();
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(8);
        while (DateTime.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();
            Thread.Sleep(200);

            var dlg = FindSaveDialog(pid, w.Handle);
            if (dlg != IntPtr.Zero)
                return CompleteSaveAs(ctx, w, dlg, title, ct);

            // Tanpa dialog: bila penanda "belum tersimpan" hilang, dokumen bernama sudah tersimpan di tempatnya.
            if (!NativeWindows.Exists(w.Handle)) return new SaveItem(Name, title, SaveOutcome.Failed, Message: "jendela tertutup");
            if (!_p.IsDirty(NativeWindows.Text(w.Handle)))
                return new SaveItem(Name, title, SaveOutcome.SavedInPlace);
        }
        return new SaveItem(Name, title, SaveOutcome.Failed, Message: "tidak ada respons setelah Ctrl+S");
    }

    private SaveItem CompleteSaveAs(SaveContext ctx, NativeWindows.Win main, IntPtr dialog, string title, CancellationToken ct)
    {
        var edit = NativeWindows.FindChild(dialog, FileNameId, "Edit");
        if (edit == IntPtr.Zero)
        {
            NativeWindows.PressDialogButton(dialog, IdCancel);
            return new SaveItem(Name, title, SaveOutcome.Failed, Message: "dialog simpan tidak dikenali");
        }

        var baseName = _p.BaseName(main.Title);
        var target = ctx.Folders.NewFilePath(Name, baseName.Length > 0 ? baseName : "Untitled", _p.Extension);
        // Ketik nama file seperti pengguna; WM_SETTEXT diabaikan oleh dialog Windows 11. Enter = Simpan (tidak pernah Replace).
        NativeWindows.Focus(dialog);
        Thread.Sleep(150);
        NativeWindows.CtrlA();
        NativeWindows.TypeText(target);
        Thread.Sleep(150);
        NativeWindows.PressEnter();

        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(6);
        while (DateTime.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();
            Thread.Sleep(200);
            if (File.Exists(target)) return new SaveItem(Name, title, SaveOutcome.SavedNew, target);
            if (!NativeWindows.Exists(dialog)) break;
        }
        // Dialog menutup tanpa file di target, atau masih terbuka: jangan biarkan menggantung.
        if (NativeWindows.Exists(dialog)) NativeWindows.PressDialogButton(dialog, IdCancel);
        return File.Exists(target)
            ? new SaveItem(Name, title, SaveOutcome.SavedNew, target)
            : new SaveItem(Name, title, SaveOutcome.Failed, Message: "file tidak muncul di folder AutoSave");
    }

    private const int FileNameId = 1001;
    private const int IdCancel = 2;

    /// <summary>
    /// Dialog Save As: jendela milik proses yang sama berkelas "#32770" yang punya kontrol Edit nama file (ID 1001).
    /// Memakai pesan Win32 standar karena Windows 11 mengekspos kontrol dialog ini sebagai Pane di UI Automation.
    /// </summary>
    private static IntPtr FindSaveDialog(int pid, IntPtr mainHandle)
    {
        foreach (var w in NativeWindows.WindowsOf(pid, mainOnly: false))
        {
            if (w.Handle == mainHandle || w.ClassName != "#32770") continue;
            if (NativeWindows.FindChild(w.Handle, FileNameId, "Edit") != IntPtr.Zero) return w.Handle;
        }
        return IntPtr.Zero;
    }
}
