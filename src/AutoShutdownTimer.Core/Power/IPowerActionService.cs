namespace AutoShutdownTimer.Core.Power;

public interface IPowerActionService
{
    /// <summary>Menjalankan aksi daya. Mengembalikan false bila gagal.</summary>
    bool Execute(PowerAction action, bool forceCloseApps);
}
