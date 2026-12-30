using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using static AnoMech.Scenarios.Tea.TeaConstants;

namespace AnoMech.Scenarios.Tea.P2BjCc;

// Walks the bots to their spots without a nisi touching anyone it isn't meant for: each looks a
// second ahead and turns off its straight line, to the right first, when that would bring it too
// close to someone with another nisi. A strat's Tick has to call this one's.
internal sealed class NisiWalk(SimWorld world)
{
    // Two hitboxes touch at 1y.
    private const float Clearance = 1.6f;
    private const float LookAhead = 1.2f;
    private const float LookStep = 0.1f;
    private const float SteerEvery = 0.1f;
    private const float Jitter = 0.2f;
    private const float Arrived = 0.1f;
    private const float InsideTheWall = 19.2f;
    private static readonly float[] Turns = [0f, 20f, -20f, 40f, -40f, 60f, -60f, 80f, -80f, 100f, -100f, 125f, -125f, 150f, -150f, 180f];

    private readonly Walker[] walkers = PerRole.All.Select(_ => new Walker()).ToArray();
    private readonly List<(Vector2 At, float Radius, float From, float Until)> shunned = [];
    private float steeredAt;

    private sealed class Walker
    {
        public Queue<Vector2> Spots { get; } = [];
        public bool Sprint { get; set; }
        public (PartyRole Partner, float Until)? Pass { get; set; }
        public Vector2 LastAt { get; set; }
        public Vector2 Velocity { get; set; }
        public Vector2? HeadedFor { get; set; }
    }

    // Each role `spotsOf` gives spots for walks through them in order, within `spread` seconds of `time`.
    public void Move(float time, Func<PartyRole, Vector2[]?> spotsOf, float spread = 0.4f, bool sprint = false)
        => world.Events.Add(time, () =>
        {
            foreach (var role in PerRole.All)
                world.Events.Add(world.Stream("ai-jitter").NextSingle() * spread, () => Go(role, spotsOf(role), sprint));
        });

    public void Move(float time, PartyRole role, Func<Vector2> spotOf, float spread = 0.4f, bool sprint = false)
        => Move(time, r => r == role ? [spotOf()] : null, spread, sprint);

    // From `time` until both share a nisi, or `until` when they never do, `role` walks onto
    // `partnerOf(role)`; then on to its own spot.
    public void Pass(float time, PartyRole role, Func<PartyRole?> partnerOf, float until, float spread = 0.4f)
        => world.Events.Add(time + world.Stream("ai-jitter").NextSingle() * spread, () => walkers[(int)role].Pass = partnerOf() is { } partner ? (partner, until) : null);

    public void Shun(Vector2 at, float radius, float from, float until) => shunned.Add((at, radius, from, until));

    private void Go(PartyRole role, Vector2[]? spots, bool sprint)
    {
        if (spots is null || Living(role) is not { } member) return;
        var walker = walkers[(int)role];
        walker.Spots.Clear();
        foreach (var spot in spots) walker.Spots.Enqueue(spot + RandomOffset());
        if (sprint && !walker.Sprint) (member as ISimPartyMember)?.UseAction(JobActions.Sprint);
        walker.Sprint = sprint;
        walker.HeadedFor = null;
    }

    private Vector2 RandomOffset()
    {
        var rng = world.Stream("ai-jitter");
        var angle = rng.NextSingle() * 2f * MathF.PI;
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * Jitter * MathF.Sqrt(rng.NextSingle());
    }

    public void Tick()
    {
        var now = world.Events.Elapsed;
        if (now < steeredAt + SteerEvery) return;
        foreach (var role in PerRole.All)
            if (Living(role) is { } member)
            {
                var walker = walkers[(int)role];
                walker.Velocity = (At(member) - walker.LastAt) / (now - steeredAt);
                walker.LastAt = At(member);
            }
        steeredAt = now;
        foreach (var role in PerRole.All)
            if (Living(role) is { } member) Steer(role, member, walkers[(int)role], now);
    }

    private void Steer(PartyRole role, SimCharacter member, Walker walker, float now)
    {
        var at = At(member);
        PartyRole? partner = null;
        if (walker.Pass is { } pass)
        {
            if (now >= pass.Until || Living(pass.Partner) is not { } receiver || SharesNisi(member, receiver)) walker.Pass = null;
            else partner = pass.Partner;
        }
        while (walker.Spots.Count > 1 && Vector2.Distance(at, walker.Spots.Peek()) < 0.7f) walker.Spots.Dequeue();
        if ((partner is { } onto ? At(Living(onto)!) : walker.Spots.TryPeek(out var spot) ? spot : (Vector2?)null) is not { } goal) return;
        if (Vector2.Distance(at, goal) < Arrived) return;

        var others = PerRole.All.Where(r => r != role && r != partner && walkers[(int)r].Pass?.Partner != role && Living(r) is not null && MustNotTouch(role, r))
            .Select(PathOf).ToList();
        var step = MathF.Min(SpeedOf(walker) * LookAhead, Vector2.Distance(at, goal));
        var (best, narrowest) = (at, NarrowestGap(at, at, 0f, others, now));
        foreach (var turn in Turns)
        {
            if (narrowest >= Clearance && best != at) break;
            var towards = turn == 0f ? goal : at + Rotate(Vector2.Normalize(goal - at), turn) * step;
            var gap = NarrowestGap(at, towards, SpeedOf(walker), others, now);
            if (gap >= Clearance || gap > narrowest) (best, narrowest) = (towards, gap);
        }
        if (walker.HeadedFor is { } heading && Vector2.Distance(heading, best) < 0.1f) return;
        walker.HeadedFor = best;
        if (best == at) member.StopMoving();
        else member.MoveTo(new Vector3(best.X, 0f, best.Y), SpeedOf(walker));
    }

    // Two with the same nisi may, while neither is about to run out; so may two without one, until
    // either is on their way to get one.
    private bool MustNotTouch(PartyRole a, PartyRole b)
    {
        var nisi = TeaP2BjCcScenario.NisiOf(Living(a)!);
        if (nisi != TeaP2BjCcScenario.NisiOf(Living(b)!)) return true;
        return nisi is { } shared
            ? RunsOutSoon(Living(a)!, shared) || RunsOutSoon(Living(b)!, shared)
            : walkers[(int)a].Pass is not null || walkers[(int)b].Pass is not null;
    }

    private static bool RunsOutSoon(SimCharacter member, NisiLetter nisi)
        => member.FindStatus(StatusId.FinalDecreeNisi[(int)nisi]) is { RemainingTime: < 3f };

    private static float SpeedOf(Walker walker) => walker.Sprint ? AiManager.SprintSpeed : AiManager.RunSpeed;

    // Where someone will be: walking on to where they are headed, or for a player still going the way they are.
    private Func<float, Vector2> PathOf(PartyRole role)
    {
        var member = Living(role)!;
        var at = At(member);
        var walker = walkers[(int)role];
        if (member.MoveDestination is not { } destination) return t => at + walker.Velocity * MathF.Min(t, 0.5f);
        var end = new Vector2(destination.X, destination.Z);
        return t => Walked(at, end, SpeedOf(walker) * t);
    }

    private static Vector2 Walked(Vector2 from, Vector2 to, float distance)
        => Vector2.Distance(from, to) is var whole && whole <= distance ? to : from + (to - from) / whole * distance;

    // How close the walk comes to anyone; the edge of a shunned circle counts as Clearance.
    private float NarrowestGap(Vector2 at, Vector2 towards, float speed, List<Func<float, Vector2>> others, float now)
    {
        var narrowest = float.MaxValue;
        for (var t = LookStep; t <= LookAhead; t += LookStep)
        {
            var next = Walked(at, towards, speed * t);
            if (next.Length() > InsideTheWall && next.Length() > at.Length()) return float.MinValue;
            foreach (var other in others) narrowest = MathF.Min(narrowest, Vector2.Distance(other(t), next));
            foreach (var (centre, radius, _, _) in shunned.Where(s => now + t >= s.From && now + t < s.Until))
                narrowest = MathF.Min(narrowest, Vector2.Distance(centre, next) - radius + Clearance);
        }
        return narrowest;
    }

    private static bool SharesNisi(SimCharacter a, SimCharacter b)
        => TeaP2BjCcScenario.NisiOf(a) is { } nisi && nisi == TeaP2BjCcScenario.NisiOf(b);

    private SimCharacter? Living(PartyRole role) => world.Party.Get(role) is { } member && member.IsAlive() ? member : null;

    private static Vector2 At(SimCharacter member) => new(member.Position.X, member.Position.Z);

    private static Vector2 Rotate(Vector2 v, float degrees)
    {
        var (sin, cos) = MathF.SinCos(float.DegreesToRadians(degrees));
        return new(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }
}
