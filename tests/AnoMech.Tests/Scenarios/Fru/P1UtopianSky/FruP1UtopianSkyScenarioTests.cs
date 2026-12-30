using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Fru.P1UtopianSky;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P1UtopianSky.FruP1UtopianSkyState;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Pinned: the north-south lane is safe and the northeast image raises its hand.
//
//   12.4 Burn Mark, 10y: MT (1.3,-19.0), the nearest is OT (12.5,-14.3).
//   21.3 Blasting Zone, 16y wide, on the other three lanes. MT's group is north, OT's south.
//   22.1 stacks of four (6y) at (0,-15.3) and (0,15.3), or a 5y circle on each: MT (0,-19),
//        RH (0,-12.8), M1 (5.6,-18.2), R (-5.6,-18.2), and the same turned south.
public class FruP1UtopianSkyScenarioTests
{
    private static NegativeRun<FruP1UtopianSkyScenario> Sky(PartyRole player, bool fire)
        => Negative<FruP1UtopianSkyScenario>(player)
            .Overrides<FruP1UtopianSkyStateOverrides>(o =>
            {
                o.Fire = fire;
                o.SafeLane = 0;
                o.RaisedImage = 1;
            });

    [Test]
    public void DpsNearestToThePowderMarkDies()
        => Sky(MeleeDpsA, fire: true)
            .TeleportAt(BurnMarkAt - 0.2f, to: new(-5f, -10f))
            .ShouldKill(ActionId.BurnMark, MeleeDpsA);

    [Test]
    public void PowderMarkGoesOffWhenItsHolderDies()
        => Sky(MainTank, fire: true)
            .TeleportAt(BurnMarkAt - 2f, to: new(-17.5f, -11.5f))
            .ShouldKill(TheEnvironment, MainTank)
            .ShouldKill(ActionId.BurnMark, PhysRangedDps);

    [Test]
    public void TanksTooCloseForBurnMarkDie()
        => Sky(OffTank, fire: true)
            .TeleportAt(BurnMarkAt - 0.2f, to: new(8f, -17f))
            .ShouldKill(ActionId.BurnMark, MainTank, OffTank);

    [TestCase(13.4f, -13.4f)]
    [TestCase(-13.4f, 13.4f)]
    [TestCase(18f, 0f)]
    [TestCase(0f, 5f)]
    public void OffTheSafeLaneDies(float x, float z)
        => Sky(PhysRangedDps, fire: false)
            .TeleportAt(LinesAt - 0.2f, to: new(x, z))
            .ShouldKill(ActionId.BlastingZone, PhysRangedDps);

    [Test]
    public void StackShortABodyKillsTheOthers()
        => Sky(PhysRangedDps, fire: true)
            .TeleportAt(StackSpreadAt - 0.2f, to: new(0f, 0f))
            .ShouldKill(ActionId.SinboundFire, MainTank, RegenHealer, MeleeDpsA);

    [Test]
    public void SpreadCirclesOverlappingKillBoth()
        => Sky(PhysRangedDps, fire: false)
            .TeleportAt(StackSpreadAt - 0.2f, to: new(-2f, -19f))
            .ShouldKill(ActionId.SinboundThunder, PhysRangedDps, MainTank);
}
