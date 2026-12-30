using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P3Monitors;

public class TopP3MonitorsAi : IScenarioAi<TopP3MonitorsState>
{
    private const float DepartureSpread = 0.6f;

    private static readonly Sign[] MonitorSigns = [Sign.Bind1, Sign.Bind2, Sign.Bind3];
    private static readonly Sign[] OtherSigns = [Sign.Attack1, Sign.Attack2, Sign.Attack3, Sign.Attack4, Sign.Attack5];

    public virtual string Name => "Line up H1 R2 M1 MT OT M2 R1 H2; monitors 1 and 2 on Omega's side, 3 across from it";
    public virtual string Group => "NA";

    protected virtual IReadOnlyList<PartyRole> LineUpFromNorth =>
    [
        PartyRole.RegenHealer, PartyRole.CasterDps, PartyRole.MeleeDpsA, PartyRole.MainTank,
        PartyRole.OffTank, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.ShieldHealer,
    ];

    protected virtual bool MarksEveryone => true;

    protected TopP3MonitorsState State { get; private set; } = null!;
    protected bool OmegaFiresWest => State.OmegaSide == MonitorSide.Left;

    public void Run(TopP3MonitorsState s, SimWorld world)
    {
        State = s;
        var ai = new AiManager(world);
        var noise = world.Stream("top-p3-monitors-ai");
        var monitors = InOrder(monitors: true);
        var others = InOrder(monitors: false);

        ai.Move(1.3f, LineUpWestOfOmega, jitter: 0.2f);
        for (var i = 0; i < monitors.Count; i++)
        {
            var (role, spot, facing) = (monitors[i], MonitorSpots()[i], FacingToFireToward(MonitorTargetBearings()[i], s.Monitors[monitors[i]]));
            ai.Move(12f + noise.NextSingle() * DepartureSpread, () => AiMove.Single(role, spot), jitter: 0.2f, facing: facing);
        }
        for (var i = 0; i < others.Count; i++)
        {
            var (role, spot) = (others[i], OtherSpots()[i]);
            ai.Move(12.4f + noise.NextSingle() * DepartureSpread, () => AiMove.Single(role, spot), jitter: 0.2f);
        }
        ai.Move(21.1f, MainTankReturnsToOmega);
        ai.Move(24.2f, MainTankPullsOmegaNorth);

        if (!MarksEveryone) return;
        ai.Automarker(10.8f, () => monitors.Zip(MonitorSigns).Concat(others.Zip(OtherSigns)).ToDictionary(p => p.First, p => p.Second));
        ai.Automarker(20.4f, () => []);
    }

    protected virtual IAiMove LineUpWestOfOmega() => InLine(x: -12.8f, north: -9.8f, step: 2.8f);

    protected virtual IReadOnlyList<Vector2> MonitorSpots() => MirroredWhen(OmegaFiresWest, new(9.5f, -8.4f), new(9.5f, 8.4f), new(-9.9f, 11.6f));

    protected virtual IReadOnlyList<Vector2> OtherSpots()
        => MirroredWhen(OmegaFiresWest, new(-1.4f, -18.3f), new(-8f, -12f), new(-16.5f, -4.2f), new(-16.8f, 5f), new(-1.7f, 18.3f));

    protected virtual IReadOnlyList<float> MonitorTargetBearings() => [0f, 180f, OmegaFiresWest ? 90f : 270f];

    protected virtual List<PartyRole> InOrder(bool monitors) => LineUpFromNorth.Where(role => State.Monitors.ContainsKey(role) == monitors).ToList();

    protected IAiMove InLine(float x, float north, float step)
        => AiMove.Create(Enumerable.Range(0, 8).Select(i => (Vector2?)new Vector2(x, north + step * i)).ToArray())
            .Assignments(LineUpFromNorth.ToArray());

    protected static Vector2[] MirroredWhen(bool mirror, params Vector2[] spots)
        => spots.Select(spot => mirror ? spot with { X = -spot.X } : spot).ToArray();

    private static float FacingToFireToward(float target, MonitorSide side)
    {
        var facing = side == MonitorSide.Right ? target - 90f : target + 90f;
        return MathF.PI - facing * MathF.PI / 180f;
    }

    private static IAiMove MainTankReturnsToOmega() => AiMove.Single(PartyRole.MainTank, new(-1.5f, -11f));

    private static IAiMove MainTankPullsOmegaNorth() => AiMove.Single(PartyRole.MainTank, new(0f, -15.5f));
}
