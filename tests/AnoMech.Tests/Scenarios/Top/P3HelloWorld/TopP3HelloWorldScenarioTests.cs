using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top.P3HelloWorld;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Every roll is pinned: the defamations carry red, and every patch's towers are cardinal with red
// at N (0,-14) and E (14,0), blue at S (0,14) and W (-14,0). First patch: MT OT defamation, RH SH
// blue tether, M1 M2 stack, R C red and green tether; each patch every pair steps one role along.
//
//   31.86  towers: MT N (0,-15.5), OT E (15.5,0), M1 W (-11.7,4.3), M2 S (-4.3,11.7).
//   32.12  stacks M1+RH, M2+SH; defamations MT+R (-7.7,-12.3), OT+C (12.3,7.7).
//   33.4   RH SH step onto M1 M2 for blue, R C onto MT OT for red; the blue tether breaks as they part.
//   ~37    R and C meet at (7.8,-13.4) and (13.4,-7.8), breaking the red and green tether.
//   38.00  MT OT M1 M2's rots run out; the bursts land 0.09s later and spend their tower debuffs.
//   95.34  last patch: R and C hold the stacks, M1 and M2 beside them; M1 and M2 part to (3.4,7.3) and away.
public class TopP3HelloWorldScenarioTests
{
    private static readonly float[] Resolves = [32.12f, 53.19f, 74.26f, 95.34f];

    internal static readonly PartyRole[] Pairs = [MainTank, OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    internal static void Pin(TopP3HelloWorldStateOverrides o)
    {
        o.RedDefamations = true;
        o.Towers = Enumerable.Range(0, 4).Select(_ => new HelloWorldTowers(false, 0)).ToList();
        for (var slot = 0; slot < 8; slot++) o.Role[Pairs[slot]] = (HelloWorldRole)(slot / 2);
    }

    internal static PartyRole Seat(HelloWorldRole role, int patch, int which) => Pairs[(((int)role - patch + 4) % 4) * 2 + which];

    // The tether player bumps into the holder while the towers are still up, then goes on as planned.
    [Test]
    public void ARotTakenBeforeTheTowersResolveStillCounts(
        [Values(0, 1, 2)] int patch, [Values(HelloWorldRole.Remote, HelloWorldRole.Local)] HelloWorldRole taker, [Values(0, 1)] int strat)
    {
        var member = Seat(taker, patch, 0);
        var holder = Seat(taker == HelloWorldRole.Remote ? HelloWorldRole.Stack : HelloWorldRole.Defamation, patch, 0);
        var rot = taker == HelloWorldRole.Remote ? StatusId.HWBlueRot : StatusId.HWRedRot;
        var caught = false;
        var run = ScenarioRun.Execute(typeof(TopP3HelloWorldScenario), strat, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = member,
            Overrides = o => Pin((TopP3HelloWorldStateOverrides)o),
            Probe = p =>
            {
                if (p.Crossed(Resolves[patch] - 2.5f)) p.Member(member)!.SetPosition(p.Member(holder)!.Position + new Vector3(1f, 0f, 0f));
                if (p.Crossed(Resolves[patch] - 2.5f + 0.1f)) caught = p.Member(member)!.HasStatus(rot);
            },
        });
        Assert.That(caught, Is.True, "the rot passed");
        Assert.That(run.Passed, Is.True, run.ToString);
    }

    // RH walks over M1's clock spot at 15s, so its copy is gone by its tower at 52.9.
    [Test]
    public void ARotTakenTooEarlyForItsTowerFails()
        => HelloWorld(RegenHealer)
            .TeleportAt(15f, to: new(-7, 7))
            .ShouldFail();

    [Test]
    public void TheFirstRoleCanBeForced(
        [Values] HelloWorldRole role, [Values(MainTank, ShieldHealer, CasterDps)] PartyRole player, [Values(1, 2, 3)] int seed)
    {
        var statuses = new List<ushort>();
        ScenarioRun.Execute(typeof(TopP3HelloWorldScenario), 0, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            Overrides = o => ((TopP3HelloWorldStateOverrides)o).Role[player] = role,
            StopAt = 13f,
            Probe = p =>
            {
                if (p.Crossed(12f)) statuses = p.Member(player)!.ActiveStatuses.Where(s => s.RemainingTime is > 0f and < 22.5f).Select(s => s.StatusId).ToList();
            },
        });
        Assert.That(statuses, Does.Contain(role switch
        {
            HelloWorldRole.Defamation => StatusId.HWDefamation,
            HelloWorldRole.Remote => StatusId.HWPrepRemoteTether,
            HelloWorldRole.Stack => StatusId.HWStack,
            _ => StatusId.HWPrepLocalTether,
        }));
    }

    // M1 leaves W for the middle before the towers snapshot.
    [Test]
    public void UnsoakedTowerWipes()
        => HelloWorld(MeleeDpsA)
            .TeleportAt(31f, to: new(-6, 4.5f))
            .ShouldKill(ActionId.LatentPerformanceDefectUnsoaked, PerRole.All);

    // RH shares M1's stack from inside its tower; blue comes only after, and outlives the tower debuff.
    [Test]
    public void SoakingWithoutTheTowersRotWipes()
        => HelloWorld(MainTank)
            .MoveBotAt(31.75f, RegenHealer, to: new(-10, 2.5f))
            .ShouldKill(ActionId.LatentPerformanceDefectExpired, PerRole.All);

    // After the towers snapshot and RH's last look, so RH is left at M1's old spot.
    [Test]
    public void AStackTakenAloneKills()
        => HelloWorld(MeleeDpsA)
            .TeleportAt(31.95f, to: new(-16, 8))
            .ShouldKill(ActionId.CriticalSynchronizationBug, MeleeDpsA)
            .ShouldFail();

    [TestCase(PhysRangedDps, -2f, 9f)]
    [TestCase(ShieldHealer, -0.9f, 9.7f)]
    public void AStackAndADefamationTogetherKill(PartyRole player, float x, float z)
        => HelloWorld(player)
            .TeleportAt(31.95f, to: new(x, z))
            .ShouldKill(ActionId.CriticalOverflowBug, player);

    [Test]
    public void MissingTheDefamationFails()
        => HelloWorld(PhysRangedDps)
            .TeleportAt(31.95f, to: new(-12, 10))
            .ShouldFail();

    [Test]
    public void CatchingARotNotMeantForYouFails()
        => HelloWorld(CasterDps)
            .TeleportAt(33f, to: new(-4.3f, 11.7f))
            .ShouldFail();

    // RH never steps onto M1, whose rot runs out at 38.
    [Test]
    public void NotTakingYourRotFails()
        => HelloWorld(RegenHealer)
            .FreezeAt(32.5f)
            .ShouldFail();

    // RH, carrying blue, steps 3y from MT just before MT's red rot bursts.
    [Test]
    public void StandingInSomeoneElsesRotBurstKills()
        => HelloWorld(RegenHealer)
            .TeleportAt(37.9f, to: new(0, -12.6f))
            .ShouldKill(ActionId.CriticalUnderflowBug, RegenHealer);

    [Test]
    public void ARotBurstWithoutItsTowerDebuffKillsItsHolder()
        => HelloWorld(OffTank)
            .At(35f, p => p.Member(MainTank)!.RemoveStatus(StatusId.HWRedTower))
            .ShouldKill(ActionId.CriticalUnderflowBug, MainTank);

    // Once R has stepped off MT with its own red, which MT would catch otherwise.
    [Test]
    public void ATowerDebuffNoRotSpendsWipes()
        => HelloWorld(OffTank)
            .At(36.5f, p => p.Member(MainTank)!.RemoveStatus(StatusId.HWRedRot))
            .ShouldKill(ActionId.CascadingLatentDefectExpired, PerRole.All);

    // Right after the stacks and defamations, whose Magic Vulnerability Up everyone still carries.
    [Test]
    public void BreakingTheBlueTetherInsideTheVulnerabilityWipes()
        => HelloWorld(RegenHealer)
            .TeleportAt(32.15f, to: new(-15, -3))
            .ShouldKill(ActionId.HwTetherBreak, PerRole.All);

    // The second break's first hit lands on the vulnerability stacks the first one left.
    [Test]
    public void BreakingBothTethersAtOnceWipes()
        => HelloWorld(RegenHealer)
            .TeleportAt(33.1f, to: new(-15, -3))
            .MoveBotAt(33.1f, PhysRangedDps, to: new(10, 0))
            .ShouldKill(ActionId.HwTetherBreak, PerRole.All);

    // Last patch: M1 stays near where M2 parts to.
    [Test]
    public void AnUnbrokenTetherWipesWhenItExpires()
        => HelloWorld(MeleeDpsA)
            .TeleportAt(96f, to: new(0, 4))
            .ShouldKill(ActionId.HwTetherFail, PerRole.All);

    [Test]
    public void CriticalErrorWithoutAnOverflowDebuggerKills()
        => HelloWorld(MainTank)
            .At(110f, p => p.Member(RegenHealer)!.RemoveStatus(StatusId.HWImmuneDefamation))
            .ShouldKill(ActionId.CriticalError, RegenHealer);

    private static NegativeRun<TopP3HelloWorldScenario> HelloWorld(PartyRole player)
        => Negative<TopP3HelloWorldScenario>(player).Overrides<TopP3HelloWorldStateOverrides>(Pin);
}
