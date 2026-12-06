using AutoShutdownTimer.App.Services;
using System.Diagnostics;
using System.IO;
using AutoShutdownTimer.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AutoShutdownTimer.App.ViewModels;

public sealed class FailureOption : LocOption
{
    private FailureOption(SaveFailurePolicy policy, string key) : base(key) => Policy = policy;
    public SaveFailurePolicy Policy { get; }
    public static readonly FailureOption[] All =
    [
        new(SaveFailurePolicy.CancelShutdown, "save.fail.cancel"),
        new(SaveFailurePolicy.Continue, "save.fail.continue"),
    ];
}

/// <summary>Tab "Simpan": pengaturan simpan otomatis sebelum komputer mati.</summary>
public sealed partial class ConfigViewModel
{
    private static readonly string[] OfficeKeys = ["winword", "excel", "powerpnt"];
    private static readonly string[] NotepadKeys = ["notepad", "notepad++"];
    private static readonly string[] CodeKeys = ["code"];

    [ObservableProperty] private bool _saveEnabled;
    [ObservableProperty] private string _saveFolder = "";
    [ObservableProperty] private bool _saveOffice;
    [ObservableProperty] private bool _saveNotepad;
    [ObservableProperty] private bool _saveVsCode;
    [ObservableProperty] private FailureOption _failure = FailureOption.All[0];
    [ObservableProperty] private string _saveStatus = "";
    [ObservableProperty] private bool _isSaving;

    public FailureOption[] FailureOptions => FailureOption.All;

    private void InitAutoSave()
    {
        var a = _c.Settings.AutoSave;
        SaveEnabled = a.Enabled;
        SaveFolder = a.Folder;
        SaveOffice = OfficeKeys.Any(k => a.Apps.Contains(k));
        SaveNotepad = NotepadKeys.Any(k => a.Apps.Contains(k));
        SaveVsCode = CodeKeys.Any(k => a.Apps.Contains(k));
        Failure = FailureOption.All.First(f => f.Policy == a.OnFailure);
        _c.SaveStatus += (_, s) => SaveStatus = s;
        InitCustomEditors();
    }

    partial void OnSaveEnabledChanged(bool value) { _c.Settings.AutoSave.Enabled = value; Commit(); }
    partial void OnSaveFolderChanged(string value) { _c.Settings.AutoSave.Folder = value; Commit(); }
    partial void OnSaveOfficeChanged(bool value) => SyncApps();
    partial void OnSaveNotepadChanged(bool value) => SyncApps();
    partial void OnSaveVsCodeChanged(bool value) => SyncApps();
    partial void OnFailureChanged(FailureOption value) { _c.Settings.AutoSave.OnFailure = value.Policy; Commit(); }

    private void SyncApps()
    {
        if (_loading) return; // jangan menimpa daftar saat inisialisasi
        var apps = new List<string>();
        if (SaveOffice) apps.AddRange(OfficeKeys);
        if (SaveNotepad) apps.AddRange(NotepadKeys);
        if (SaveVsCode) apps.AddRange(CodeKeys);
        _c.Settings.AutoSave.Apps = apps;
        Commit();
    }

    [RelayCommand]
    private void PickFolder()
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog { Title = AutoShutdownTimer.Core.Text.T.Get("save.folder.dialog"), InitialDirectory = Directory.Exists(SaveFolder) ? SaveFolder : null };
        if (dlg.ShowDialog() == true) SaveFolder = dlg.FolderName;
    }

    [RelayCommand]
    private async Task SaveNowAsync()
    {
        if (IsSaving) return;
        IsSaving = true;
        SaveStatus = AutoShutdownTimer.Core.Text.T.Get("save.saving");
        try
        {
            var r = await _c.RunAutoSaveAsync();
            SaveStatus = r.Summary + (r.Folder is not null ? $"\n{r.Folder}" : "");
        }
        finally { IsSaving = false; }
    }

    [RelayCommand]
    private void OpenFolder()
    {
        var dir = _c.LastReport?.Folder is { } f && Directory.Exists(f) ? f : SaveFolder;
        if (Directory.Exists(dir)) Process.Start(new ProcessStartInfo("explorer.exe", $"\"{dir}\"") { UseShellExecute = true });
        else SaveStatus = AutoShutdownTimer.Core.Text.T.Get("save.nofolder");
    }
}
