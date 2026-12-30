using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Dsr.P6Wyrmsbreath;

public enum BreathLine
{
    // Nidhogg's.
    Fire,
    // Hraesvelgr's.
    Ice,
}

public enum GlowingDragons
{
    Nidhogg,
    Hraesvelgr,
    Both,
}

// Each dragon is tethered to three of the six non-tanks. One of the dragons glows, or both. After
// the first Wyrmsbreath a DPS takes Mortal Vow, and each dragon aims Akh Afah at one healer. After
// the second both dive side by side, either on either half.
public sealed class DsrP6WyrmsbreathState
{
    // The centre of each half.
    public const float CauterizeLane = 11f;

    public IReadOnlyDictionary<PartyRole, BreathLine> Lines { get; }
    public GlowingDragons Glowing { get; }
    public bool NidhoggGlows => Glowing != GlowingDragons.Hraesvelgr;
    public bool HraesvelgrGlows => Glowing != GlowingDragons.Nidhogg;
    public PartyRole MortalVow { get; }
    public PartyRole NidhoggAkhAfah { get; }
    public PartyRole HraesvelgrAkhAfah => NidhoggAkhAfah == PartyRole.RegenHealer ? PartyRole.ShieldHealer : PartyRole.RegenHealer;
    public bool NidhoggDivesEast { get; }

    public DsrP6WyrmsbreathState(Rng rng, PartyRole playerRole, DsrP6WyrmsbreathStateOverrides overrides)
    {
        Lines = DealLines(rng, overrides.Line.Resolve(playerRole));
        Glowing = overrides.Glowing ?? rng.NextObj(Enum.GetValues<GlowingDragons>());
        MortalVow = overrides.MortalVow ?? rng.NextDpsRole();
        NidhoggAkhAfah = rng.NextHealerRole();
        NidhoggDivesEast = overrides.NidhoggDivesEast ?? rng.NextBool();
    }

    private static IReadOnlyDictionary<PartyRole, BreathLine> DealLines(Rng rng, IReadOnlyList<(PartyRole Role, BreathLine Line)> forced)
    {
        List<BreathLine> pool = [BreathLine.Fire, BreathLine.Fire, BreathLine.Fire, BreathLine.Ice, BreathLine.Ice, BreathLine.Ice];
        var dealt = new Dictionary<PartyRole, BreathLine>();
        foreach (var (role, line) in forced.Where(f => !IsTank(f.Role)))
            if (pool.Remove(line)) dealt[role] = line;
        var open = rng.Shuffle(Enum.GetValues<PartyRole>().Where(r => !IsTank(r) && !dealt.ContainsKey(r)));
        foreach (var (role, line) in open.Zip(rng.Shuffle(pool))) dealt[role] = line;
        return dealt;
    }

    private static bool IsTank(PartyRole role) => role is PartyRole.MainTank or PartyRole.OffTank;
}
