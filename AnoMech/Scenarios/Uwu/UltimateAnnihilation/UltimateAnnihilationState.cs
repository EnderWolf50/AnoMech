using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Uwu.UltimateAnnihilation;

public class UltimateAnnihilationState
{
    public readonly record struct Puddle(Vector2 Center, float Radius, float LandsAt);

    public Rng Rng { get; }

    public List<Puddle> Puddles { get; } = [];
    public int UnpoppedOrbs { get; set; }

    public PartyRole SearingWindTarget { get; }
    public PartyRole FlamingCrushTarget { get; }
    public PartyRole FirstMesohighTaker => PartyRole.PhysRangedDps;
    public PartyRole SecondMesohighTaker => SearingWindTarget;

    // Ifrit and Titan take the two south corners, either way round.
    public bool IfritSouthWest { get; }

    // What the party plans for, so a strat may set it: how many soak each orb, and which tank has Thermal Low left.
    public int[] OrbSoakers { get; set; } = [2, 2, 1, 1];
    public PartyRole ThermalLowTank { get; set; } = PartyRole.MainTank;

    public SimTether? Mesohigh;

    public UltimateAnnihilationState(Rng rng, SimParty party, UltimateAnnihilationStateOverrides overrides)
    {
        Rng = rng;
        var playerRole = party.PlayerRole;
        var playerIsHealer = !playerRole.IsTank() && !playerRole.IsDps();

        SearingWindTarget = overrides.SearingWindOnPlayer && playerIsHealer ? playerRole : Rng.NextHealerRole();
        FlamingCrushTarget = overrides.FlamingCrushOnPlayer && playerRole.IsDps() ? playerRole : Rng.NextDpsRole();
        IfritSouthWest = overrides.IfritCorner switch
        {
            IfritCorner.SouthWest => true,
            IfritCorner.SouthEast => false,
            _ => Rng.Next(2) == 1,
        };
    }
}
