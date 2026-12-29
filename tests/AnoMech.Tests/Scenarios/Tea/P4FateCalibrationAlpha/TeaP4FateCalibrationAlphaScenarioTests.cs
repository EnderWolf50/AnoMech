using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Tea.P4FateCalibrationAlpha;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Every roll is pinned: Motion then Stillness, the second image from the west safe; Defamation MT,
// Shared Sentence OT, Aggravated Assaults M1, M2 and R, nothing on H1, H2 and C.
//
//   38.30  First order; Defamation 41.30, Shared Sentence 41.80.
//   42.40  Second order, Aggravated Assaults and the first Sacrament; the others at 42.90 and 43.50.
public class TeaP4FateCalibrationAlphaScenarioTests
{
    private static readonly (PartyRole Role, AlphaSentence Sentence)[] Sentences =
    [
        (MainTank, AlphaSentence.Defamation), (OffTank, AlphaSentence.SharedSentence),
        (MeleeDpsA, AlphaSentence.AggravatedAssault), (MeleeDpsB, AlphaSentence.AggravatedAssault), (PhysRangedDps, AlphaSentence.AggravatedAssault),
        (RegenHealer, AlphaSentence.None), (ShieldHealer, AlphaSentence.None), (CasterDps, AlphaSentence.None),
    ];

    private const int Caviar = 1;

    private static NegativeRun<TeaP4FateCalibrationAlphaScenario> Alpha(PartyRole player)
        => Negative<TeaP4FateCalibrationAlphaScenario>(player, Caviar).Overrides<TeaP4FateCalibrationAlphaStateOverrides>(o =>
        {
            o.FirstOrderMotion = true;
            o.SecondOrderMotion = false;
            o.SafeImageEast = false;
            foreach (var (role, sentence) in Sentences) o.Sentence[role] = sentence;
        });

    // The strat's own frame: the safe image straight north, before it is turned to where that image is.
    private static Vector2 FacingSafeImage(float x, float z)
    {
        var (sin, cos) = MathF.SinCos(-MathF.PI / 8f);
        return new Vector2(x * cos - z * sin, x * sin + z * cos);
    }

    [Test]
    public void StandingStillThroughOrdainedMotionDies()
        => Alpha(RegenHealer).FreezeAt(37.6f).ShouldKill(ActionId.OrdainedMotionDisobeyed, RegenHealer).ShouldKillNoOneElse();

    [Test]
    public void JumpingOnTheSpotObeysOrdainedMotion()
    {
        var before = Vector3.Zero;
        Alpha(RegenHealer)
            .At(37.6f, p => before = p.Member(MeleeDpsA)!.Position)
            .At(38.3f, p =>
            {
                Assert.That(p.Member(MeleeDpsA)!.IsJumping, Is.True);
                Assert.That(p.Member(MeleeDpsA)!.Position, Is.EqualTo(before));
            })
            .At(39.5f, p => Assert.That(p.Member(MeleeDpsA)!.IsJumping, Is.False))
            .ShouldKillNoOneElse();
    }

    private static NegativeRun<TeaP4FateCalibrationAlphaScenario> JumpingUntil(float landing)
        => Alpha(RegenHealer).FreezeAt(37.0f).At(37.4f, p => p.HoldJump(true)).At(landing, p => p.HoldJump(false));

    [Test]
    public void LandingRightBeforeOrdainedMotionObeysIt()
        => JumpingUntil(38.1f).ShouldKillNoOneElse();

    [Test]
    public void LandingLongBeforeOrdainedMotionDies()
        => JumpingUntil(37.8f).ShouldKill(ActionId.OrdainedMotionDisobeyed, RegenHealer).ShouldKillNoOneElse();

    [Test]
    public void MovingThroughOrdainedStillnessDies()
        => Alpha(RegenHealer)
            .At(42.2f, p => p.Member(RegenHealer)!.MoveTo(Vector3.Zero))
            .ShouldKill(ActionId.OrdainedStillnessDisobeyed, RegenHealer);

    [Test]
    public void DefamationInThePartyKillsEveryoneElse()
        => Alpha(MainTank)
            .TeleportAt(40.5f, to: FacingSafeImage(0f, 14f))
            .ShouldKill(ActionId.PlaintOfObloquy, AllBut(MainTank));

    [Test]
    public void SharedSentenceTakenAloneDies()
        => Alpha(OffTank)
            .TeleportAt(41.5f, to: FacingSafeImage(8f, 14f))
            .ShouldKill(ActionId.PlaintOfSolidarity, OffTank);

    [Test]
    public void AggravatedAssaultInTheSharedSentenceDies()
        => Alpha(MeleeDpsA)
            .TeleportAt(41.5f, to: FacingSafeImage(2.5f, 15f))
            .ShouldKill(ActionId.PlaintOfSeverity, MeleeDpsA)
            .ShouldKillNoOneElse();

    [Test]
    public void StandingInTheSacramentsDies()
        => Alpha(CasterDps)
            .TeleportAt(42.6f, to: Vector2.Zero)
            .ShouldKill(ActionId.SacramentAlpha, CasterDps)
            .ShouldKillNoOneElse();
}
