using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr.P7ExaflaresEdge;

public sealed class DsrP7ExaflaresEdgeTwAi : IScenarioAi<DsrP7ExaflaresEdgeState>
{
    public string Name => "Tuufless: in or out south-east of Thordan, into the exaflare at his back, then straight back once it rolls";
    public string Group => "TW";

    private const float StackSpread = 0.3f;
    private const float Jitter = 0.05f;
    private const float WaitBearingFromBack = -MathF.PI / 3f;
    private const float OutOfFlamesRadius = 9.5f;
    private const float InsideIceRadius = 6f;
    private const float ExaflareRadius = 8f;
    private const float StraightBackRadius = 13f;

    public void Run(DsrP7ExaflaresEdgeState state, SimWorld world)
    {
        var ai = new AiManager(world);

        ai.Move(0.5f, () => StackAt(WaitBearingFromBack, state.FlamesOfAscalon ? OutOfFlamesRadius : InsideIceRadius), jitter: Jitter);
        ai.Move(9.15f, () => StackAt(0f, ExaflareRadius), jitter: Jitter, arrivalTime: 10.75f);
        ai.Move(10.9f, () => StackAt(0f, StraightBackRadius), jitter: Jitter);
    }

    private static IAiMove StackAt(float bearingFromBack, float radius)
    {
        var centre = DsrP7ExaflaresEdgeState.ThordanFacing.Flip().RotateRad(bearingFromBack).Apply(new Vector3(0f, 0f, -radius));
        return AiMove.Create(Enumerable.Range(0, 8)
            .Select(slot => (Vector2?)(new Vector2(centre.X, centre.Z) + new Vector2(MathF.Cos(slot * MathF.PI / 4f), MathF.Sin(slot * MathF.PI / 4f)) * StackSpread))
            .ToArray()).NaturalOrder();
    }
}
