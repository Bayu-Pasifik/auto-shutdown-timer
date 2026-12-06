using AutoShutdownTimer.Core.Hotkeys;

namespace AutoShutdownTimer.Tests;

public class HotkeyTests
{
    [Theory]
    [InlineData("Ctrl+Alt+S", HotkeyMods.Control | HotkeyMods.Alt, 'S')]
    [InlineData("ctrl + shift + 5", HotkeyMods.Control | HotkeyMods.Shift, '5')]
    [InlineData("Win+F12", HotkeyMods.Win, 0x7B)]
    [InlineData("Alt+F1", HotkeyMods.Alt, 0x70)]
    [InlineData("Control+Alt+Z", HotkeyMods.Control | HotkeyMods.Alt, 'Z')]
    public void Parses_ValidCombos(string text, HotkeyMods mods, int vk)
    {
        Assert.True(HotkeyParser.TryParse(text, out var hk, out var err), err);
        Assert.Equal(mods, hk.Mods);
        Assert.Equal((uint)vk, hk.VirtualKey);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("S")]
    [InlineData("Shift+S")]
    [InlineData("Ctrl+")]
    [InlineData("Ctrl+Alt")]
    [InlineData("Ctrl+A+B")]
    [InlineData("Ctrl+Ctrl+S")]
    [InlineData("Ctrl+F25")]
    [InlineData("Ctrl+Enter")]
    public void Rejects_InvalidCombos(string? text)
    {
        Assert.False(HotkeyParser.TryParse(text, out _, out var err));
        Assert.False(string.IsNullOrEmpty(err));
    }

    [Theory]
    [InlineData("alt+ctrl+s", "Ctrl+Alt+S")]
    [InlineData("Win+Ctrl+F5", "Ctrl+Win+F5")]
    public void ToString_IsCanonical(string input, string expected)
    {
        Assert.True(HotkeyParser.TryParse(input, out var hk, out _));
        Assert.Equal(expected, hk.ToString());
        Assert.True(HotkeyParser.TryParse(hk.ToString(), out var again, out _));
        Assert.Equal(hk, again);
    }
}
