using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P3Intermission;

// The first three arm units: north, southeast and southwest, or northeast, south and northwest.
public enum FirstHands { North, South }

public enum SniperDebuff { Spread, Stack, None }

// Each is its place in TopP3IntermissionState.Order.
public enum IntermissionMark { Attack1, Attack2, Attack3, Attack4, Bind1, Bind2, Ignore1, Ignore2 }

// null = random.
public sealed class TopP3IntermissionStateOverrides
{
    public FirstHands? Hands { get; set; }
    public PerRoleSetting<SniperDebuff> Debuff { get; set; } = new();
    // Brings its debuff, whatever Debuff says.
    public PerRoleSetting<IntermissionMark> Mark { get; set; } = new();

    public Dictionary<PartyRole, int[]> ResolveOrder(PartyRole localPlayerRole)
    {
        var places = Debuff.Resolve(localPlayerRole).ToDictionary(r => r.Role, r => PlacesOf(r.Value));
        foreach (var (role, mark) in Mark.Resolve(localPlayerRole)) places[role] = [(int)mark];
        return places;
    }

    private static int[] PlacesOf(SniperDebuff debuff) => debuff switch
    {
        SniperDebuff.Spread => [0, 1, 2, 3],
        SniperDebuff.Stack => [4, 5],
        _ => [6, 7],
    };

    public static string Label(FirstHands hands) => hands == FirstHands.North ? Loc.T("N / SE / SW") : Loc.T("NE / S / NW");

    public static string Label(SniperDebuff debuff) => debuff switch
    {
        SniperDebuff.Spread => Loc.T("Spread"),
        SniperDebuff.Stack => Loc.T("Stack"),
        _ => Loc.T("None"),
    };

    public static string Label(IntermissionMark mark) => mark switch
    {
        IntermissionMark.Attack1 => Loc.T("Attack 1"),
        IntermissionMark.Attack2 => Loc.T("Attack 2"),
        IntermissionMark.Attack3 => Loc.T("Attack 3"),
        IntermissionMark.Attack4 => Loc.T("Attack 4"),
        IntermissionMark.Bind1 => Loc.T("Bind 1"),
        IntermissionMark.Bind2 => Loc.T("Bind 2"),
        IntermissionMark.Ignore1 => Loc.T("Ignore 1"),
        _ => Loc.T("Ignore 2"),
    };
}
