using System.IO;
using AutoShutdownTimer.Core.Power;

namespace AutoShutdownTimer.App.Services;

/// <summary>Untuk uji manual: mencatat aksi ke file alih-alih benar-benar mematikan komputer (env AST_DRY_RUN=1).</summary>
public sealed class DryRunPowerService : IPowerActionService
{
    private readonly string _logPath;
    public DryRunPowerService(string logPath) => _logPath = logPath;

    public bool Execute(PowerAction action, bool forceCloseApps)
    {
        File.AppendAllText(_logPath, $"{DateTime.Now:O} {action} force={forceCloseApps}{Environment.NewLine}");
        return true;
    }
}
