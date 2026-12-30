using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Dsr.P7AkhMornsEdge;

// Named from where Thordan looks. The back one is the tanks'.
public enum EdgeTower
{
    FrontLeft,
    FrontRight,
    Back,
}

// Number is which of the fight's three Akh Morn's Edges it is; each hits once more than the last.
public sealed record EdgeRound(int Number, float CastAt, bool FlamesOfAscalon)
{
    private const float FirstHitAfterCast = 6.7f;
    private const float SecondHitAfterFirst = 2.18f;
    private const float HitSpacing = 1.07f;

    public int Hits => Number + 4;
    public float FirstHitAt => CastAt + FirstHitAfterCast;
    public float LastHitAt => HitAt(Hits - 1);

    public float HitAt(int hit) => hit == 0 ? FirstHitAt : FirstHitAt + SecondHitAfterFirst + (hit - 1) * HitSpacing;
}

// Three towers on an 8y triangle around Thordan, always the same three, while his sword glows red
// (Flames of Ascalon, get out) or blue (Ice of Ascalon, get in).
public sealed class DsrP7AkhMornsEdgeState
{
    private const float FirstCastAt = 3f;
    private const float RestBetweenRounds = 8f;
    public const float TowerDistance = 8f;

    public static readonly Direction ThordanFacing = Direction.N;

    public IReadOnlyList<EdgeRound> Rounds { get; }
    // Null leaves it to the strat.
    public PartyRole? PickedSecondInvulnerable { get; }

    public DsrP7AkhMornsEdgeState(Rng rng, DsrP7AkhMornsEdgeStateOverrides overrides)
    {
        PickedSecondInvulnerable = overrides.SecondInvulnerable;
        var rounds = new List<EdgeRound>();
        foreach (var number in overrides.Round is { } only ? [only] : new[] { 1, 2, 3 })
            rounds.Add(new EdgeRound(number, rounds.LastOrDefault()?.LastHitAt + RestBetweenRounds ?? FirstCastAt, overrides.FlamesOfAscalon ?? rng.NextBool()));
        Rounds = rounds;
    }

    public static Vector3 SpotIn(EdgeTower tower, float distance)
    {
        var turn = tower switch
        {
            EdgeTower.FrontLeft => -MathF.PI / 3f,
            EdgeTower.FrontRight => MathF.PI / 3f,
            _ => MathF.PI,
        };
        return ThordanFacing.RotateRad(turn).Apply(new Vector3(0f, 0f, -distance));
    }
}
