using AutoShutdownTimer.Core.Power;
using AutoShutdownTimer.Core.Text;

namespace AutoShutdownTimer.App.Services;

public sealed class ActionOption : LocOption
{
    private ActionOption(PowerAction action, string key) : base(key) => Action = action;

    public PowerAction Action { get; }

    public static readonly ActionOption[] All =
    [
        new(PowerAction.Shutdown, "action.shutdown"),
        new(PowerAction.Restart, "action.restart"),
        new(PowerAction.Sleep, "action.sleep"),
        new(PowerAction.Hibernate, "action.hibernate"),
        new(PowerAction.MonitorOff, "action.monitoroff"),
    ];

    /// <summary>Aksi yang masuk akal untuk jadwal dan idle (tanpa matikan-layar).</summary>
    public static readonly ActionOption[] Full = All[..4];

    public static ActionOption For(PowerAction a) => All.First(o => o.Action == a);

    public static string Phrase(PowerAction a) => T.Get(a switch
    {
        PowerAction.Shutdown => "phrase.shutdown",
        PowerAction.Restart => "phrase.restart",
        PowerAction.Sleep => "phrase.sleep",
        PowerAction.Hibernate => "phrase.hibernate",
        _ => "phrase.monitoroff",
    });
}
