using System.Globalization;
using System.IO;
using AutoShutdownTimer.Core.Timing;

namespace AutoShutdownTimer.App.Services;

/// <summary>Hook uji manual (env AST_FAKE_IDLE=path): idle dibaca dari isi file, dalam detik.</summary>
public sealed class FileIdleProvider : IIdleProvider
{
    private readonly string _path;
    public FileIdleProvider(string path) => _path = path;

    public TimeSpan GetIdleTime()
    {
        try
        {
            var text = File.ReadAllText(_path).Trim();
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var s)
                ? TimeSpan.FromSeconds(s) : TimeSpan.Zero;
        }
        catch (IOException) { return TimeSpan.Zero; }
    }
}
