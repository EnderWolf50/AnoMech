using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P1TurnOfTheHeavens;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P1TurnOfTheHeavens.FruP1TurnOfTheHeavensState;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Pinned: the east is safe, RH and M2 are tethered.
//
//   Cones on the clock spots 8y out, half a step clockwise for lightning (or the pairs meeting between
//   two for fire). MT's group at (0,-13) and OT's at (0,13) for the lightning line and Burnout, then
//   a north-south row at x 10, supports to (2.2,-5.3) and DPS to (2.2,5.3) for the push, 15y out and back
//   to stack at (4.8,-+5.3).
public class FruP1TurnOfTheHeavensScenarioTests
{
    private static NegativeRun<FruP1TurnOfTheHeavensScenario> Heavens(PartyRole player, bool pairs = true)
        => Negative<FruP1TurnOfTheHeavensScenario>(player)
            .Overrides<FruP1TurnOfTheHeavensStateOverrides>(o =>
            {
                o.Pairs = pairs;
                o.SafeEast = true;
                o.Tethered = [RegenHealer, MeleeDpsB];
            });

    [Test]
    public void SharingAFirstConeKillsBoth()
        => Heavens(CasterDps)
            .TeleportAt(ConesAt(0) - 0.2f, to: new(0.5f, -8f))
            .ShouldKill(ActionId.CyclonicBreakFirst, CasterDps, MainTank);

    [Test]
    public void StayingWhereTheConeWentDies()
        => Heavens(OffTank)
            .FreezeAt(ConesAt(0) - 0.2f)
            .ShouldKill(ActionId.CyclonicBreakRest, OffTank);

    [Test]
    public void NotFollowingTheTurningConesDies()
        => Heavens(OffTank, pairs: false)
            .FreezeAt(ConesAt(2) - 0.2f)
            .ShouldKill(ActionId.CyclonicBreakRest, OffTank);

    [Test]
    public void SpreadCirclesOverlappingKillBoth()
        => Heavens(MainTank, pairs: false)
            .TeleportAt(ConesAt(1) - 0.1f, to: new(7.4f, -7.4f * 0.42f - 1f))
            .ShouldKill(ActionId.SinsmiteSpread, MainTank, CasterDps);

    [Test]
    public void InTheLightningLineDies()
        => Heavens(PhysRangedDps)
            .TeleportAt(LightningLineAt - 0.2f, to: new(0f, -4f))
            .ShouldKill(ActionId.BurntStrikeLightning, PhysRangedDps);

    [Test]
    public void BesideTheLightningLineDiesToBurnout()
        => Heavens(PhysRangedDps)
            .TeleportAt(LightningLineAt - 0.2f, to: new(0f, -8f))
            .ShouldKill(ActionId.Burnout, PhysRangedDps);

    [Test]
    public void InTheFireLineDies()
        => Heavens(CasterDps)
            .TeleportAt(FireLineAt - 0.2f, to: new(4f, 5f))
            .ShouldKill(ActionId.BurntStrikeFire, CasterDps);

    [Test]
    public void PushedToTheWrongSideDiesToALargeHalo()
        => Heavens(ShieldHealer)
            .TeleportAt(BlastburnAt - 0.2f, to: new(-2f, -5.3f))
            .ShouldKill(ActionId.BrightfireLarge, ShieldHealer);

    [Test]
    public void PushedOutOfTheArenaFromTooFarOut()
        => Heavens(ShieldHealer)
            .TeleportAt(BlastburnAt - 0.2f, to: new(8.5f, -5.3f))
            .ShouldKill(TheEnvironment, ShieldHealer);

    [Test]
    public void StandingInASmallHaloDies()
        => Heavens(CasterDps)
            .TeleportAt(HalosAt - 0.2f, to: new(14f, 2f))
            .ShouldKill(ActionId.BrightfireSmall, CasterDps);

    [Test]
    public void StackShortABodyKillsTheRest()
        => Heavens(CasterDps)
            .TeleportAt(StacksAt - 0.2f, to: new(12f, 0f))
            .ShouldKill(ActionId.SinsmokeBoundOfFaith, MeleeDpsA, MeleeDpsB, PhysRangedDps);

    [Test]
    public void TetheredPlayerDyingKillsEveryone()
        => Heavens(RegenHealer)
            .TeleportAt(FireLineAt - 0.2f, to: new(0f, 0f))
            .ShouldKill(ActionId.BurntStrikeFire, RegenHealer)
            .ShouldKill(ActionId.FatedBurnMark, AllBut(RegenHealer));

    [Test]
    public void PlayerGetsTheTetherTheyPicked([Values] bool wanted, [Range(0, 5)] int seed)
    {
        bool? got = null;
        var run = ScenarioRun.Execute(typeof(FruP1TurnOfTheHeavensScenario), 0, seed, new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            Overrides = o => ((FruP1TurnOfTheHeavensStateOverrides)o).PlayerTethered = wanted,
            Probe = p =>
            {
                if (p.Crossed(TetherAt + 0.1f)) got = p.Member(CasterDps)!.HasStatus(StatusId.FatedBurnMark);
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.That(got, Is.EqualTo(wanted));
    }

    // Either way the large ones are of the element cast and leave the picked side.
    [Test]
    public void LargeHalosAreOfTheElementCastAndOffTheSafeSide([Values] bool fire, [Values] bool safeEast)
    {
        FruP1TurnOfTheHeavensState? state = null;
        var run = ScenarioRun.Execute(typeof(FruP1TurnOfTheHeavensScenario), 0, seed: 1, new ScenarioRunOptions
        {
            StopAt = 0.5f,
            Probe = p => state ??= new FruP1TurnOfTheHeavensState(new Rng(1), p.World.Party, new() { Fire = fire, SafeEast = safeEast }),
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        for (var halo = 0; halo < Halos; halo++)
        {
            Assert.That(state!.IsLarge(halo), Is.EqualTo(state.IsFire(halo) == fire));
            if (halo % 4 != 0) Assert.That(HaloPosition(halo).X > 0f, Is.EqualTo(state.IsLarge(halo) != safeEast));
        }
        Assert.That(state!.IsLarge(0), Is.EqualTo(safeEast), "north goes with the west");
        Assert.That(state.IsLarge(4), Is.EqualTo(!safeEast), "south goes with the east");
    }
}
