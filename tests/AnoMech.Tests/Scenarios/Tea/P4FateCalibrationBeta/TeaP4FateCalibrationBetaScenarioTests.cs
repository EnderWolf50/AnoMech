using System.Numerics;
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
//   50.30  The march, judged at 54.40.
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

    // Walked at a steady 5y/s facing the way it goes; a push would be past halfway in its first second.
    [TestCase(RegenHealer)]
    [TestCase(MainTank)]
    public void TheMarchIsWalked(PartyRole player)
    {
        Vector3 start = default, second = default, end = default;
        var facing = 0f;
        Beta(player)
            .At(50.2f, p => start = p.Member(RegenHealer)!.Position)
            .At(51.3f, p => (second, facing) = (p.Member(RegenHealer)!.Position, p.Member(RegenHealer)!.Rotation))
            .At(54.38f, p => end = p.Member(RegenHealer)!.Position)
            .TeleportAt(67.5f, to: new(0f, 0f))
            .ShouldKill(ActionId.RadiantSacrament, player);
        Assert.Multiple(() =>
        {
            Assert.That(Vector3.Distance(start, second), Is.EqualTo(5f).Within(0.3f));
            Assert.That(Vector3.Distance(start, end), Is.EqualTo(20f).Within(0.1f));
            Assert.That(MathF.Cos(facing - MathF.Atan2(end.X - start.X, end.Z - start.Z)), Is.GreaterThan(0.99f));
        });
    }

    // The dark far tether takes the south jump at 57.40 and nothing else until the stack at 63.40.
    [Test]
    public void ASurvivedHitLowersTheHealthBarAndIsHealedUp()
    {
        float before = 0f, hit = 0f, healed = 0f;
        Beta(CasterDps)
            .At(57.0f, p => before = HealthOf(p, PhysRangedDps))
            .At(59.0f, p => hit = HealthOf(p, PhysRangedDps))
            .At(63.0f, p => healed = HealthOf(p, PhysRangedDps))
            .TeleportAt(67.5f, to: new(0f, 0f))
            .ShouldKill(ActionId.RadiantSacrament, CasterDps);
        Assert.Multiple(() =>
        {
            Assert.That(before, Is.EqualTo(1f).Within(0.001f));
            Assert.That(hit, Is.EqualTo(0.6f).Within(0.001f));
            Assert.That(healed, Is.GreaterThan(hit));
        });
    }

    private static float HealthOf(ScenarioProbe probe, PartyRole role)
        => probe.Member(role)?.Proxy is { } chara ? (float)chara.Health / chara.MaxHealth : 0f;

    [Test]
    public void OutsideTheRadiantImageDies()
        => Beta(CasterDps).TeleportAt(67.5f, to: new(0f, 0f)).ShouldKill(ActionId.RadiantSacrament, CasterDps).ShouldKillNoOneElse();
}
