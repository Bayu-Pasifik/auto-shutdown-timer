namespace AutoShutdownTimer.Core.AutoSave;

public sealed record SaveContext(FolderService Folders);

public interface IAppSaver
{
    string Name { get; }

    /// <summary>Kunci (nama proses) yang dicocokkan dengan <c>AutoSaveSettings.Apps</c>.</summary>
    IReadOnlyList<string> Keys { get; }

    /// <summary>
    /// Simpan dokumen yang belum tersimpan. Hanya mengembalikan item untuk dokumen yang memang belum tersimpan
    /// (atau catatan penting); aplikasi bersih/tidak berjalan menghasilkan daftar kosong.
    /// </summary>
    Task<IReadOnlyList<SaveItem>> SaveAsync(SaveContext context, CancellationToken ct);
}
