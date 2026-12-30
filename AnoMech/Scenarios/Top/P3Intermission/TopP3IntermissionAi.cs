using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P3Intermission;

public class TopP3IntermissionAi : IScenarioAi<TopP3IntermissionState>
{
    private const float Wall = 19f;
    private const float UnderTheOuterRing = 15.4f;
    private const float BesideTheHand = 38f;
    private const float InsideTheHand = 14f;
    private const float InTheBlownHand = 16.2f;
    private const float BesideThePartner = 0.5f;
    private const float ClockRadius = 10f;
    private const float DepartureSpread = 0.5f;

    private static readonly PartyRole[] Conga =
    [
        PartyRole.RegenHealer, PartyRole.CasterDps, PartyRole.MeleeDpsA, PartyRole.MainTank,
        PartyRole.OffTank, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.ShieldHealer,
    ];

    public virtual string Name => "Line up H1 R2 M1 MT OT M2 R1 H2 for the order; spreads W NW NE E, stacks SW SE";
    public virtual string Group => "NA";

    protected virtual IReadOnlyList<float> SpreadHomes => [270f, 330f, 30f, 90f];
    protected virtual IReadOnlyList<float> PairHomes => [204f, 156f];
    protected virtual IReadOnlyList<PartyRole> ClockwiseFromNorth =>
    [
        PartyRole.MainTank, PartyRole.PhysRangedDps, PartyRole.ShieldHealer, PartyRole.MeleeDpsB,
        PartyRole.OffTank, PartyRole.MeleeDpsA, PartyRole.RegenHealer, PartyRole.CasterDps,
    ];

    private readonly record struct Plan(PartyRole Role, float Home, float Edge, float Tuck, float TuckRadius);

    private TopP3IntermissionState state = null!;
    private AiManager ai = null!;
    private Rng noise = null!;
    private readonly Dictionary<PartyRole, Vector2> planned = [];

    public void Run(TopP3IntermissionState s, SimWorld world)
    {
        state = s;
        ai = new AiManager(world);
        noise = world.Stream("top-p3-intermission-ai");
        planned.Clear();

        foreach (var role in PerRole.All) WaitForTheDebuffs(0.8f, role);
        foreach (var plan in Plans())
        {
            var home = HeadHomeToTheWall(Departure(plan.Role) + Stagger(), plan);
            StandBesideTheFirstHand(MathF.Max(14.7f, home), plan);
            StepInUnderTheOuterRing(19.8f, plan);
            StepBackToTheWall(22.1f, plan);
            TuckIntoTheBlownHand(27.6f, plan);
            StepInFromTheHands(30.4f + Stagger(), plan);
            CrossToTheHelloWorldClockSpot(31.7f + Stagger(), plan);
        }
        ai.Automarker(10.5f, MarkEveryone);
        ai.Automarker(29.5f, () => []);
    }

    protected virtual Vector2 WaitingSpot(PartyRole role) => new((Array.IndexOf(Conga, role) - 3.5f) * 2.6f, 10.8f);

    protected virtual float Departure(PartyRole role)
        => state.SpreadRoles.Contains(role) ? 11.3f : state.StackRoles.Contains(role) ? 13.4f : 15.2f;

    protected virtual IEnumerable<PartyRole> Numbered(IEnumerable<PartyRole> sameDebuff) => sameDebuff.OrderBy(role => Array.IndexOf(Conga, role));

    private Dictionary<PartyRole, Sign> MarkEveryone()
    {
        Sign[] signs = [Sign.Attack1, Sign.Attack2, Sign.Attack3, Sign.Attack4, Sign.Bind1, Sign.Bind2, Sign.Ignore1, Sign.Ignore2];
        return Numbered(state.SpreadRoles).Concat(Numbered(state.StackRoles)).Concat(Numbered(state.UnmarkedRoles))
            .Zip(signs)
            .ToDictionary(p => p.First, p => p.Second);
    }

    private IEnumerable<Plan> Plans()
        => Numbered(state.SpreadRoles).Zip(SpreadHomes, (role, home) => PlanFor(role, home, InTheBlownHand))
            .Concat(Numbered(state.StackRoles).Zip(PairHomes, (role, home) => PlanFor(role, home, InTheBlownHand)))
            .Concat(Numbered(state.UnmarkedRoles).Zip(PairHomes, (role, home) => PlanFor(role, home, InTheBlownHand - BesideThePartner)));

    private Plan PlanFor(PartyRole role, float home, float tuckRadius)
    {
        var hand = state.SetSpots(0).Select(TopP3IntermissionState.SpotBearing).MinBy(bearing => MathF.Abs(TopCompass.Turn(bearing, home)));
        var side = MathF.Sign(TopCompass.Turn(hand, home));
        return new Plan(role, home, hand + side * BesideTheHand, hand + side * InsideTheHand, tuckRadius);
    }

    private void WaitForTheDebuffs(float time, PartyRole role)
    {
        planned[role] = WaitingSpot(role);
        ai.Move(time, () => AiMove.Single(role, WaitingSpot(role)));
    }

    private float HeadHomeToTheWall(float time, Plan plan) => GoAlong(time, plan.Role, [TopCompass.Point(Wall, plan.Home)], 0.2f);

    private void StandBesideTheFirstHand(float time, Plan plan) => GoAlong(time, plan.Role, Arc(Wall, plan.Home, plan.Edge));

    private void StepInUnderTheOuterRing(float time, Plan plan) => GoAlong(time, plan.Role, [TopCompass.Point(UnderTheOuterRing, plan.Edge)]);

    private void StepBackToTheWall(float time, Plan plan) => GoAlong(time, plan.Role, [TopCompass.Point(Wall, plan.Edge)]);

    private void TuckIntoTheBlownHand(float time, Plan plan) => GoAlong(time, plan.Role, [TopCompass.Point(plan.TuckRadius, plan.Tuck)]);

    private void StepInFromTheHands(float time, Plan plan) => GoAlong(time, plan.Role, [TopCompass.Point(ClockRadius, plan.Tuck)], 0.2f);

    private void CrossToTheHelloWorldClockSpot(float time, Plan plan)
        => GoAlong(time, plan.Role, [TopCompass.Point(ClockRadius, 45f * ClockwiseFromNorth.ToList().IndexOf(plan.Role))], 0.2f);

    private float Stagger() => noise.NextSingle() * DepartureSpread;

    private float GoAlong(float time, PartyRole role, IEnumerable<Vector2> waypoints, float jitter = 0f)
    {
        foreach (var waypoint in waypoints)
        {
            ai.Move(time, () => AiMove.Single(role, waypoint), jitter);
            time += Vector2.Distance(planned[role], waypoint) / AiManager.RunSpeed + 0.05f;
            planned[role] = waypoint;
        }
        return time;
    }

    private static IEnumerable<Vector2> Arc(float radius, float from, float to)
    {
        var turn = TopCompass.Turn(from, to);
        var steps = Math.Max(1, (int)MathF.Ceiling(MathF.Abs(turn) / 20f));
        return Enumerable.Range(1, steps).Select(i => TopCompass.Point(radius, from + turn * i / steps));
    }
}
