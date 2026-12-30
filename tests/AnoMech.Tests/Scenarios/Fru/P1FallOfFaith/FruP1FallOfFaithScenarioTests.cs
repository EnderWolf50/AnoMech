using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Fru.P1FallOfFaith;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P1FallOfFaith.FruP1FallOfFaithState;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Pinned: M1, OT, H2 and M2 tethered in that order, all of one element.
//
//   West: M1 (-6.1,0) with H2 (-12.6,0) behind, H1 and MT free. East, 3.1s later: OT (6.1,0), M2
//   (12.6,0), R and C free. Then H2 and M2 take the front, 5.6s and 5s after the first hits.
//   Fire: a 90 degree cone from the front one at the nearest, for four. Lightning: Sinsmite on the
//   front one, 0.33s later 120 degree cones from them at the nearest three.
public class FruP1FallOfFaithScenarioTests
{
    private static NegativeRun<FruP1FallOfFaithScenario> Faith(PartyRole player, bool fire)
        => Negative<FruP1FallOfFaithScenario>(player)
            .Overrides<FruP1FallOfFaithStateOverrides>(o =>
            {
                o.Tethered = [MeleeDpsA, OffTank, ShieldHealer, MeleeDpsB];
                for (var i = 0; i < Tethers; i++) o.Fire[i] = fire;
            });

    [Test]
    public void FireShortABodyKillsTheRest()
        => Faith(RegenHealer, fire: true)
            .TeleportAt(HitAt(0) - 0.2f, to: new(-2f, 10f))
            .ShouldKill(ActionId.Sinblaze, MeleeDpsA, ShieldHealer, MainTank);

    [Test]
    public void StandingTogetherForLightningKillsBoth()
        => Faith(RegenHealer, fire: false)
            .TeleportAt(LightningConesAt(0) - 0.2f, to: new(-6.4f, 4f))
            .ShouldKill(ActionId.BowShock, RegenHealer, MainTank);

    [Test]
    public void CaughtInTheOtherSidesConeDiesToTheNext()
        => Faith(PhysRangedDps, fire: false)
            .TeleportAt(LightningConesAt(0) - 0.2f, to: new(0f, -12f))
            .TeleportAt(LightningConesAt(0) + 0.5f, to: new(6.1f, -3.7f))
            .ShouldKill(ActionId.BowShock, PhysRangedDps);

    [Test]
    public void FettersHoldTheTetheredPlayer()
    {
        var held = false;
        var free = false;
        var run = ScenarioRun.Execute(typeof(FruP1FallOfFaithScenario), 0, seed: 1, new ScenarioRunOptions
        {
            Overrides = o => ((FruP1FallOfFaithStateOverrides)o).Tethered = [MeleeDpsA, OffTank, ShieldHealer, MeleeDpsB],
            Probe = p =>
            {
                if (p.Crossed(FettersAt(0) + 1f)) held = p.Member(MeleeDpsA)!.MovementLocked && !p.Member(MeleeDpsA)!.ActionsLocked;
                if (p.Crossed(FettersAt(0) + FettersDuration + 0.05f)) free = !p.Member(MeleeDpsA)!.MovementLocked;
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.That((held, free), Is.EqualTo((true, true)));
    }

    [TestCase(FallOfFaithTether.First)]
    [TestCase(FallOfFaithTether.Second)]
    [TestCase(FallOfFaithTether.Third)]
    [TestCase(FallOfFaithTether.Fourth)]
    [TestCase(FallOfFaithTether.None)]
    public void PlayerGetsTheTetherTheyPicked(FallOfFaithTether wanted)
    {
        for (var seed = 0; seed < 8; seed++)
        {
            FallOfFaithTether? got = null;
            var run = ScenarioRun.Execute(typeof(FruP1FallOfFaithScenario), 0, seed, new ScenarioRunOptions
            {
                PlayerRole = CasterDps,
                Overrides = o => ((FruP1FallOfFaithStateOverrides)o).PlayerTether = wanted,
                Probe = p =>
                {
                    for (var i = 0; i < Tethers; i++)
                        if (p.Crossed(TetherAt(i) + 0.05f) && got is null && p.Member(CasterDps)!.HasStatus(StatusId.Prey))
                            got = (FallOfFaithTether)i;
                },
            });
            Assert.That(run.Passed, Is.True, run.ToString);
            Assert.That(got ?? FallOfFaithTether.None, Is.EqualTo(wanted));
        }
    }
}
