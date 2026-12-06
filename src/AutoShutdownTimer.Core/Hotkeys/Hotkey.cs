using System.Text;
using AutoShutdownTimer.Core.Text;

namespace AutoShutdownTimer.Core.Hotkeys;

[Flags]
public enum HotkeyMods : uint
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
    Win = 8,
}

public readonly record struct Hotkey(HotkeyMods Mods, uint VirtualKey)
{
    /// <summary>Bentuk kanonik, mis. "Ctrl+Alt+S".</summary>
    public override string ToString()
    {
        var sb = new StringBuilder();
        if (Mods.HasFlag(HotkeyMods.Control)) sb.Append("Ctrl+");
        if (Mods.HasFlag(HotkeyMods.Alt)) sb.Append("Alt+");
        if (Mods.HasFlag(HotkeyMods.Shift)) sb.Append("Shift+");
        if (Mods.HasFlag(HotkeyMods.Win)) sb.Append("Win+");
        sb.Append(KeyName(VirtualKey));
        return sb.ToString();
    }

    private static string KeyName(uint vk) => vk switch
    {
        >= 0x30 and <= 0x39 or >= 0x41 and <= 0x5A => ((char)vk).ToString(),
        >= 0x70 and <= 0x87 => "F" + (vk - 0x6F),
        _ => "0x" + vk.ToString("X"),
    };
}

public static class HotkeyParser
{
    /// <summary>
    /// Format "Ctrl+Alt+S". Wajib ada Ctrl, Alt, atau Win (Shift saja akan mengganggu pengetikan biasa);
    /// tombol: A–Z, 0–9, F1–F24.
    /// </summary>
    public static bool TryParse(string? text, out Hotkey hotkey, out string? error)
    {
        hotkey = default;
        if (string.IsNullOrWhiteSpace(text)) { error = T.Get("hotkey.err.empty"); return false; }

        var mods = HotkeyMods.None;
        uint? key = null;
        foreach (var raw in text.Split('+', StringSplitOptions.TrimEntries))
        {
            var t = raw.ToUpperInvariant();
            HotkeyMods? m = t switch
            {
                "CTRL" or "CONTROL" => HotkeyMods.Control,
                "ALT" => HotkeyMods.Alt,
                "SHIFT" => HotkeyMods.Shift,
                "WIN" or "WINDOWS" => HotkeyMods.Win,
                _ => null,
            };
            if (m is { } mm)
            {
                if (mods.HasFlag(mm)) { error = T.Get("hotkey.err.dupmod", raw); return false; }
                mods |= mm;
                continue;
            }
            if (key is not null) { error = T.Get("hotkey.err.onekey"); return false; }
            key = ParseKey(t);
            if (key is null) { error = T.Get("hotkey.err.unknown", raw); return false; }
        }

        if (key is null) { error = T.Get("hotkey.err.nokey"); return false; }
        if (!mods.HasFlag(HotkeyMods.Control) && !mods.HasFlag(HotkeyMods.Alt) && !mods.HasFlag(HotkeyMods.Win))
        {
            error = T.Get("hotkey.err.needmod");
            return false;
        }
        hotkey = new Hotkey(mods, key.Value);
        error = null;
        return true;
    }

    private static uint? ParseKey(string t)
    {
        if (t.Length == 1)
        {
            var c = t[0];
            if (c is >= 'A' and <= 'Z' or >= '0' and <= '9') return c;
        }
        if (t.Length is 2 or 3 && t[0] == 'F' && int.TryParse(t.AsSpan(1), out var n) && n is >= 1 and <= 24)
            return (uint)(0x6F + n);
        return null;
    }
}
