using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopCompass;

namespace AnoMech.Scenarios.Top.P6AlphaOmega;

public class TopP6AlphaOmegaAi : IScenarioAi<TopP6AlphaOmegaState>
{
    public virtual string Name => "NAUR";
    public virtual string Group => "NA";

    private static readonly PartyRole[] NonTanks = [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
    private static readonly PartyRole[] Everyone = [MainTank, .. NonTanks, OffTank];

    protected const float SouthWest = 225f;
    private const float TankRing = 7f;
    private const float PartyRing = 12f;
    private const float AutoAttackBaitRing = 15.5f;
    private const float ProteanRing = 11.5f;

    protected virtual IReadOnlyDictionary<PartyRole, float> ClockBearings { get; } = new Dictionary<PartyRole, float>
    {
        [MainTank] = 0f, [PhysRangedDps] = 45f, [ShieldHealer] = 90f, [MeleeDpsB] = 135f,
        [OffTank] = 180f, [MeleeDpsA] = 225f, [RegenHealer] = 270f, [CasterDps] = 315f,
    };

    protected virtual PartyRole[] TankLimitBreaks => [MainTank, OffTank, MainTank];
    protected virtual PartyRole[] HealerLimitBreaks => [RegenHealer, ShieldHealer];
    protected virtual PartyRole[] WaveCannonInvulnerabilities => [OffTank, MainTank];
    protected virtual (PartyRole Healer, float Time, float Radius)[] HealersSteppingIn => [(RegenHealer, 184.5f, 5.6f), (ShieldHealer, 191.1f, 5.6f)];

    protected virtual float SecondArrowCornerFromTheMarker => 45f;

    protected virtual float WalkStartsBehindFirstExaflare => 45f;
    protected virtual (float Radius, float Along)[] PuddleWalk => [(0f, 0f), (6.5f, 0f), (15.5f, 5f), (17f, 33f), (16f, 68f), (15f, 103f)];

    protected virtual IReadOnlyDictionary<PartyRole, Vector2> MeteorSpots { get; } = new Dictionary<PartyRole, Vector2>
    {
        [PhysRangedDps] = new(0f, -15.5f), [MainTank] = new(10f, -10f), [ShieldHealer] = new(14f, 0f), [MeleeDpsB] = new(10f, 10f),
        [OffTank] = new(0f, 14f), [MeleeDpsA] = new(-10.5f, 10.5f), [RegenHealer] = new(-12f, 0f), [CasterDps] = new(-10.5f, -10.5f),
    };

    private TopP6AlphaOmegaState state = null!;
    private SimWorld world = null!;
    private AiManager ai = null!;

    public void Run(TopP6AlphaOmegaState state, SimWorld world)
    {
        this.state = state;
        this.world = world;
        ai = new AiManager(world);
        world.Events.StartingAt(state.StartsAt, () =>
        {
            GatherForTheStart(state.StartsAt + 0.5f);
            LimitBreak(8.73f, TankLimitBreaks[0]);
            DodgeCosmoArrowInTheCorner(21.57f, state.ArrowsInFirst[0]);
            BaitAutoAttacks(45.8f, OffTankDiveBearing(SouthWest) + 20f);
            WalkThePuddles(55.70f, state.Exaflares[0]);
            TakeProteansAfterThePuddles(76.1f);
            LineUpForTheWildCharge(83.6f, 84.6f, WaveCannonInvulnerabilities[0]);
            BaitAutoAttacks(91.3f, 138f);
            DodgeCosmoArrowOnTheClock(98.57f, state.ArrowsInFirst[1]);
            LineUpForTheWildCharge(117.97f, 119.1f, WaveCannonInvulnerabilities[1]);
            BaitAutoAttacks(125.3f, 138f);
            WalkThePuddles(132.37f, state.Exaflares[1]);
            TakeCosmoDiveAfterThePuddles();
            TakeCosmoMeteor();
            LimitBreak(209.28f, TankLimitBreaks[1]);
            LimitBreak(215.42f, HealerLimitBreaks[0]);
            LimitBreak(225.09f, TankLimitBreaks[2]);
            LimitBreak(231.20f, HealerLimitBreaks[1]);
            LimitBreak(253.12f, MeleeDpsA, AlphaOmega);
        });
    }

    private void GatherForTheStart(float time)
    {
        Go(time, Everyone, state.Start switch
        {
            AlphaOmegaStart.WaveCannon1 => ClockSpot,
            AlphaOmegaStart.MagicNumber => UnderAlphaOmega,
            _ => OpeningSpot,
        });
    }

    private static Vector2 OpeningSpot(PartyRole role) => role switch
    {
        MainTank => new(0f, -7.5f),
        OffTank => Point(AutoAttackBaitRing, 133f),
        _ => InTheCorner(role, 7.5f),
    };

    private static Vector2 InTheCorner(PartyRole role, float outward)
        => new Vector2(-outward, outward) + new Vector2(0.1f, 0.1f) * (Array.IndexOf(Everyone, role) - 3.5f);

    private static readonly float[] ArrowPulses = [7.97f, 10.06f, 12.07f, 14.07f, 16.08f, 18.08f];

    private void DodgeCosmoArrowInTheCorner(float cast, bool inFirst)
    {
        foreach (var (time, outward) in CornerSteps(cast, inFirst)) Go(time, Everyone, role => InTheCorner(role, outward));
        Go(cast + ArrowPulses[inFirst ? 5 : 4] + 1.6f, TankSpots.Keys, role => Point(TankRing, SouthWest + TankSpots[role]));
    }

    private static (float Time, float Outward)[] CornerSteps(float cast, bool inFirst)
        => inFirst
            ? [(cast + 1.3f, 6.5f), (cast + ArrowPulses[0] + 0.4f, 3.5f), (cast + ArrowPulses[2] + 0.35f, 11.5f), (cast + ArrowPulses[5] + 0.4f, 8.5f)]
            : [(cast + 1.3f, 8.5f), (cast + ArrowPulses[0] + 0.4f, 11.5f), (cast + ArrowPulses[2] + 0.4f, 8.5f), (cast + ArrowPulses[3] + 0.4f, 11.5f), (cast + ArrowPulses[4] + 0.4f, 8.5f)];

    private static readonly Dictionary<PartyRole, float> TankSpots = new() { [MainTank] = 135f, [OffTank] = 235f };

    private static float OffTankDiveBearing(float partyBearing) => partyBearing + TankSpots[OffTank];

    private void BaitAutoAttacks(float time, float offTankBearing)
    {
        Go(time, [MainTank], _ => new(0f, -6.5f));
        Go(time + 0.5f, [OffTank], _ => Point(AutoAttackBaitRing, offTankBearing));
    }

    private float WalkBearing(ExaflareSweep sweep, float along)
        => 45f * sweep.First.Index() + sweep.Turn * (along - WalkStartsBehindFirstExaflare);

    private void WalkThePuddles(float cast, ExaflareSweep sweep)
    {
        for (var puddle = 0; puddle < PuddleWalk.Length; puddle++)
        {
            var (radius, along) = PuddleWalk[puddle];
            var centre = Point(radius, WalkBearing(sweep, along));
            Go(puddle == 0 ? cast + 1.5f : cast + 8.378f + 2.005f * puddle, Everyone, role => Huddled(role, centre, 0.6f));
        }
    }

    private static Vector2 Huddled(PartyRole role, Vector2 centre, float radius) => centre + Point(radius, 45f * (int)role);

    private static Vector2 UnderAlphaOmega(PartyRole role) => Huddled(role, Vector2.Zero, 2.5f);

    private Vector2 ClockSpot(PartyRole role) => Point(TankRing, ClockBearings[role]);

    private void TakeProteansAfterThePuddles(float time)
    {
        Go(time, Everyone, ClockSpot);
        Go(time + 2.8f, Everyone, role => Point(ProteanRing, ClockBearings[role]));
    }

    private void LineUpForTheWildCharge(float invulnerability, float time, PartyRole front)
    {
        ai.Invulnerability(invulnerability, [front]);
        Go(time, Everyone, role => role == front ? new(0f, 5.4f)
            : role is MainTank or OffTank ? new(0f, 7f)
            : new(0.4f * (Array.IndexOf(NonTanks, role) % 3 - 1), 9.3f + 0.35f * Array.IndexOf(NonTanks, role)));
    }

    private void DodgeCosmoArrowOnTheClock(float cast, bool inFirst)
    {
        foreach (var role in Everyone)
        {
            var bearing = ClockBearings[role];
            var isOnACorner = bearing % 90f != 0f;
            var corner = Point(MathF.Sqrt(2f), isOnACorner ? bearing : bearing + SecondArrowCornerFromTheMarker);
            var side = Point(1f, bearing);
            var outward = new Vector2(MathF.Round(side.X), MathF.Round(side.Y));
            var beside = corner - outward;
            var steps = isOnACorner ? OnTheCorner(corner) : BesideTheMarker(corner, outward, beside);
            foreach (var (time, spot) in steps) Go(time, [role], _ => spot);
        }

        (float, Vector2)[] OnTheCorner(Vector2 corner)
        {
            var steps = CornerSteps(cast, inFirst).Select(step => (step.Time, corner * step.Outward)).ToArray();
            if (!inFirst) steps[^1] = (cast + 17.49f, corner * 8f);
            return steps;
        }

        (float, Vector2)[] BesideTheMarker(Vector2 corner, Vector2 outward, Vector2 beside)
            => inFirst
                ?
                [
                    (cast + 1.3f, beside * 6.5f + outward * 7f), (cast + ArrowPulses[0] + 0.4f, corner * 3.5f),
                    (cast + ArrowPulses[2] + 0.35f, beside * 6f + outward * 12f), (cast + ArrowPulses[4] + 0.4f, outward * 13.5f),
                    (cast + ArrowPulses[5] + 0.4f, outward * 8.5f),
                ]
                :
                [
                    (cast + 1.3f, beside * 7f + outward * 8f), (cast + ArrowPulses[0] + 0.4f, corner * 11.5f),
                    (cast + ArrowPulses[2] + 0.4f, beside * 5.5f + outward * 9f), (cast + ArrowPulses[3] + 0.4f, outward * 12f),
                    (cast + 17.49f, outward * 8f),
                ];
    }

    private void TakeCosmoDiveAfterThePuddles()
    {
        var party = WalkBearing(state.Exaflares[1], PuddleWalk[^1].Along + 45f);
        Go(152.8f, Everyone, role => TankSpots.TryGetValue(role, out var side) ? Point(TankRing, party + side) : Huddled(role, Point(PartyRing, party), 0.7f));
        Go(159.6f, [MainTank], _ => Point(6.5f, party + 180f));
        Go(160.1f, [OffTank], _ => Point(AutoAttackBaitRing, OffTankDiveBearing(party) + 20f));
        LimitBreak(156.38f, MeleeDpsA, AlphaOmega);
        LimitBreak(165.74f, MeleeDpsB, AlphaOmega);
    }

    private void TakeCosmoMeteor()
    {
        Go(174f, Everyone, role => Huddled(role, Vector2.Zero, 0.7f));
        Go(178.1f, Everyone, role => MeteorSpots[role]);
        LimitBreak(180.65f, CasterDps, () => Vector3.Zero);
        foreach (var (healer, time, radius) in HealersSteppingIn) Go(time, [healer], _ => Vector2.Normalize(MeteorSpots[healer]) * radius);
        LimitBreak(190f, PhysRangedDps, AlphaOmega);
        SplitFlaresFromTheStack(193.8f);
        Go(201.8f, Everyone, UnderAlphaOmega);
    }

    private void SplitFlaresFromTheStack(float time)
    {
        var rangedHasAFlare = state.FlareTargets.Contains(PhysRangedDps);
        var stack = rangedHasAFlare ? 180f : 0f;
        var free = new[] { 90f, 180f, 270f }.Select(turn => (stack + turn) % 360f).Where(marker => marker != 0f).ToList();
        var flares = state.FlareTargets.Where(role => role != PhysRangedDps)
            .OrderBy(role => (Bearing(MeteorSpots[role]) - stack + 720f) % 360f).ToList();
        Go(time, flares, role => Point(18f, free[flares.IndexOf(role)]));
        Go(time, Everyone.Where(role => role != PhysRangedDps && !flares.Contains(role)), role => Huddled(role, Point(14.5f, stack), 0.8f));
    }

    private void Go(float time, IEnumerable<PartyRole> roles, Func<PartyRole, Vector2> spot)
        => ai.Move(time, () => AiMove.Create(PerRole.All.Select(role => roles.Contains(role) ? spot(role) : (Vector2?)null).ToArray()).NaturalOrder(), jitter: 0.15f);

    private const float LongestWaitForTheGauge = 12f;
    private const float GaugeCheckEvery = 0.1f;

    private void LimitBreak(float time, PartyRole role, Func<CastTarget>? target = null)
        => world.Events.Add(time, () => PressOnceTheGaugeIsFull(role, target, LongestWaitForTheGauge));

    private void PressOnceTheGaugeIsFull(PartyRole role, Func<CastTarget>? target, float patience)
    {
        if (world.Party.LimitBreak.FilledBars == 3) world.Party.UseLimitBreak3(role, target?.Invoke() ?? default);
        else if (patience > 0f) world.Events.Add(GaugeCheckEvery, () => PressOnceTheGaugeIsFull(role, target, patience - GaugeCheckEvery));
    }

    private CastTarget AlphaOmega()
        => world.Children.OfType<SimEnemy>().FirstOrDefault(enemy => enemy.BNpcBaseId == TopConstants.BNpcBaseId.AlphaOmega);
}
