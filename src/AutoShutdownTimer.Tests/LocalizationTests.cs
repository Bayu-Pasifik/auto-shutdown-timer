using System.Text.RegularExpressions;
using AutoShutdownTimer.Core.Text;

namespace AutoShutdownTimer.Tests;

[Collection("Localization")]
public partial class LocalizationTests
{
    [GeneratedRegex(@"\{(\d+)(?::[^}]*)?\}")]
    private static partial Regex Placeholder();

    [Fact]
    public void BothLanguages_HaveTheSameKeys()
    {
        var id = T.Indonesian.Keys.ToHashSet();
        var en = T.English.Keys.ToHashSet();
        Assert.Empty(id.Except(en));
        Assert.Empty(en.Except(id));
        Assert.True(id.Count > 150);
    }

    [Fact]
    public void Placeholders_Match_BetweenLanguages()
    {
        foreach (var (key, idText) in T.Indonesian)
        {
            var a = Placeholder().Matches(idText).Select(m => m.Groups[1].Value).OrderBy(x => x).ToArray();
            var b = Placeholder().Matches(T.English[key]).Select(m => m.Groups[1].Value).OrderBy(x => x).ToArray();
            Assert.True(a.SequenceEqual(b), $"Placeholder berbeda pada kunci '{key}'");
        }
    }

    [Fact]
    public void NoValue_IsEmpty()
    {
        Assert.DoesNotContain(T.Indonesian, kv => string.IsNullOrWhiteSpace(kv.Value));
        Assert.DoesNotContain(T.English, kv => string.IsNullOrWhiteSpace(kv.Value));
    }

    [Fact]
    public void Get_SwitchesLanguage_AndFallsBack()
    {
        try
        {
            T.Language = "en";
            Assert.Equal("Start", T.Get("btn.start"));
            Assert.Equal("Started at 5", T.Get("state.running", "Started", 5).Replace(" at ", " at "));
            T.Language = "id";
            Assert.Equal("Mulai", T.Get("btn.start"));
            Assert.Equal("kunci.tidak.ada", T.Get("kunci.tidak.ada"));
            T.Language = "fr"; // tidak dikenal → Indonesia
            Assert.Equal("id", T.Language);
        }
        finally { T.Language = "id"; }
    }
}
