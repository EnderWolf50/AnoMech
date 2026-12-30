using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;

namespace AnoMech.Scenarios.Dsr.P6WrothFlames;

public enum WrothMark
{
    Attack1 = Sign.Attack1,
    Attack2 = Sign.Attack2,
    Attack3 = Sign.Attack3,
    Attack4 = Sign.Attack4,
    Bind1 = Sign.Bind1,
    Bind2 = Sign.Bind2,
    Ignore1 = Sign.Ignore1,
    Ignore2 = Sign.Ignore2,
}

// User-forced rolls for DsrP6WrothFlamesState; null leaves a field randomized.
public sealed class DsrP6WrothFlamesStateOverrides
{
    public Direction? SecondWave { get; set; }
    public bool? HotWing { get; set; }
    public bool? CauterizeFromNorth { get; set; }
    // -1 west, 0 centre, 1 east.
    public int? CauterizeLane { get; set; }
    public PartyRole? Atonement { get; set; }

    public PerRoleSetting<WrothFlame> Flame { get; set; } = new();
    // The mark this seat takes. It brings its flame, unless Flame above says otherwise.
    public PerRoleSetting<WrothMark> Mark { get; set; } = new();

    public IReadOnlyList<(PartyRole Role, WrothFlame Flame)> ResolveFlames(PartyRole localPlayerRole)
    {
        var flames = Flame.Resolve(localPlayerRole).ToDictionary(x => x.Role, x => x.Value);
        foreach (var (role, mark) in Mark.Resolve(localPlayerRole))
            flames.TryAdd(role, FlameOf(mark));
        return [.. flames.Select(x => (x.Key, x.Value))];
    }

    private static WrothFlame FlameOf(WrothMark mark) => mark switch
    {
        WrothMark.Bind1 or WrothMark.Bind2 => WrothFlame.Entangled,
        WrothMark.Ignore1 or WrothMark.Ignore2 => WrothFlame.None,
        _ => WrothFlame.Spreading,
    };

    public static string Label(WrothMark mark) => mark switch
    {
        WrothMark.Attack1 => Loc.T("Attack 1"),
        WrothMark.Attack2 => Loc.T("Attack 2"),
        WrothMark.Attack3 => Loc.T("Attack 3"),
        WrothMark.Attack4 => Loc.T("Attack 4"),
        WrothMark.Bind1 => Loc.T("Bind 1"),
        WrothMark.Bind2 => Loc.T("Bind 2"),
        WrothMark.Ignore1 => Loc.T("Ignore 1"),
        _ => Loc.T("Ignore 2"),
    };
}
