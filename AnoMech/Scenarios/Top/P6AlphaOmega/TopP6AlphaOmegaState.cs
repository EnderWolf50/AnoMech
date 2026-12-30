using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P6AlphaOmega;

// The four exaflares of an Unlimited Wave Cannon come in from the edge one after another, the first
// from First, each next one 45 degrees further along.
public sealed record ExaflareSweep(Direction First, bool Clockwise)
{
    public int Turn => Clockwise ? 1 : -1;

    public Direction Start(int line) => First.Rotate(Turn * line);
}

public sealed class TopP6AlphaOmegaState
{
    public AlphaOmegaStart Start { get; }

    // One per cast.
    public IReadOnlyList<bool> ArrowsInFirst { get; }
    public IReadOnlyList<ExaflareSweep> Exaflares { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> FirstProteans { get; }
    public IReadOnlyList<PartyRole> WildChargeTargets { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> FirstSpreads { get; }

    public IReadOnlyList<PartyRole> FlareTargets { get; }
    public PartyRole StackTarget { get; }

    // How far into the phase the run starts: after the mechanic before is done, with time to line up.
    public float StartsAt => TimeOf(Start);

    public static float TimeOf(AlphaOmegaStart start) => start switch
    {
        AlphaOmegaStart.CosmoArrow1 => 13.5f,
        AlphaOmegaStart.UnlimitedWaveCannon1 => 48f,
        AlphaOmegaStart.WaveCannon1 => 77f,
        AlphaOmegaStart.CosmoArrow2 => 91.2f,
        AlphaOmegaStart.UnlimitedWaveCannon2 => 125f,
        AlphaOmegaStart.CosmoMeteor => 169.5f,
        AlphaOmegaStart.MagicNumber => 203.5f,
        _ => 0f,
    };

    // Whose limit break the start leaves behind it.
    public bool HasSpentDynamis(PartyRole role) => role switch
    {
        PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => Start >= AlphaOmegaStart.CosmoMeteor,
        PartyRole.PhysRangedDps or PartyRole.CasterDps => Start >= AlphaOmegaStart.MagicNumber,
        _ => false,
    };

    public TopP6AlphaOmegaState(Rng rng, SimParty party, TopP6AlphaOmegaStateOverrides overrides)
    {
        Start = overrides.Start;
        ArrowsInFirst = [.. overrides.ArrowsInFirst.Select(inFirst => inFirst ?? rng.NextBool())];
        Exaflares = [.. overrides.ExaflareStarts.Zip(overrides.ExaflaresClockwise, (start, clockwise)
            => new ExaflareSweep(start ?? rng.NextDirection(), clockwise ?? rng.NextBool()))];
        FirstProteans = [overrides.FirstProteans ?? Pick(4), overrides.FirstProteans ?? Pick(4)];
        WildChargeTargets = [overrides.WildChargeTarget ?? rng.NextRole(), overrides.WildChargeTarget ?? rng.NextRole()];
        FirstSpreads = [overrides.FirstSpreads ?? Pick(4), overrides.FirstSpreads ?? Pick(4)];

        // The chosen first, then those left to chance; a refusal goes last, so it stands while there is room.
        var duties = overrides.MeteorDuty.Resolve(party.PlayerRole).ToDictionary(d => d.Role, d => d.Value);
        FlareTargets = Rank(MeteorDuty.Flare).Take(TopP6AlphaOmegaStateOverrides.Flares).ToList();
        StackTarget = Rank(MeteorDuty.Stack).First(role => !FlareTargets.Contains(role));

        IReadOnlyList<PartyRole> Pick(int count) => rng.Shuffle(PerRole.All).Take(count).ToList();

        IEnumerable<PartyRole> Rank(MeteorDuty wanted)
            => rng.Shuffle(PerRole.All).OrderBy(role => !duties.TryGetValue(role, out var duty) ? 1 : duty == wanted ? 0 : 2);
    }
}
