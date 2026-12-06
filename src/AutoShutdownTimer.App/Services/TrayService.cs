using AutoShutdownTimer.Core.Text;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using AutoShutdownTimer.Core.Timing;
using Hardcodet.Wpf.TaskbarNotification;

namespace AutoShutdownTimer.App.Services;

/// <summary>Ikon tray, tooltip sisa waktu, dan menu klik kanan.</summary>
public sealed class TrayService : IDisposable
{
    private static readonly int[] QuickMinutes = [30, 60, 90];

    private readonly AppController _c;
    private readonly TaskbarIcon _icon;
    private readonly Dictionary<string, Icon> _icons = [];
    private readonly MenuItem _cancelItem = new();
    private readonly MenuItem _reportItem = new();
    private readonly List<MenuItem> _startItems = [];
    private string _lastTip = "";
    private TimerState _lastState = (TimerState)(-1);

    public TrayService(AppController controller, Action showMain, Action quit)
    {
        _c = controller;
        _icon = new TaskbarIcon { ToolTipText = "Auto Shutdown Timer" };
        _icon.TrayMouseDoubleClick += (_, _) => showMain();

        var menu = new ContextMenu();
        foreach (var m in QuickMinutes)
        {
            var item = new MenuItem { Tag = m };
            item.Click += (_, _) => _c.StartTimer(TimeSpan.FromMinutes(m), _c.Settings.DefaultAction);
            _startItems.Add(item);
            menu.Items.Add(item);
        }
        menu.Items.Add(new Separator());
        _cancelItem.Click += (_, _) => _c.Cancel();
        _reportItem.Click += (_, _) => OpenReport();
        menu.Items.Add(_cancelItem);
        var open = new MenuItem();
        open.Click += (_, _) => showMain();
        menu.Items.Add(open);
        menu.Items.Add(_reportItem);
        menu.Items.Add(new Separator());
        var exit = new MenuItem();
        exit.Click += (_, _) => quit();
        menu.Items.Add(exit);
        void Texts()
        {
            foreach (var si in _startItems) si.Header = T.Get("tray.start", (int)si.Tag);
            _cancelItem.Header = T.Get("tray.cancel");
            open.Header = T.Get("tray.open");
            _reportItem.Header = T.Get("tray.report");
            exit.Header = T.Get("tray.exit");
            _lastTip = "";
            Refresh();
        }
        LocService.LanguageChanged += (_, _) => Texts();
        menu.Opened += (_, _) => RefreshMenu();
        _icon.ContextMenu = menu;

        _c.Timer.Ticked += (_, _) => Refresh();
        _c.Timer.StateChanged += (_, _) => Refresh();
        Refresh();
    }

    public void Balloon(string title, string text) =>
        _icon.ShowBalloonTip(title, text, BalloonIcon.Info);

    private void OpenReport()
    {
        var path = _c.Settings.LastReportPath;
        if (path is not null && System.IO.File.Exists(path))
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
    }

    private void RefreshMenu()
    {
        _reportItem.IsEnabled = _c.Settings.LastReportPath is { } rp && System.IO.File.Exists(rp);
        var idle = _c.Timer.State == TimerState.Idle;
        foreach (var i in _startItems) i.IsEnabled = idle;
        _cancelItem.IsEnabled = !idle && _c.Timer.State != TimerState.Executing;
    }

    private void Refresh()
    {
        var t = _c.Timer;
        string tip = t.State switch
        {
            TimerState.Idle => T.Get("tray.none"),
            TimerState.Paused => T.Get("tray.paused", Fmt(t.Remaining)),
            _ => T.Get("tray.running", ActionOption.For(t.Action).Label, Fmt(t.Remaining)),
        };
        // Di atas 1 jam, tooltip cukup diperbarui per menit.
        if (tip != _lastTip && (t.Remaining < TimeSpan.FromHours(1) || t.State != _lastState || DateTime.Now.Second == 0 || _lastTip == ""))
        {
            _icon.ToolTipText = "Auto Shutdown Timer\n" + tip;
            _lastTip = tip;
        }
        if (t.State != _lastState)
        {
            _lastState = t.State;
            _icon.Icon = IconFor(t.State);
        }
    }

    private static string Fmt(TimeSpan t) => Services.TrayFormat.Format(t);

    private Icon IconFor(TimerState s)
    {
        var (key, color) = s switch
        {
            TimerState.Running or TimerState.Paused => ("run", Color.FromArgb(0x4F, 0x9D, 0xFF)),
            TimerState.Warning or TimerState.Executing => ("warn", Color.FromArgb(0xFF, 0xB0, 0x20)),
            _ => ("idle", Color.FromArgb(0x9A, 0x9A, 0xA0)),
        };
        if (_icons.TryGetValue(key, out var cached)) return cached;
        return _icons[key] = Draw(color, key != "idle");
    }

    /// <summary>Ikon 32×32: cincin berwarna; titik tengah bila timer aktif.</summary>
    internal static Icon Draw(Color color, bool dot)
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(color, 4f);
            g.DrawEllipse(pen, 4, 4, 24, 24);
            using var hand = new Pen(color, 3f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(hand, 16, 16, 16, 9);
            if (dot) { using var b = new SolidBrush(color); g.FillEllipse(b, 12, 12, 8, 8); }
        }
        var h = bmp.GetHicon();
        try { return (Icon)Icon.FromHandle(h).Clone(); }
        finally { DestroyIcon(h); }
    }

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);

    public void Dispose()
    {
        _icon.Dispose();
        foreach (var i in _icons.Values) i.Dispose();
    }
}

public static class TrayFormat
{
    public static string Format(TimeSpan t)
    {
        var s = (long)Math.Ceiling(t.TotalSeconds);
        return s >= 3600 ? $"{s / 3600}:{s % 3600 / 60:00}:{s % 60:00}" : $"{s / 60:00}:{s % 60:00}";
    }
}
