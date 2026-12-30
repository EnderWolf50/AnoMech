using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;

namespace AnoMech.Scenarios.Uwu.UltimatePredation;

public sealed class UltimatePredationTwAi : IScenarioAi<UltimatePredationState>
{
    public string Name => "New Minto: edge away from Garuda, live through the cross; D3 and D4 take Eruptions up the east side";
    public string Group => "TW";

    private const float EdgeRadius = 18.3f;
    private const float Margin = 0.8f;
    private const float LandslideHalfWidth = 3f;
    private const float CrimsonCycloneHalfWidth = 9f;
    private const float CeruleumVentRadius = 14f;
    private const float WickedTornadoRadius = 20f;
    private const int MaxShiftDegrees = 40;

    private static readonly Vector2 NorthOfUltima = new(0f, -8.9f);
    private static readonly Vector2 NotchBetweenNorthAndNorthEastPlumes = new(2.4f, -9.6f);

    private UltimatePredationState state = null!;

    public void Run(UltimatePredationState state, SimWorld world)
    {
        this.state = state;
        state.LivesThroughTheCross = true;

        var ai = new AiManager(world);
        var cardinal = CardinalBehindGaruda();
        var firstDodge = NearestSafeBearing(cardinal, OutOfLandslidesAndDash);
        var secondDodge = NearestSafeBearing(firstDodge, OutOfAwakenedLandslidesVentAndTornado);

        ai.Move(9f, () => AiMove.All(Vector2.Zero));
        ai.Move(14.5f, () => AiMove.All(Edge(cardinal)), jitter: 0.1f);
        ai.Move(18.5f, () => AiMove.All(Edge(firstDodge)), jitter: 0.1f);
        ai.Move(20.6f, () => AiMove.All(Edge(secondDodge)), jitter: 0.1f);
        ai.Move(25.4f, () => AiMove.All(Edge(secondDodge) * 0.64f));
        ai.Move(27.6f, () => Spots(new(4f, -9f), NorthOfUltima, Bearing(180)));
        ai.Move(39.25f, () => EruptionBaiters(150));
        ai.Move(41.25f, () => EruptionBaiters(120));
        ai.Move(43.15f, () => EruptionBaiters(90));
        ai.Move(45.3f, () => Spots(null, null, NorthOfUltima));
        ai.Move(49.2f, () => AiMove.All(NotchBetweenNorthAndNorthEastPlumes), jitter: 0.15f);
        ai.Move(52.85f, () => AiMove.All(new(2.2f, -16.5f)), jitter: 0.15f);
        ai.Move(55.2f, () => AiMove.All(new(-2.2f, -18.2f)), jitter: 0.15f);
        ai.Move(59f, () => Split(new(6.6f, -15.2f), new(0f, -17.6f)));
        ai.Move(72.6f, () => Split(new(9.6f, -11.6f), new(-5.2f, -13f)));
        ai.Invulnerability(75f, [MainTank]);
        ai.Move(76.2f, () => Split(new(6f, -6.8f), new(-3.4f, -8.4f)));
    }

    private int CardinalBehindGaruda()
    {
        var garuda = state.GarudaPlacement.Position2;
        return new[] { 0, 90, 180, 270 }
            .Where(bearing => Vector2.Dot(Edge(bearing), garuda) < 0f)
            .Where(bearing => Vector2.Distance(Edge(bearing), state.TitanPlacement.Position2) > 10f)
            .OrderByDescending(bearing => MathF.Round(Vector2.Distance(Edge(bearing), state.UltimaPlacement.Position2)))
            .First();
    }

    private static int NearestSafeBearing(int from, Func<Vector2, bool> safe) =>
        Enumerable.Range(0, MaxShiftDegrees)
            .SelectMany(shift => new[] { from + shift, from - shift })
            .First(bearing => safe(Edge(bearing)));

    private bool OutOfLandslidesAndDash(Vector2 spot) =>
        OutOfTitanLines(spot, Geometry.TitanLandslideOffsets)
        && !InLine(spot, state.IfritPlacement, CrimsonCycloneHalfWidth);

    private bool OutOfAwakenedLandslidesVentAndTornado(Vector2 spot) =>
        OutOfTitanLines(spot, Geometry.TitanLandslideAwakenOffsets)
        && Vector2.Distance(spot, state.UltimaPlacement.Position2) > CeruleumVentRadius + Margin
        && Vector2.Distance(spot, state.GarudaPlacement.Position2) > WickedTornadoRadius + 0.3f;

    private bool OutOfTitanLines(Vector2 spot, ReadOnlySpan<float> offsets)
    {
        foreach (var offset in offsets)
            if (InLine(spot, new Placement(state.TitanPlacement.Position, state.TitanPlacement.Rotation + offset), LandslideHalfWidth))
                return false;
        return true;
    }

    private static bool InLine(Vector2 spot, Placement from, float halfWidth)
    {
        var forward = new Vector2(MathF.Sin(from.Rotation), MathF.Cos(from.Rotation));
        var offset = spot - from.Position2;
        return Vector2.Dot(offset, forward) > -Margin
               && MathF.Abs(offset.X * forward.Y - offset.Y * forward.X) < halfWidth + Margin;
    }

    private static Vector2 Edge(int bearing) => Bearing(bearing, EdgeRadius);

    private static Vector2 Bearing(int degrees, float radius = 18f)
    {
        var (sin, cos) = MathF.SinCos(float.DegreesToRadians(degrees));
        return new(sin * radius, -cos * radius);
    }

    private static IAiMove EruptionBaiters(int bearing) => Spots(null, null, Bearing(bearing));

    private static IAiMove Split(Vector2 mainTank, Vector2 others) => Spots(mainTank, others, others);

    private static IAiMove Spots(Vector2? mainTank, Vector2? others, Vector2? eruptionBaiters) =>
        AiMove.Create(mainTank, others, others, others, others, others, eruptionBaiters, eruptionBaiters).NaturalOrder();
}
