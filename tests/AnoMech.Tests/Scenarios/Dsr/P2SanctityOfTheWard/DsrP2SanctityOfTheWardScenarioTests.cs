using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P2SanctityOfTheWard;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;
using ActionId = AnoMech.Scenarios.Dsr.DsrConstants.ActionId;
using StatusId = AnoMech.Scenarios.Dsr.DsrConstants.StatusId;

namespace AnoMech.Tests;

// Zephirin lands south-east and the paladins charge clockwise, so sword 1's group stands 15° clockwise
// of north-west, at (-10.1,-17.4), and sword 2's across from it. Thordan lands north, the eye south.
//
//   19.59, 21.36, 23.15, 24.94  Sacred Severs on MT, OT, MT, OT. 19.76 the gazes.
//   19.67  Adelphel charges from (5,0) to (0,21) and Janlenoux from (-5,0) to (0,-21); the
//          Brightspheres there burst from 21.73. 22.8 the groups move on.
//
// The meteors-only runs start 25s later into it, meteors on MT and OT. From their start:
//   12.27  Heavens' Stake, 7y circles 12y out on the intercardinals and everything past 15y.
//   12.70  Hiemal Storm on the pairs at (0,-10.5), (-10.5,0), (0,10.5) and (10.5,0).
//   16.68  The first towers. 17.33 to 25.89 seven comets each from MT and OT.
//   27.06  Faith Unmoving. 30.05 the second towers.
//
// A run pauses 5s after its first death.
public class DsrP2SanctityOfTheWardScenarioTests
{
    private static NegativeRun<DsrP2SanctityOfTheWardScenario> Swords(PartyRole player)
        => Negative<DsrP2SanctityOfTheWardScenario>(player)
            .Overrides<DsrP2SanctityOfTheWardStateOverrides>(o =>
            {
                o.Zephirin = Direction.SE;
                o.Clockwise = true;
                o.Thordan = Direction.N;
                o.EyeOffset = 4;
                o.Sword[MainTank] = SwordMark.One;
                o.Sword[OffTank] = SwordMark.Two;
            });

    private static NegativeRun<DsrP2SanctityOfTheWardScenario> Meteors(PartyRole player)
        => Negative<DsrP2SanctityOfTheWardScenario>(player)
            .Overrides<DsrP2SanctityOfTheWardStateOverrides>(o =>
            {
                o.MeteorsOnly = true;
                o.Meteor[MainTank] = true;
                o.Meteor[OffTank] = true;
            });

    [TestCase(ActionId.DragonsGazeHit, 0f, -25f)]
    [TestCase(ActionId.DragonsGlory, 0f, 40f)]
    public void LookingAtAGazeDies(uint gaze, float x, float z)
        => Swords(RegenHealer)
            .TeleportAt(19.4f, to: new(-10.1f, -17.4f), facing: MathF.Atan2(x + 10.1f, z + 17.4f))
            .ShouldKill(gaze, RegenHealer);

    [Test]
    public void BothSwordsInOneGroupKillIt()
        => Swords(OffTank)
            .TeleportAt(21.0f, to: new(-10.1f, -17.4f))
            .ShouldKillSomeone(ActionId.SacredSever);

    // Everyone changes sides, so Zephirin leaps 7y to sword 1.
    [Test]
    public void SwordOneOnZephirinsSideDies()
    {
        var run = Swords(MainTank).TeleportAt(19.4f, to: new(10.1f, 17.4f), facing: MathF.PI / 2f);
        foreach (var role in PerRole.All.Where(r => r != MainTank))
            run = run.MoveBotAt(19.4f, role, role is RegenHealer or MeleeDpsA or PhysRangedDps ? new(10.1f, 17.4f) : new(-10.1f, -17.4f));
        run.ShouldKillSomeone(ActionId.SacredSever);
    }

    [Test]
    public void SwordAloneDies()
        => Swords(MainTank)
            .TeleportAt(19.4f, to: new(-20, 0), facing: -MathF.PI / 2f)
            .ShouldKill(ActionId.SacredSever, MainTank);

    [Test]
    public void StandingInAChargeDies()
        => Swords(RegenHealer)
            .TeleportAt(19.4f, to: new(-2.5f, -10.5f), facing: -MathF.PI / 2f)
            .ShouldKill(ActionId.ShiningBlade, RegenHealer);

    // Clear of the charge itself, 6y from the sphere it leaves at the wall.
    [Test]
    public void StandingByABrightsphereDies()
        => Swords(RegenHealer)
            .TeleportAt(21.0f, to: new(-6, -19.5f))
            .ShouldKill(ActionId.BrightFlare, RegenHealer);

    [Test]
    public void StayingPutForTheThirdChargesSpheresDies()
        => Swords(RegenHealer)
            .FreezeAt(22.6f)
            .ShouldKill(ActionId.BrightFlare, RegenHealer);

    [Test]
    public void StandingInAStakeCircleDies()
        => Meteors(MeleeDpsA)
            .TeleportAt(12.0f, to: new(-8.5f, -8.5f))
            .ShouldKill(ActionId.HeavensStakeCircle, MeleeDpsA);

    [Test]
    public void StandingOutsideTheStakeRingDies()
        => Meteors(MeleeDpsA)
            .TeleportAt(12.0f, to: new(-16, 0))
            .ShouldKill(ActionId.HeavensStakeDonut, MeleeDpsA);

    [Test]
    public void HiemalStormAloneDies()
        => Meteors(MeleeDpsA)
            .TeleportAt(12.4f, to: new(0, 0))
            .ShouldKillSomeone(ActionId.HiemalStormHit);

    [Test]
    public void TwoHiemalStormsDie()
        => Meteors(RegenHealer)
            .TeleportAt(12.4f, to: new(0, -9))
            .ShouldKillSomeone(ActionId.HiemalStormHit);

    [TestCase(StatusId.Burns, 8.5f, 8.5f)]
    [TestCase(StatusId.Frostbite, 0f, -12f)]
    public void StandingInAPuddleKills(ushort status, float x, float z)
        => Meteors(MeleeDpsA)
            .TeleportAt(15.0f, to: new(x, z))
            .ShouldDieOfStatus(status, MeleeDpsA);

    // Only whoever is being thrown crosses them unharmed.
    [Test]
    public void SteppingIntoAFireDuringTheKnockbackKills()
        => Meteors(MainTank)
            .TeleportAt(27.15f, to: new(8.5f, 8.5f))
            .ShouldDieOfStatus(StatusId.Burns, MainTank);

    [Test]
    public void EmptyFirstTowerKillsEveryone()
        => Meteors(MeleeDpsA)
            .TeleportAt(12.8f, to: new(-1, 0))
            .TeleportAt(14.5f, to: new(0, 0))
            .ShouldKill(ActionId.EternalConviction, PerRole.All);

    [Test]
    public void CometsOnOneSpotKillEveryone()
        => Meteors(MainTank)
            .FreezeAt(17.0f)
            .ShouldKill(ActionId.HolyImpact, PerRole.All);

    // Taken over before the outer players' knockback immunity, and knocked between two towers, clear
    // of the ice and the fires.
    [Test]
    public void EmptySecondTowerKillsEveryone()
        => Meteors(MeleeDpsA)
            .TeleportAt(24.0f, to: new(0.19f, 0.46f))
            .ShouldKill(ActionId.EternalConviction, PerRole.All);

    // Taken over as above.
    [Test]
    public void KnockedBackFromTooFarOutHitsTheWall()
        => Meteors(MeleeDpsA)
            .TeleportAt(24.0f, to: new(0.19f, 0.46f))
            .TeleportAt(27.2f, to: new(2.07f, -4.99f))
            .ShouldKill(TheEnvironment, MeleeDpsA);
}
