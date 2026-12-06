using System.Collections.ObjectModel;
using AutoShutdownTimer.App.Services;
using AutoShutdownTimer.Core.AutoSave;
using AutoShutdownTimer.Core.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AutoShutdownTimer.App.ViewModels;

/// <summary>Satu baris editor kustom di daftar; perubahan sakelar langsung disimpan.</summary>
public sealed class CustomEditorItem(CustomEditor model, Action changed) : ObservableObject
{
    public CustomEditor Model { get; } = model;
    public string Title => string.IsNullOrWhiteSpace(Model.Name) ? Model.Process : Model.Name;
    public string Detail => T.Get("save.custom.detail", CustomEditor.NormalizeProcess(Model.Process), Model.DirtyMarker.Trim());

    public bool Enabled
    {
        get => Model.Enabled;
        set { if (Model.Enabled == value) return; Model.Enabled = value; OnPropertyChanged(); changed(); }
    }

    public void RefreshText() { OnPropertyChanged(nameof(Title)); OnPropertyChanged(nameof(Detail)); }
}

/// <summary>Editor teks tambahan buatan pengguna (nama proses + penanda "belum tersimpan" di judul jendela).</summary>
public sealed partial class ConfigViewModel
{
    private static readonly string[] BuiltInProcesses = ["winword", "excel", "powerpnt", "notepad", "notepad++", "code"];

    public ObservableCollection<CustomEditorItem> CustomEditors { get; } = [];

    [ObservableProperty] private string _newEditorName = "";
    [ObservableProperty] private string _newEditorProcess = "";
    [ObservableProperty] private string _newEditorMarker = "*";
    [ObservableProperty] private string _customEditorError = "";

    private void InitCustomEditors()
    {
        foreach (var e in _c.Settings.AutoSave.CustomEditors) CustomEditors.Add(MakeItem(e));
        LocService.LanguageChanged += (_, _) => { foreach (var i in CustomEditors) i.RefreshText(); };
    }

    private CustomEditorItem MakeItem(CustomEditor e) => new(e, Commit);

    private void RemoveEditor(CustomEditorItem item)
    {
        CustomEditors.Remove(item);
        _c.Settings.AutoSave.CustomEditors.Remove(item.Model);
        Commit();
    }

    [RelayCommand]
    private void AddCustomEditor()
    {
        var proc = CustomEditor.NormalizeProcess(NewEditorProcess);
        var marker = NewEditorMarker.Trim();
        if (proc.Length == 0) { CustomEditorError = T.Get("save.custom.err.process"); return; }
        if (marker.Length == 0) { CustomEditorError = T.Get("save.custom.err.marker"); return; }
        if (BuiltInProcesses.Contains(proc, StringComparer.OrdinalIgnoreCase)
            || CustomEditors.Any(i => string.Equals(CustomEditor.NormalizeProcess(i.Model.Process), proc, StringComparison.OrdinalIgnoreCase)))
        {
            CustomEditorError = T.Get("save.custom.err.dup", proc);
            return;
        }

        var model = new CustomEditor
        {
            Name = NewEditorName.Trim(),
            Process = proc,
            DirtyMarker = marker,
        };
        _c.Settings.AutoSave.CustomEditors.Add(model);
        CustomEditors.Add(MakeItem(model));
        NewEditorName = NewEditorProcess = "";
        NewEditorMarker = "*";
        CustomEditorError = "";
        Commit();
    }

    [RelayCommand]
    private void RemoveCustomEditor(CustomEditorItem? item) { if (item is not null) RemoveEditor(item); }
}
