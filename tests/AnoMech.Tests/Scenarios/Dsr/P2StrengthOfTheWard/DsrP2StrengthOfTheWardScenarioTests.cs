using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P2StrengthOfTheWard;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;
using ActionId = AnoMech.Scenarios.Dsr.DsrConstants.ActionId;

namespace AnoMech.Tests;

// Every roll that matters is pinned: the north-south line safe, Guerrique 7y north, Thordan leaping
// north; H1, M1 and R1 take the blue markers, H2, M2 and R2 stack.
//
//   18.35  Spiral Thrust, 16y-wide lines, and Heavy Impact's 6y circle at (0,-7). The MT group is at
//          the north end: MT (0,-19.6), H1 (0,-13.4), R1 (-5.7,-18.8), M1 (5.7,-18.8).
//   18.82  Lightning Storm, 5y on everyone.
//   20.55, 22.41, 24.29, 26.16  Heavy Impact's rings, 6y wider each time.
//   23.42  Mercy's directions are taken; the cones hit at 25.0. The groups bait 3y north and south.
//   34.42  Dimensional Collapse. 34.78 Skyward Leaps at (-19.6,1.6), (0,20.2) and (19.6,1.6).
//   35.11  Holy Shield Bash from (-8.7,5) to the MT at (4.8,-18.9) and from (8.7,5) to the OT at
//          (-4.8,-18.9). 35.16 Dragon's Rage on the stack at (0,-19.8).
//   38.16  Holy Bladedance starts, north from 5y short of each tank. 38.2 the towers.
//
// A run pauses 5s after its first death.
public class DsrP2StrengthOfTheWardScenarioTests
{
    private static NegativeRun<DsrP2StrengthOfTheWardScenario> Strength(PartyRole player)
        => Negative<DsrP2StrengthOfTheWardScenario>(player)
            .Overrides<DsrP2StrengthOfTheWardStateOverrides>(Pin);

    private static void Pin(DsrP2StrengthOfTheWardStateOverrides o)
    {
        o.SafeLine = Direction.N;
        o.Guerrique = Direction.N;
        o.Thordan = Direction.N;
        foreach (var role in new[] { RegenHealer, MeleeDpsA, PhysRangedDps }) o.Marker[role] = StrengthMarker.Blue;
    }

    [Test]
    public void StandingInSpiralThrustDies()
        => Strength(RegenHealer)
            .TeleportAt(18.2f, to: new(12.5f, -12.5f))
            .ShouldKill(ActionId.SpiralThrust, RegenHealer);

    [Test]
    public void OverlappingLightningStormKillsBoth()
        => Strength(MeleeDpsA)
            .TeleportAt(18.6f, to: new(1, -19.6f))
            .ShouldKill(ActionId.LightningStormHit, MeleeDpsA, MainTank);

    [Test]
    public void StandingUnderGuerriqueDies()
        => Strength(RegenHealer)
            .TeleportAt(18.2f, to: new(0, -12.5f))
            .ShouldKill(ActionId.HeavyImpactHit, RegenHealer);

    [Test]
    public void StayingForTheSecondRingDies()
        => Strength(RegenHealer)
            .FreezeAt(18.9f)
            .ShouldKill(ActionId.HeavyImpactRings[0], RegenHealer);

    [Test]
    public void StayingInMercyDies()
        => Strength(MeleeDpsA)
            .FreezeAt(23.5f)
            .ShouldKill(ActionId.AscalonsMercyConcealedHit, MeleeDpsA);

    // The rim: the sheet's own radius is 3y.
    [Test]
    public void StandingInAPuddleDies()
        => Strength(ShieldHealer)
            .TeleportAt(34.0f, to: new(0, -17.5f))
            .ShouldKill(ActionId.DimensionalCollapseHit, ShieldHealer);

    [Test]
    public void TwoBlueMarkersTogetherDie()
        => Strength(RegenHealer)
            .TeleportAt(34.5f, to: new(0, 2))
            .ShouldKillSomeone(ActionId.SkywardLeapP2);

    [Test]
    public void BothTethersOnOneTankKill()
        => Strength(MainTank)
            .TeleportAt(29.9f, to: new(-19.2f, -5.5f))
            .ShouldKillSomeone(ActionId.HolyShieldBash);

    [Test]
    public void ShortTetherKillsTheTank()
        => Strength(MainTank)
            .TeleportAt(34.9f, to: new(-14, -12))
            .ShouldKill(ActionId.HolyShieldBash, MainTank);

    [Test]
    public void ShieldBashThroughTheStackKillsIt()
        => Strength(MainTank)
            .TeleportAt(34.9f, to: new(0, -20))
            .ShouldKill(ActionId.HolyShieldBash, ShieldHealer, MeleeDpsB, CasterDps);

    [Test]
    public void DragonsRageShortOfOneKills()
        => Strength(ShieldHealer)
            .TeleportAt(34.9f, to: new(-14, -12))
            .ShouldKillSomeone(ActionId.DragonsRageHit);

    [Test]
    public void StandingWithTheStunnedTankDies()
        => Strength(ShieldHealer)
            .TeleportAt(37.8f, to: new(4.3f, -18))
            .ShouldKill(ActionId.HolyBladedanceHit, ShieldHealer);

    // 38 degrees off the knight's line, 6y out.
    [Test]
    public void TheEdgeOfHolyBladedanceKills()
        => Strength(ShieldHealer)
            .TeleportAt(37.8f, to: new(1.45f, -20.47f))
            .ShouldKill(ActionId.HolyBladedanceHit, ShieldHealer);

    [Test]
    public void ShieldBashStopsAtTheTank()
    {
        var run = ScenarioRun.Execute(typeof(DsrP2StrengthOfTheWardScenario), 0, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o => Pin((DsrP2StrengthOfTheWardStateOverrides)o),
            Probe = p =>
            {
                if (!p.Crossed(35f)) return;
                p.Member(MainTank)!.SetPosition(new System.Numerics.Vector3(3f, 0f, -14f));
                p.Member(CasterDps)!.SetPosition(new System.Numerics.Vector3(4.97f, 0f, -17.5f));
            },
        });
        Assert.That(run.Deaths.Where(d => d.ActionId == ActionId.HolyShieldBash), Is.Empty, run.ToString);
    }

    [Test]
    public void EmptyTowerKillsEveryone()
        => Strength(ShieldHealer)
            .FreezeAt(35.3f)
            .ShouldKill(ActionId.EternalConviction, PerRole.All);
}
