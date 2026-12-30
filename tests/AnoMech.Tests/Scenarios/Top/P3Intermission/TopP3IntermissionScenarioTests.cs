using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Top.P3Intermission;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Hands north, southeast and southwest first. Spreads from the west clockwise: RegenHealer, CasterDps,
// MeleeDpsA, MainTank; OffTank stacks with PhysRangedDps southwest, MeleeDpsB with ShieldHealer southeast.
public class TopP3IntermissionScenarioTests
{
    private static readonly PartyRole[] Order =
        [RegenHealer, CasterDps, MeleeDpsA, MainTank, OffTank, MeleeDpsB, PhysRangedDps, ShieldHealer];

    private static void Arrange(TopP3IntermissionStateOverrides overrides)
    {
        overrides.Hands = FirstHands.North;
        for (var i = 0; i < Order.Length; i++) overrides.Mark[Order[i]] = (IntermissionMark)i;
    }

    private static NegativeRun<TopP3IntermissionScenario> Player(PartyRole role)
        => Negative<TopP3IntermissionScenario>(role).Overrides<TopP3IntermissionStateOverrides>(Arrange);

    [Test]
    public void DiesToTheRepeatersCircle()
        => Player(MainTank).TeleportAt(14f, to: new(4f, 0f)).ShouldKill(ActionId.WaveRepeater1, MainTank);

    [Test]
    public void DiesToTheRepeatersSecondHit()
        => Player(MainTank).TeleportAt(16.5f, to: new(9f, 0f)).ShouldKill(ActionId.WaveRepeater2, MainTank);

    [Test]
    public void DiesToTheRepeatersThirdHit()
        => Player(MainTank).TeleportAt(18.5f, to: new(15f, 0f)).ShouldKill(ActionId.WaveRepeater3, MainTank);

    [Test]
    public void DiesStayingAtTheWallForTheRepeatersFourthHit()
        => Player(MainTank).FreezeAt(19.5f).ShouldKill(ActionId.WaveRepeater4, MainTank);

    [Test]
    public void DiesInTheVoidzone()
        => Player(MainTank).TeleportAt(23.5f, to: new(4f, 0f)).ShouldKill(TheEnvironment, MainTank);

    [Test]
    public void DiesUnderTheFirstHands()
        => Player(MainTank).TeleportAt(26f, to: new(15f, 3f)).ShouldKill(ActionId.ColossalBlow, MainTank);

    [Test]
    public void DiesUnderTheSecondHandsWithoutTuckingIn()
        => Player(MainTank).FreezeAt(27.3f).ShouldKill(ActionId.ColossalBlow, MainTank);

    [Test]
    public void SpreadsTooCloseKillEachOther()
        => Player(MainTank).TeleportAt(28.8f, to: new(5f, -15f)).ShouldKill(ActionId.SniperCannon, MainTank, MeleeDpsA);

    [Test]
    public void AStackHolderAloneDies()
        => Player(PhysRangedDps).TeleportAt(28.5f, to: new(0f, -8f)).ShouldKill(ActionId.HighPoweredSniperCannon, OffTank).ShouldKillNoOneElse();

    // Everyone stands alone but the two pairs, so the cannon kills no one when it finds someone alone.
    [Test]
    public void ADeadSpreadsCannonHitsSomeoneRandomAsAnyOtherWould()
    {
        var cannonDeaths = Enumerable.Range(1, 12).Select(seed => ScenarioRun.Execute(typeof(TopP3IntermissionScenario), strat: 0, seed, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o => Arrange((TopP3IntermissionStateOverrides)o),
            Probe = p => { if (p.Crossed(18f)) p.Member(MainTank)!.Die(ActionId.WaveRepeater1); },
            WriteArtifactsOnFailure = false,
        }).Deaths.Count(d => d.ActionId == ActionId.SniperCannon)).ToList();
        Assert.That(cannonDeaths, Does.Contain(0).And.Contain(1));
        Assert.That(cannonDeaths, Is.All.LessThanOrEqualTo(1));
    }

    [Test]
    public void ADeadStacksCannonNeedsASecondPlayerToo()
        => Player(MainTank)
            .At(18f, p => p.Member(OffTank)!.Die(ActionId.WaveRepeater1))
            .Seed(DeadStackFindsSomeoneAlone)
            .ShouldKill(ActionId.WaveRepeater1, OffTank)
            .ShouldKillSomeone(ActionId.HighPoweredSniperCannon);

    private const int DeadStackFindsSomeoneAlone = 1;
}
