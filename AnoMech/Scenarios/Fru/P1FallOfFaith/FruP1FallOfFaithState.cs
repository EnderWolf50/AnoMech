using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Fru.P1FallOfFaith;

// Four players are tethered in turn, the first by the boss and the rest by an image each, and every
// tether is fire or lightning on its own roll. Its caster then binds the player and hits: fire is a
// cone for four at whoever is nearest, lightning a cone at each of the nearest three.
public sealed class FruP1FallOfFaithState
{
    public const int Tethers = 4;

    public const float CastAt = 4f;
    public const float FettersDuration = 3.956f;

    public static float ImageAppearsAt(int tether) => CastAt + 2f + 2.51f * (tether - 1);
    public static float TetherAt(int tether) => tether == 0 ? CastAt - 0.13f : CastAt + 3.035f + 2.51f * (tether - 1);
    public static float TetherCastAt(int tether) => tether == 0 ? CastAt : TetherAt(tether) + 0.055f;
    public static float FettersAt(int tether) => TetherCastAt(tether) + 9.58f;
    public static float ChargeAt(int tether) => TetherCastAt(tether) + 11.635f;
    public static float HitAt(int tether) => TetherCastAt(tether) + 13.005f;
    public static float LightningConesAt(int tether) => TetherCastAt(tether) + 13.335f;

    public RoleList Tethered { get; }
    public IReadOnlyList<bool> Fire { get; }

    public FruP1FallOfFaithState(Rng rng, SimParty party, FruP1FallOfFaithStateOverrides overrides)
    {
        var slots = new Dictionary<PartyRole, int[]>();
        var membership = new Dictionary<PartyRole, bool>();
        if (overrides.PlayerTether is { } wanted)
        {
            if (wanted == FallOfFaithTether.None) membership[party.PlayerRole] = false;
            else slots[party.PlayerRole] = [(int)wanted];
        }
        var tethered = new RoleListBuilder { Size = Tethers, Slots = slots, Membership = membership }.Build(rng, party);
        Tethered = overrides.Tethered is { } pinned ? new RoleList(party, pinned) : tethered;
        Fire = Enumerable.Range(0, Tethers).Select(i => overrides.Fire[i] ?? rng.NextBool()).ToList();
    }
}
