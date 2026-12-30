using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Top.P4BlueScreen;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// The player is RegenHealer, third from the north on the west side at (-12.3, 5.4); PhysRangedDps
// and MainTank are the other side's and this side's stack, so nobody crosses.
public class TopP4BlueScreenScenarioTests
{
    private static NegativeRun<TopP4BlueScreenScenario> Healer()
        => Negative<TopP4BlueScreenScenario>(RegenHealer)
            .Overrides<TopP4BlueScreenStateOverrides>(o =>
            {
                o.Stack[MainTank] = true;
                o.Stack[PhysRangedDps] = true;
            });

    [Test]
    public void DiesSharingAProtean()
        => Healer().TeleportAt(24f, to: new(-13.5f, 1.5f)).ShouldKill(ActionId.P4WaveCannonProtean, RegenHealer, CasterDps);

    [Test]
    public void DiesStayingInTheLingeringLine()
        => Healer().FreezeAt(24.5f).ShouldKill(ActionId.WaveCannon_7B80, RegenHealer);

    [Test]
    public void AStackOfThreeDies()
        => Healer().TeleportAt(29f, to: new(-1.5f, -14f)).ShouldKill(ActionId.P4WaveCannonStack, MainTank, MeleeDpsA, CasterDps);

    [Test]
    public void DiesInBothStacks()
        => Healer().TeleportAt(29.1f, to: new(0f, 4f)).ShouldKill(ActionId.P4WaveCannonStack, RegenHealer);

    [Test]
    public void DiesToTheRepeatersCircle()
        => Healer().TeleportAt(31f, to: new(-5f, 0f)).ShouldKill(ActionId.WaveRepeater1, RegenHealer);

    [Test]
    public void DiesToTheRepeatersSecondHit()
        => Healer().TeleportAt(33f, to: new(-10.5f, 4.5f)).ShouldKill(ActionId.WaveRepeater2, RegenHealer);

    [Test]
    public void DiesStayingOutForTheRepeatersThirdHit()
        => Healer().FreezeAt(34.6f).ShouldKill(ActionId.WaveRepeater3, RegenHealer);

    [Test]
    public void DiesToTheRepeatersFourthHit()
        => Healer().TeleportAt(37f, to: new(-6f, 17.8f)).ShouldKill(ActionId.WaveRepeater4, RegenHealer);

    [Test]
    public void BlueScreenHitsEveryoneAndKillsTheVulnerable()
        => Healer()
            .At(64f, p => p.Member(RegenHealer)!.AddStatus(StatusId.MagicVulnerabilityUp, duration: 5f))
            .ShouldKill(ActionId.BlueScreenAoe, RegenHealer)
            .ShouldKillNoOneElse();

    // MainTank falls between its marker and the shot, which goes to someone living instead.
    [Test]
    public void ADeadStackTargetsShotStillGoesOut()
        => Healer()
            .At(28.8f, p => p.Member(MainTank)!.Die(ActionId.WaveCannon_7B80))
            .ShouldKill(ActionId.WaveCannon_7B80, MainTank)
            .ShouldKillSomeone(ActionId.P4WaveCannonStack);
}
