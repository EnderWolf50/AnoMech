using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P7AkhMornsEdge;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;
using ActionId = AnoMech.Scenarios.Dsr.DsrConstants.ActionId;

namespace AnoMech.Tests;

// One round, its cast at 3.00: the towers snapshot at 9.40, the sword goes off at 9.78, the second
// hit at 11.88, then one every 1.07s. Front left (-6.93,-4), front right (6.93,-4), back (0,8).
public class DsrP7AkhMornsEdgeScenarioTests
{
    private const int Strat332 = 1;

    private static NegativeRun<DsrP7AkhMornsEdgeScenario> Round(int number, PartyRole player, bool flames = true, int strat = 0)
        => Negative<DsrP7AkhMornsEdgeScenario>(player, strat)
            .Overrides<DsrP7AkhMornsEdgeStateOverrides>(o =>
            {
                o.Round = number;
                o.FlamesOfAscalon = flames;
            });

    [TestCase(1, 5)]
    [TestCase(2, 6)]
    [TestCase(3, 7)]
    public void EachRoundHitsOnceMoreThanTheLast(int number, int hits)
    {
        var round = new EdgeRound(number, 3f, FlamesOfAscalon: true);
        Assert.Multiple(() =>
        {
            Assert.That(round.Hits, Is.EqualTo(hits));
            Assert.That(round.LastHitAt - round.FirstHitAt, Is.EqualTo(5.4f + (hits - 5) * 1.07f).Within(0.05f));
        });
    }

    [Test]
    public void StayingInUnderFlamesDies()
        => Round(1, CasterDps)
            .TeleportAt(9.6f, to: new(4, -2))
            .ShouldKill(ActionId.FlamesOfAscalon, CasterDps);

    [Test]
    public void StayingOutUnderIceDies()
        => Round(1, CasterDps, flames: false)
            .TeleportAt(9.6f, to: new(8.66f, -5))
            .ShouldKill(ActionId.IceOfAscalon, CasterDps);

    [Test]
    public void LeavingTheOtherTwoShortKillsThem()
        => Round(1, PhysRangedDps)
            .TeleportAt(9.0f, to: new(8.66f, -5))
            .ShouldKill(ActionId.AkhMornsEdgeFrontLeft, RegenHealer, MeleeDpsA);

    [Test]
    public void LeavingBeforeTheLastHitKillsTheOtherTwo()
        => Round(1, PhysRangedDps)
            .TeleportAt(14.6f, to: new(0, -12))
            .ShouldKill(ActionId.AkhMornsEdgeFollowUp, RegenHealer, MeleeDpsA);

    [Test]
    public void ANonTankInTheBackTowerDies()
        => Round(2, CasterDps)
            .TeleportAt(9.0f, to: new(0, 10))
            .ShouldKill(ActionId.AkhMornsEdgeBack, CasterDps);

    [TestCase(9.0f)]
    [TestCase(12.5f)]
    public void AnEmptyTowerKillsEveryone(float leftAt)
        => Round(2, MainTank)
            .TeleportAt(leftAt, to: new(0, -13))
            .ShouldKill(ActionId.AkhMornsEdgeFail, PerRole.All);

    [Test]
    public void ATankAloneInFrontNeedsMitigation()
        => Round(2, MainTank)
            .WithMitigationChecks()
            .FreezeAt(HandsOffAt)
            .ShouldKill(ActionId.AkhMornsEdgeFrontRight, MainTank);

    [Test]
    public void ATankAloneBehindNeedsTheirInvulnerability()
        => Round(2, OffTank)
            .WithMitigationChecks()
            .FreezeAt(HandsOffAt)
            .ShouldKill(ActionId.AkhMornsEdgeBack, OffTank);

    [TestCase(MainTank, Rampart, 20f)]
    [TestCase(OffTank, HallowedGround, 10f)]
    public void ATankAloneLivesOnIt(PartyRole player, ushort status, float duration)
        => Assert.That(FreezeTankIn(round: 2, player, strat: 0, p => p.Member(player)!.AddStatus(status, duration)).Passed, Is.True);

    // Both tanks behind need neither.
    [Test]
    public void BothTanksBehindShareIt([Values(MainTank, OffTank)] PartyRole player)
        => Assert.That(FreezeTankIn(round: 3, player, Strat332, _ => { }).Passed, Is.True);

    private const ushort Rampart = 1191;
    private const ushort HallowedGround = 82;
    private const float HandsOffAt = 8.0f;

    private static ScenarioRun FreezeTankIn(int round, PartyRole player, int strat, Action<ScenarioProbe> press)
        => ScenarioRun.Execute(typeof(DsrP7AkhMornsEdgeScenario), strat, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            UserActionsEnabled = true,
            Overrides = o =>
            {
                ((DsrP7AkhMornsEdgeStateOverrides)o).Round = round;
                ((DsrP7AkhMornsEdgeStateOverrides)o).FlamesOfAscalon = true;
            },
            Takeovers = [new Takeover(HandsOffAt, null)],
            Probe = p => { if (p.Crossed(HandsOffAt + 0.5f)) press(p); },
        });
}
