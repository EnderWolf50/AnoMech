using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P3Monitors;

public enum MonitorSide { Left, Right }

// Bind on the three with a monitor, Attack on the others.
public enum MonitorMark { Bind1, Bind2, Bind3, Attack1, Attack2, Attack3, Attack4, Attack5 }

// null = random.
public sealed class TopP3MonitorsStateOverrides
{
    public MonitorSide? OmegaSide { get; set; }
    public PerRoleSetting<bool> Monitor { get; set; } = new();
    // Brings a monitor unless Monitor says no.
    public PerRoleSetting<MonitorSide> Side { get; set; } = new();
    // Decides who has a monitor, whatever Monitor and Side say.
    public PerRoleSetting<MonitorMark> Mark { get; set; } = new();

    public Dictionary<PartyRole, bool> ResolveMonitors(PartyRole localPlayerRole)
    {
        var wanted = Side.Resolve(localPlayerRole).ToDictionary(r => r.Role, _ => true);
        foreach (var (role, monitor) in Monitor.Resolve(localPlayerRole)) wanted[role] = monitor;
        foreach (var (role, mark) in Mark.Resolve(localPlayerRole)) wanted[role] = mark < MonitorMark.Attack1;
        return wanted;
    }

    public static string Label(MonitorSide side) => side == MonitorSide.Left ? Loc.T("Left") : Loc.T("Right");

    public static string Label(MonitorMark mark) => mark switch
    {
        MonitorMark.Bind1 => Loc.T("Bind 1"),
        MonitorMark.Bind2 => Loc.T("Bind 2"),
        MonitorMark.Bind3 => Loc.T("Bind 3"),
        MonitorMark.Attack1 => Loc.T("Attack 1"),
        MonitorMark.Attack2 => Loc.T("Attack 2"),
        MonitorMark.Attack3 => Loc.T("Attack 3"),
        MonitorMark.Attack4 => Loc.T("Attack 4"),
        _ => Loc.T("Attack 5"),
    };
}
