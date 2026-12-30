using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Fru.P1TurnOfTheHeavens;

// The image's Cyclonic Break, as pairs or spreads, runs into eight halos: four neighbours of fire, the
// other four of lightning, and those of the element cast burst wide. A lightning line crosses west to
// east and widens, a fire one north to south and pushes to both sides, and two tethered players each
// end in a stack of four.
public sealed class FruP1TurnOfTheHeavensState
{
    public const int Halos = 8;
    public const int Tethers = 2;
    public const int ConeWaves = 4;

    public const float CyclonicCastAt = 3f;
    public const float CastAt = CyclonicCastAt + 8.03f;
    public const float LightningLineAt = CastAt + 7.7f;
    public const float TetherAt = CastAt + 7.97f;
    public const float BurnoutAt = CastAt + 9.4f;
    public const float FireLineCastAt = CastAt + 6.02f;
    public const float FireLineAt = FireLineCastAt + 7.7f;
    public const float BlastburnAt = FireLineCastAt + 9.7f;
    public const float PushEndsAt = CastAt + 16.95f;
    public const float HalosCastAt = CastAt + 10.08f;
    public const float HalosAt = HalosCastAt + 7.7f;
    public const float FettersAt = CastAt + 18.62f;
    public const float ChargeAt = CastAt + 20.67f;
    public const float StacksAt = CastAt + 22f;
    public const float FettersDuration = 3.96f;

    public static float ConesAt(int wave) => CastAt - 0.4f + 2.07f * wave;

    public bool Pairs { get; }
    public bool SupportPairs { get; }
    public bool Fire { get; }
    public bool SafeEast { get; }
    public RoleList Tethered { get; }

    public FruP1TurnOfTheHeavensState(Rng rng, SimParty party, FruP1TurnOfTheHeavensStateOverrides overrides)
    {
        Pairs = overrides.Pairs ?? rng.NextBool();
        SupportPairs = rng.NextBool();
        Fire = overrides.Fire ?? rng.NextBool();
        SafeEast = overrides.SafeEast ?? rng.NextBool();
        var membership = new Dictionary<PartyRole, bool>();
        if (overrides.PlayerTethered is { } wanted) membership[party.PlayerRole] = wanted;
        var tethered = new RoleListBuilder { Size = Tethers, Membership = membership }.Build(rng, party);
        Tethered = overrides.Tethered is { } pinned ? new RoleList(party, pinned) : tethered;
    }

    // Clockwise from north: north, southwest, west and northwest are one element.
    private static bool IsInWestGroup(int halo) => halo is 0 or >= 5;

    public bool IsLarge(int halo) => IsInWestGroup(halo) == SafeEast;

    public bool IsFire(int halo) => IsLarge(halo) == Fire;

    public static Vector3 HaloPosition(int halo) => Direction.All[halo].Apply(new Vector3(0f, 0f, -15f));
}
