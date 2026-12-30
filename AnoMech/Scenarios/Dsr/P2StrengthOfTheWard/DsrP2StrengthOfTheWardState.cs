using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr.P2StrengthOfTheWard;

public enum StrengthMarker
{
    Blue,
    None,
}

public sealed class ShieldBash(SimEnemy knight, SimTether tether)
{
    public SimEnemy Knight { get; } = knight;
    public SimTether Tether { get; set; } = tether;
    public PartyRole? KeptBy { get; set; }
    public PartyRole? Holder => (Tether.B as ISimPartyMember)?.Role;
}

// Three knights each dash along a different one of the four lines through the centre, from either
// end; the fourth line is safe. Ser Guerrique lands on any of the eight points, Thordan leaps to any
// of them. Three of the six that aren't tanks take the blue markers; Dragon's Rage and the two Holy
// Shield Bash tethers go to the other three.
public sealed class DsrP2StrengthOfTheWardState
{
    // One end of the safe line, N to SE.
    public Direction SafeLine { get; }
    // Where Ser Vellguine, Ser Paulecrain and Ser Ignasse start.
    public IReadOnlyList<Direction> Dashes { get; }
    public Direction Guerrique { get; }
    public Direction Thordan { get; }
    // Leapt on by Ser Vellguine, Ser Paulecrain and Ser Ignasse.
    public IReadOnlyList<PartyRole> BlueMarked { get; }
    public PartyRole DragonsRage { get; }
    // Tethered first by Ser Adelphel, then Ser Janlenoux; the tanks take them over.
    public IReadOnlyList<PartyRole> Tethered { get; }

    public List<ShieldBash> ShieldBashes { get; } = new();

    public DsrP2StrengthOfTheWardState(Rng rng, PartyRole playerRole, DsrP2StrengthOfTheWardStateOverrides overrides)
    {
        SafeLine = overrides.SafeLine ?? Lines[rng.Next(Lines.Count)];
        Dashes = rng.Shuffle(Lines.Where(line => line.Index() != SafeLine.Index()))
            .Select(line => rng.NextBool() ? line : line.Flip()).ToList();
        Guerrique = overrides.Guerrique ?? rng.NextDirection();
        Thordan = overrides.Thordan ?? rng.NextDirection();

        var forced = overrides.Marker.Resolve(playerRole).ToDictionary(p => p.Role, p => p.Value);
        var others = rng.Shuffle(Enum.GetValues<PartyRole>().Where(role => !IsTank(role)))
            .OrderBy(role => forced.TryGetValue(role, out var marker) ? marker == StrengthMarker.Blue ? 0 : 2 : 1).ToList();
        BlueMarked = others.Take(3).ToList();
        var unmarked = rng.Shuffle(others.Skip(3));
        Tethered = unmarked.Take(2).ToList();
        DragonsRage = unmarked[rng.Next(unmarked.Count)];
    }

    public static readonly IReadOnlyList<Direction> Lines = [Direction.N, Direction.NE, Direction.E, Direction.SE];

    public static bool IsTank(PartyRole role) => role is PartyRole.MainTank or PartyRole.OffTank;

    public bool IsBlueMarked(PartyRole role) => BlueMarked.Contains(role);
}
