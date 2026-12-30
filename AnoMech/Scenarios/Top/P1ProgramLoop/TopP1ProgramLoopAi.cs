using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Scenarios.Top.P1ProgramLoop;

public class TopP1ProgramLoopAi(bool automarkers = false) : IScenarioAi<TopP1ProgramLoopState>
{
    protected const float MeleeReach = 15f;
    private const float RimOfHitbox = 13f;
    private const float CarryUnderBeetle = 3f;
    private const float GrabOutsideOtherCarriers = 5f;
    private const float TowerOut = 12f;
    private const float SoakBesideCardinal = 1.2f;
    private const float WaitPastCardinal = 1.5f;
    private const float LookEvery = 0.25f;
    private const float LeaveAfterBlaster = 0.5f;
    private const float PullOutBeforeBlaster = 2.9f;
    private const float TetherClearance = 0.8f;
    private const float LongTether = 6f;

    private static readonly Vector2 Beetle = new(0.02f, 0.27f);
    private static readonly Vector2 BehindBeetle = Point(180f, 13.5f);
    private static readonly float[] Blasters = [28.56f, 37.52f, 46.49f, 55.44f];
    private static readonly int[] TetherNumbers = [3, 4, 1, 2];
    private static readonly PartyRole[] LeftParty = [PartyRole.RegenHealer, PartyRole.CasterDps, PartyRole.MeleeDpsA, PartyRole.MainTank];

    public virtual string Name => automarkers ? "Light parties, the one nearer the middle swaps (automarkers)" : "Light parties, the one nearer the middle swaps";
    public virtual string Group => "NA";

    protected TopP1ProgramLoopState state = null!;
    private SimWorld world = null!;
    private AiManager ai = null!;
    private readonly Dictionary<PartyRole, int> orders = new();

    protected virtual float PullBearing => 315f;

    protected virtual float HoldRadius(PartyRole role) => MeleeReach;

    protected virtual IReadOnlyList<PartyRole> ClockwiseFromNorth(int number)
    {
        var pair = state.WithNumber(number).OrderBy(NearnessToMiddle).ToList();
        return LeftParty.Contains(pair[0]) ? [pair[1], pair[0]] : pair;
    }

    private static int NearnessToMiddle(PartyRole role) => role switch
    {
        PartyRole.MainTank or PartyRole.OffTank => 3,
        PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => 2,
        PartyRole.PhysRangedDps or PartyRole.CasterDps => 1,
        _ => 0,
    };

    public void Run(TopP1ProgramLoopState s, SimWorld simWorld)
    {
        state = s;
        world = simWorld;
        ai = new AiManager(world);
        orders.Clear();

        ai.Move(0.3f, () => AiMove.All(BehindBeetle), jitter: 1f);
        world.Events.Add(3.2f, () => Walk(PartyRole.MainTank, [Point(PullBearing, 5.5f)]));
        world.Events.Add(10.32f, () => Walk(PartyRole.MainTank, Around(PartyRole.MainTank, BehindBeetle, RimOfHitbox)));
        world.Events.Add(15.32f, StepForwardForTheFirstTethers);
        for (var set = 0; set < Blasters.Length; set++)
            PlaySet(set, set == 0 ? 20.36f : Blasters[set - 1]);

        if (!automarkers) return;
        ai.Automarker(15.52f, () => Marks(set: 0));
        ai.Automarker(28.92f, () => Marks(set: 1));
        ai.Automarker(37.92f, () => Marks(set: 2));
        ai.Automarker(46.92f, () => Marks(set: 3));
        ai.Automarker(55.92f, () => new Dictionary<PartyRole, Sign>());
    }

    private void StepForwardForTheFirstTethers()
    {
        var pair = ClockwiseFromNorth(TetherNumbers[0]);
        Walk(pair[0], [Point(180f, 4.5f)], jitter: 0f);
        Walk(pair[1], [Point(180f, 6f)], jitter: 0f);
    }

    private void PlaySet(int set, float start)
    {
        var towers = state.Towers[set];
        var soakingNumber = set + 1;
        for (var i = 0; i < 2; i++)
        {
            TakeTether(start, set, i);
            var soak = Beside(towers, towers.Cardinals[i], SoakBesideCardinal, TowerOut);
            WalkAroundTethers(start + LeaveAfterBlaster, set, ClockwiseFromNorth(soakingNumber)[i], _ => soak);
        }
        foreach (var idle in Enumerable.Range(1, 4).Except([soakingNumber, TetherNumbers[set]]).SelectMany(ClockwiseFromNorth))
            WalkAroundTethers(start + LeaveAfterBlaster, set, idle, from => towers.Cardinals
                .Select(cardinal => Beside(towers, cardinal, -WaitPastCardinal, RimOfHitbox))
                .MinBy(spot => Vector2.Distance(spot, from)));
    }

    private void TakeTether(float from, int set, int i)
    {
        var takers = ClockwiseFromNorth(TetherNumbers[set]);
        var (taker, partner) = (takers[i], takers[1 - i]);
        var bearing = state.Towers[set].FreeCardinals[i] * 90f;
        var carrying = false;
        void Look()
        {
            if (Living(taker) is not { } member || world.Events.Elapsed > Blasters[set]) return;
            if (!HoldsTether(member))
            {
                carrying = false;
                if (HolderToRelieve(taker, set, i) is { } holder)
                {
                    var grab = Beetle + Vector2.Normalize(At(holder) - Beetle) * GrabOutsideOtherCarriers;
                    var partnerCarries = Living(partner) is { } other && HoldsTether(other);
                    Walk(taker, partnerCarries ? Around(taker, grab, GrabOutsideOtherCarriers) : [grab], jitter: 0f);
                }
            }
            else if (!carrying)
            {
                carrying = true;
                var arrives = Walk(taker, Around(taker, Point(bearing, CarryUnderBeetle), CarryUnderBeetle), jitter: 0f);
                world.Events.Add(MathF.Max(arrives, Blasters[set] - PullOutBeforeBlaster - world.Events.Elapsed), () =>
                {
                    if (carrying) Walk(taker, [Point(bearing, HoldRadius(taker))]);
                });
            }
            world.Events.Add(LookEvery, Look);
        }
        world.Events.Add(from, Look);
    }

    private SimCharacter? HolderToRelieve(PartyRole taker, int set, int i)
    {
        PartyRole? counterpart = set == 0 ? null : ClockwiseFromNorth(TetherNumbers[set - 1])[i];
        return PerRole.All.Except(state.WithNumber(TetherNumbers[set]))
            .Where(role => Living(role) is { } member && HoldsTether(member))
            .OrderByDescending(role => role == counterpart)
            .ThenBy(role => Vector2.Distance(At(role), At(taker)))
            .Select(Living)
            .FirstOrDefault();
    }

    private void WalkAroundTethers(float from, int set, PartyRole role, Func<Vector2, Vector2> destination)
    {
        Vector2? spot = null;
        void Look()
        {
            if (Living(role) is not { } member || world.Events.Elapsed > Blasters[set]) return;
            if (!HoldsTether(member))
            {
                spot ??= destination(At(member));
                var way = Around(role, spot.Value, RimOfHitbox);
                var clear = ClearOfTethers(At(member), way);
                Walk(role, way.GetRange(0, clear));
                if (clear == way.Count) return;
            }
            world.Events.Add(LookEvery, Look);
        }
        world.Events.Add(from, Look);
    }

    private int ClearOfTethers(Vector2 from, List<Vector2> way)
    {
        var holders = PerRole.All.Select(Living).OfType<SimCharacter>().Where(HoldsTether).Select(At)
            .Where(holder => Vector2.Distance(holder, Beetle) > LongTether).ToList();
        return way.Prepend(from).Zip(way).TakeWhile(leg => Enumerable.Range(0, 11)
            .Select(k => Vector2.Lerp(leg.First, leg.Second, k / 10f))
            .All(step => holders.All(holder => DistanceToSegment(step, Beetle, holder) >= TetherClearance))).Count();
    }

    private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        var along = Math.Clamp(Vector2.Dot(point - a, b - a) / (b - a).LengthSquared(), 0f, 1f);
        return Vector2.Distance(point, Vector2.Lerp(a, b, along));
    }

    private float Walk(PartyRole role, IReadOnlyList<Vector2> way, float jitter = 0.3f)
    {
        var order = orders[role] = orders.GetValueOrDefault(role) + 1;
        var from = At(role);
        var after = 0f;
        foreach (var spot in way)
        {
            world.Events.Add(after, () =>
            {
                if (orders[role] == order) ai.Move(0f, () => AiMove.Single(role, spot), jitter);
            });
            after += Vector2.Distance(from, spot) / AiManager.RunSpeed;
            from = spot;
        }
        return after;
    }

    private List<Vector2> Around(PartyRole role, Vector2 to, float radius)
    {
        var start = Bearing(At(role));
        var turn = ((Bearing(to) - start) % 360f + 540f) % 360f - 180f;
        var steps = (int)MathF.Ceiling(MathF.Abs(turn) / 30f);
        return [.. Enumerable.Range(1, Math.Max(0, steps - 1)).Select(k => Point(start + turn * k / steps, radius)), to];
    }

    private static Vector2 Point(float bearing, float radius)
    {
        var (sin, cos) = MathF.SinCos(bearing * MathF.PI / 180f);
        return new Vector2(sin, -cos) * radius;
    }

    private static float Bearing(Vector2 at) => MathF.Atan2(at.X, -at.Y) * 180f / MathF.PI;

    private static Vector2 Beside(LoopTowers towers, int cardinal, float towardTower, float radius)
    {
        var spot = Direction.Cardinal[cardinal].Apply(new Vector3(towers.Clockwise ? towardTower : -towardTower, 0f, -radius));
        return new Vector2(spot.X, spot.Z);
    }

    private SimCharacter? Living(PartyRole role) => world.Party.Get(role) is { } member && member.IsAlive() ? member : null;

    private static bool HoldsTether(SimCharacter member) => member.HasTetherInSlot0(TetherId.PassableTether);

    private Vector2 At(PartyRole role) => world.Party.Get(role) is { } member ? At(member) : Vector2.Zero;

    private static Vector2 At(SimCharacter member) => new(member.Position.X, member.Position.Z);

    private Dictionary<PartyRole, Sign> Marks(int set)
    {
        var towers = InMarkerOrder(set + 1);
        var tethers = InMarkerOrder(TetherNumbers[set]);
        return new Dictionary<PartyRole, Sign>
        {
            [towers[0]] = Sign.Attack1,
            [towers[1]] = Sign.Attack2,
            [tethers[0]] = Sign.Ignore1,
            [tethers[1]] = Sign.Ignore2,
        };
    }

    private List<PartyRole> InMarkerOrder(int number) => state.WithNumber(number).OrderBy(role => Array.IndexOf(MarkerOrder, role)).ToList();

    private static readonly PartyRole[] MarkerOrder =
    [
        PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.MainTank, PartyRole.OffTank,
        PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.RegenHealer, PartyRole.ShieldHealer,
    ];
}
