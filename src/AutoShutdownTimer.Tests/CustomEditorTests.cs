using AutoShutdownTimer.Core.AutoSave;
using AutoShutdownTimer.Core.Settings;
using Xunit;

namespace AutoShutdownTimer.Tests;

public class CustomEditorTests
{
    private static CustomEditor Ed(string marker = "*", string suffix = "") =>
        new() { Name = "Sublime", Process = "sublime_text", DirtyMarker = marker, TitleSuffix = suffix };

    [Theory]
    [InlineData("*notes.txt - Sublime Text", "*", true)]
    [InlineData("* notes.txt - Sublime Text", "*", true)]
    [InlineData("notes.txt* - Sublime Text", "*", true)]
    [InlineData("notes.txt •", "•", true)]
    [InlineData("notes.txt - Sublime Text", "*", false)]
    [InlineData("", "*", false)]
    [InlineData("anything", "", false)]
    [InlineData("anything", "   ", false)]
    public void IsDirty_MatchesMarkerAtStartEndOrBeforeSeparator(string title, string marker, bool expected) =>
        Assert.Equal(expected, Ed(marker).IsDirty(title));

    [Theory]
    [InlineData("*notes.txt - Sublime Text", "notes")]
    [InlineData("* notes.txt - Sublime Text", "notes")]
    [InlineData("notes.txt* - Sublime Text", "notes")]
    [InlineData("untitled *", "untitled")]
    public void BaseName_StripsMarkerAndApp(string title, string expected) =>
        Assert.Equal(expected, Ed().BaseName(title));

    [Fact]
    public void BaseName_UsesTitleSuffixWhenGiven() =>
        Assert.Equal("my - notes", Ed(suffix: " - Sublime Text").BaseName("*my - notes.txt - Sublime Text"));

    [Theory]
    [InlineData("sublime_text.exe", "sublime_text")]
    [InlineData("  Notepad3 ", "Notepad3")]
    [InlineData(null, "")]
    public void NormalizeProcess_TrimsExe(string? input, string expected) =>
        Assert.Equal(expected, CustomEditor.NormalizeProcess(input));

    [Fact]
    public void IsValid_RequiresProcessAndMarker()
    {
        Assert.True(Ed().IsValid);
        Assert.False(new CustomEditor { Process = "", DirtyMarker = "*" }.IsValid);
        Assert.False(new CustomEditor { Process = "x", DirtyMarker = " " }.IsValid);
    }

    [Fact]
    public void Settings_DefaultsToNoCustomEditors() => Assert.Empty(new AutoSaveSettings().CustomEditors);
}
