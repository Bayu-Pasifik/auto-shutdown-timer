using AutoShutdownTimer.Core.Power;

namespace AutoShutdownTimer.App.Services;

public sealed record ActionOption(PowerAction Action, string Label)
{
    public override string ToString() => Label;

    public static readonly ActionOption[] All =
    [
        new(PowerAction.Shutdown, "Shutdown"),
        new(PowerAction.Restart, "Restart"),
        new(PowerAction.Sleep, "Sleep"),
        new(PowerAction.Hibernate, "Hibernate"),
        new(PowerAction.MonitorOff, "Matikan layar saja"),
    ];

    /// <summary>Aksi yang masuk akal untuk jadwal dan idle (tanpa matikan-layar).</summary>
    public static readonly ActionOption[] Full = All[..4];

    public static ActionOption For(PowerAction a) => All.First(o => o.Action == a);

    public static string Phrase(PowerAction a) => a switch
    {
        PowerAction.Shutdown => "Komputer akan mati",
        PowerAction.Restart => "Komputer akan restart",
        PowerAction.Sleep => "Komputer akan tidur",
        PowerAction.Hibernate => "Komputer akan hibernasi",
        _ => "Layar akan dimatikan",
    };
}
