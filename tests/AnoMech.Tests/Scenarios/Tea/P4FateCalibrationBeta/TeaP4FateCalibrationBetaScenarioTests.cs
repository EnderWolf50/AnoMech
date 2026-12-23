using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Tea.P4FateCalibrationBeta;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Every roll is pinned: stacks, the Radiant Sacrament south; dark beacon MT, light beacon OT, dark
// untethered H1, light untethered (Shared Sentence) H2, near tether M1 (dark) and M2, far tether
// R (dark) and C.
//
//   49.80  The march, judged at 54.30.
//   56.40  Tethers and the Shared Sentence; jumps 57.40, stacks 63.40, Radiant Sacrament 68.40.
public class TeaP4FateCalibrationBetaScenarioTests
{
    private static readonly PartyRole[] ByFate =
        [MainTank, OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    private static NegativeRun<TeaP4FateCalibrationBetaScenario> Beta(PartyRole player)
        => Negative<TeaP4FateCalibrationBetaScenario>(player).Overrides<TeaP4FateCalibrationBetaStateOverrides>(o =>
        {
            o.ProjectionsMirrored = false;
            o.Stack = true;
            o.Radiant = RadiantImage.South;
            for (var k = 0; k < ByFate.Length; k++) o.Fate[ByFate[k]] = (BetaFate)k;
        });

    [Test]
    public void LightMarchingIntoItsBeaconDies()
        => Beta(CasterDps).TeleportAt(49.0f, to: new(2f, -10f)).ShouldKill(ActionId.DivineRetributionLight, CasterDps);

    [Test]
    public void DarkStartingTooFarFromItsBeaconDies()
        => Beta(PhysRangedDps).TeleportAt(49.0f, to: new(5f, 3f)).ShouldKill(ActionId.DivineRetributionDark, PhysRangedDps);

    [Test]
    public void LeavingTheNearTetherKillsBothEnds()
        => Beta(MeleeDpsA).TeleportAt(55.8f, to: new(0f, 0f)).ShouldKill(ActionId.PlaintOfSurety, MeleeDpsA, MeleeDpsB);

    [Test]
    public void StayingCloseOnTheFarTetherKillsBothEnds()
        => Beta(PhysRangedDps).TeleportAt(55.8f, to: new(0f, 0f)).ShouldKill(ActionId.PlaintOfSurety, PhysRangedDps, CasterDps);

    [Test]
    public void SharedSentenceTakenAloneDies()
        => Beta(ShieldHealer).TeleportAt(55.8f, to: new(8f, -8f)).ShouldKill(ActionId.PlaintOfSolidarity, ShieldHealer);

    // The dark beacon stays mid, so the west image's jump joins the inner one's on the far tether, south.
    [Test]
    public void MissingAJumpPutsTwoOnTheSouth()
        => Beta(MainTank).TeleportAt(56.8f, to: new(0f, 0f)).ShouldKill(ActionId.JJump, PhysRangedDps);

    [Test]
    public void StackOneShortKillsTheRest()
        => Beta(RegenHealer).TeleportAt(62.8f, to: new(-14f, 6f)).ShouldKill(ActionId.CollectiveReprobation, MainTank, MeleeDpsA, PhysRangedDps);

    [Test]
    public void StandingInBothStacksDies()
        => Beta(RegenHealer).TeleportAt(62.8f, to: new(0f, 3f)).ShouldKill(ActionId.CollectiveReprobation, RegenHealer);

    [Test]
    public void OutsideTheRadiantImageDies()
        => Beta(CasterDps).TeleportAt(67.5f, to: new(0f, 0f)).ShouldKill(ActionId.RadiantSacrament, CasterDps).ShouldKillNoOneElse();
}
