using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Tea.P4FinalWord;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// The fates are pinned: light beacon MT, dark beacon OT, light H1, H2 and M1, dark M2, R and C.
//
//   12.20  First order; the march walks 16.70 to 20.70, judged at 20.80.
//   23.40  The opposite order; Reprobations 35.60 and 41.70.
public class TeaP4FinalWordScenarioTests
{
    private static NegativeRun<TeaP4FinalWordScenario> Word(PartyRole player, bool motionFirst = true, bool stackFirst = true)
        => Negative<TeaP4FinalWordScenario>(player).Overrides<TeaP4FinalWordStateOverrides>(o =>
        {
            o.FirstOrderMotion = motionFirst;
            o.StackFirst = stackFirst;
            o.Fate[MainTank] = FinalWordFate.LightBeacon;
            o.Fate[OffTank] = FinalWordFate.DarkBeacon;
            foreach (var role in (PartyRole[])[RegenHealer, ShieldHealer, MeleeDpsA]) o.Fate[role] = FinalWordFate.LightFollower;
            foreach (var role in (PartyRole[])[MeleeDpsB, PhysRangedDps, CasterDps]) o.Fate[role] = FinalWordFate.DarkFollower;
        });

    [Test]
    public void StandingStillThroughMotionDies()
        => Word(RegenHealer).FreezeAt(11.5f).ShouldKill(ActionId.OrdainedMotionDisobeyed, RegenHealer).ShouldKillNoOneElse();

    [Test]
    public void TheSecondOrderIsTheOpposite()
        => Word(RegenHealer, motionFirst: false).FreezeAt(22.7f).ShouldKill(ActionId.OrdainedMotionDisobeyed, RegenHealer).ShouldKillNoOneElse();

    [Test]
    public void MovingThroughStillnessDies()
        => Word(RegenHealer)
            .At(23.2f, p => p.Member(RegenHealer)!.MoveTo(Vector3.Zero))
            .ShouldKill(ActionId.OrdainedStillnessDisobeyed, RegenHealer).ShouldKillNoOneElse();

    [Test]
    public void LightWalkingIntoItsBeaconDies()
        => Word(RegenHealer).TeleportAt(15.5f, to: new(0f, -5f)).ShouldKill(ActionId.DivineRetributionLight, RegenHealer);

    [Test]
    public void DarkWalkingTooFarFromItsBeaconDies()
        => Word(CasterDps).TeleportAt(15.5f, to: new(0f, 5f)).ShouldKill(ActionId.DivineRetributionDark, CasterDps);

    [Test]
    public void ADeadBeaconTakesItsFollowersWithIt()
        => Word(MainTank).FreezeAt(11.5f)
            .ShouldKill(ActionId.OrdainedMotionDisobeyed, MainTank)
            .ShouldKill(ActionId.DivineRetributionLight, RegenHealer, ShieldHealer, MeleeDpsA)
            .ShouldKillNoOneElse();

    [TestCase(MeleeDpsA)]
    [TestCase(CasterDps)]
    public void BothMarchesWalkTheGroupTwentyYalmsNorth(PartyRole role)
    {
        Vector3 start = default, end = default;
        Word(OffTank)
            .At(16.6f, p => start = p.Member(role)!.Position)
            .At(20.78f, p => end = p.Member(role)!.Position)
            .ShouldKillNoOneElse();
        Assert.Multiple(() =>
        {
            Assert.That(Vector3.Distance(start, end), Is.EqualTo(20f).Within(0.1f));
            Assert.That(end.Z, Is.LessThan(-6f));
        });
    }

    [Test]
    public void SpreadingOntoSomeoneKillsThem()
        => Word(MeleeDpsA, stackFirst: false).TeleportAt(35.4f, to: new(0f, 8f)).ShouldKill(ActionId.IndividualReprobation, MeleeDpsA, MeleeDpsB).ShouldKillNoOneElse();

    // Seed 2 marks a healer or tank and a damage dealer other than M1, so both stacks start with four.
    [Test]
    public void AStackOfThreeLives()
        => Word(MeleeDpsA).Seed(2).TeleportAt(35.4f, to: new(-10.6f, 4.3f)).ShouldKillNoOneElse();

    [Test]
    public void AStackOfTwoDies()
        => Word(MeleeDpsA).Seed(2).TeleportAt(35.4f, to: new(-10.6f, 4.3f)).MoveBotAt(35.4f, MeleeDpsB, to: new(-18f, 0f)).ShouldKillSomeone(ActionId.CollectiveReprobation);
}
