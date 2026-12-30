using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Fru.P1UtopianSky;

// Eight images stand on the clock spots, one at each end of four lanes. Three lanes have one image
// each that raises its hand and later cleaves the lane; the fourth is where the party stacks in
// fours or spreads, as the boss's element said before the fog.
public sealed class FruP1UtopianSkyState
{
    public const int Images = 8;
    public const int Lanes = 4;
    public const float ImageRadius = 20f;

    public const float CastAt = 3f;
    public const float FogAt = CastAt + 4f;
    public const float ImagesAppearAt = CastAt + 7.1f;
    public const float HandsRaisedAt = CastAt + 9.2f;
    public const float BurnMarkAt = CastAt + 9.4f;
    public const float ImagesLeaveAt = CastAt + 12.29f;
    public const float LinesAt = CastAt + 18.3f;
    public const float StackSpreadAt = CastAt + 19.1f;

    public bool Fire { get; }
    public int SafeLane { get; }
    // UNVERIFIED: that the stacks pick either both healers or both tanks.
    public IReadOnlyList<PartyRole> StackTargets { get; }

    private readonly bool[] raised = new bool[Images];

    public FruP1UtopianSkyState(Rng rng, FruP1UtopianSkyStateOverrides overrides)
    {
        Fire = overrides.Fire ?? rng.NextBool();
        SafeLane = overrides.SafeLane
                   ?? rng.NextObj(Enumerable.Range(0, Lanes).Where(lane => lane != overrides.RaisedImage % Lanes).ToArray());
        StackTargets = rng.NextBool()
            ? [PartyRole.RegenHealer, PartyRole.ShieldHealer]
            : [PartyRole.MainTank, PartyRole.OffTank];
        for (var lane = 0; lane < Lanes; lane++)
        {
            var image = lane + (rng.NextBool() ? Lanes : 0);
            if (overrides.RaisedImage is { } wanted && wanted % Lanes == lane) image = wanted;
            if (lane != SafeLane) raised[image] = true;
        }
    }

    public bool HandRaised(int image) => raised[image];

    public static int Opposite(int image) => (image + Lanes) % Images;

    public static Vector3 ImagePosition(int image) => Direction.All[image].Apply(new Vector3(0f, 0f, -ImageRadius));
}
