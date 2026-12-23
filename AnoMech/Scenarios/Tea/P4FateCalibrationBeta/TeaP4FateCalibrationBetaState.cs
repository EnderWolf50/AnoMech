using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P4FateCalibrationBeta;

// Every seat gets one. Near is the red and green tether, far the blue one, each between a light and a dark.
public enum BetaFate
{
    DarkBeacon,
    LightBeacon,
    DarkUntethered,
    // Also carries the Shared Sentence.
    LightUntethered,
    DarkNear,
    LightNear,
    DarkFar,
    LightFar,
}

// Named after where it lands when the party spreads its jumps east, west and south.
public enum RadiantImage
{
    East,
    West,
    South,
}

public sealed class TeaP4FateCalibrationBetaState
{
    private static readonly BetaFate[] Deck =
    [
        BetaFate.DarkBeacon, BetaFate.LightBeacon, BetaFate.DarkUntethered, BetaFate.LightUntethered,
        BetaFate.DarkNear, BetaFate.LightNear, BetaFate.DarkFar, BetaFate.LightFar,
    ];

    // What the Ai reads off the arena.
    public SimEnemy? RadiantAlexander { get; set; }

    // The projections' future comes in two mirror images: the light beacon west, or east.
    public bool ProjectionsMirrored { get; }
    // True: Collective Reprobation, false: Individual.
    public bool Stack { get; }
    public RadiantImage Radiant { get; }
    public IReadOnlyDictionary<PartyRole, BetaFate> Fates { get; }

    // The seats in BetaFate's order.
    public IReadOnlyList<PartyRole> ByFate { get; }

    public PartyRole Holder(BetaFate fate) => ByFate[(int)fate];

    // Images, west to east: the outer two always jump, and the inner one across from the dark beacon's projection.
    public int StayingImage => ProjectionsMirrored ? 2 : 1;
    public int InnerJumper => ProjectionsMirrored ? 1 : 2;
    public int RadiantImageIndex => Radiant switch
    {
        RadiantImage.East => 0,
        RadiantImage.West => 3,
        _ => InnerJumper,
    };

    public TeaP4FateCalibrationBetaState(Rng rng, SimParty party, TeaP4FateCalibrationBetaStateOverrides overrides)
    {
        ProjectionsMirrored = overrides.ProjectionsMirrored ?? rng.NextBool();
        Stack = overrides.Stack ?? rng.NextBool();
        Radiant = overrides.Radiant ?? rng.NextObj(RadiantImage.East, RadiantImage.West, RadiantImage.South);
        Fates = FateProjection.Deal(rng, Deck, overrides.Fate.Resolve(party.PlayerRole));
        ByFate = PerRole.All.OrderBy(r => Fates[r]).ToList();
    }
}
