using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;

namespace AutoShutdownTimer.App.ViewModels;

public sealed record HistoryRow(string Time, string Message);

/// <summary>Tab Riwayat.</summary>
public sealed partial class ConfigViewModel
{
    public ObservableCollection<HistoryRow> HistoryItems { get; } = [];

    private void InitHistory()
    {
        RefreshHistory();
        _c.HistoryChanged += (_, _) => RefreshHistory();
    }

    private void RefreshHistory()
    {
        HistoryItems.Clear();
        foreach (var e in _c.Log.ReadLast(50))
            HistoryItems.Add(new HistoryRow(e.At.LocalDateTime.ToString("dd MMM HH:mm:ss"), e.Message));
    }

    [RelayCommand]
    private void ClearHistory()
    {
        _c.Log.Clear();
        RefreshHistory();
    }
}
