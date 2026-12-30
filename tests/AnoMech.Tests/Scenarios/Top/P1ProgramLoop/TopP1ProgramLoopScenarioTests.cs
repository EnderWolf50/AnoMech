using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top.P1ProgramLoop;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Every roll is pinned. Numbers: 1 OT RH, 2 SH C, 3 R M1, 4 M2 MT, the first of each on the first
// tower or free cardinal clockwise from north.
//
//   28.47 towers N (3,-12) OT and E (12,3) RH;     28.56 Blasters on R S (0,15) and M1 W (-15,0).
//   37.47 towers S (-3,12) SH and W (-12,-3) C;    37.52 Blasters on M2 N (0,-15) and MT E (15,0).
//   46.48 towers N (-3,-12) R and E (12,-3) M1;    46.49 Blasters on OT S and RH W.
//   55.48 towers S (3,12) M2 and W (-12,3) MT;     55.44 Blasters on SH N and C E.
public class TopP1ProgramLoopScenarioTests
{
    private static readonly PartyRole[] Numbered = [OffTank, RegenHealer, ShieldHealer, CasterDps, PhysRangedDps, MeleeDpsA, MeleeDpsB, MainTank];

    private static void Pin(TopP1ProgramLoopStateOverrides o)
    {
        for (var i = 0; i < Numbered.Length; i++) o.Number[Numbered[i]] = i / 2 + 1;
        o.Towers = [new(0, 1, true), new(2, 3, true), new(0, 1, false), new(2, 3, false)];
        o.FirstTetherHolders = [MainTank, OffTank];
    }

    private static NegativeRun<TopP1ProgramLoopScenario> Loop(PartyRole player)
        => Negative<TopP1ProgramLoopScenario>(player).Overrides<TopP1ProgramLoopStateOverrides>(Pin);

    [Test]
    public void DiesWalkingIntoWall()
        => Loop(MeleeDpsB)
            .TeleportAt(24f, to: new(0, 20.5f))
            .ShouldKill(TheEnvironment, MeleeDpsB);

    // The empty tower puts a Ruin on everyone, which the other soaker's own and then the Blasters
    // complete; the one who should have been in it walks into the wall as Looper runs out.
    [Test]
    public void AnEmptyTowerCostsItsSoakerTheOtherAndBothHolders()
        => Loop(RegenHealer)
            .TeleportAt(28f, to: new(13, -1.5f))
            .ShouldKill(ActionId.StorageViolationObliteration, OffTank)
            .ShouldKill(ActionId.Blaster_7B0A, PhysRangedDps, MeleeDpsA)
            .ShouldKill(TheEnvironment, RegenHealer)
            .ShouldKillNoOneElse();

    [Test]
    public void TheLastLooperWalksIntoTheWallTooAfterTheLastBlaster()
        => Loop(MainTank)
            .TeleportAt(55f, to: new(-1.5f, 13), facing: 0f)
            .ShouldKill(ActionId.StorageViolationObliteration, AllBut(MainTank))
            .ShouldKill(TheEnvironment, MainTank);

    // A second Looper in the tower takes its Ruin and is not ready for its own tether.
    [Test]
    public void SoakingOutOfTurnDiesToTheNextTether()
        => Loop(MainTank)
            .TeleportAt(28f, to: new(1.2f, -12))
            .TeleportAt(29.5f, to: new(-3, 0))
            .TeleportAt(35f, to: new(15, 0))
            .ShouldKill(ActionId.Blaster_7B0A, MainTank)
            .ShouldKillNoOneElse();

    [Test]
    public void SoakersWithoutALooperTakeNothing()
    {
        var run = ScenarioRun.Execute(typeof(TopP1ProgramLoopScenario), 0, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o => Pin((TopP1ProgramLoopStateOverrides)o),
            Takeovers = [new(37.3f, new Vector2(-3, 12), Bot: OffTank)],
        });
        Assert.That(run.Passed, run.ToString);
    }

    // The hit itself is survived; its Ruin is not gone by the next tower.
    [Test]
    public void StandingInAnothersBlasterDiesInTheNextTower()
        => Loop(CasterDps)
            .TeleportAt(28.2f, to: new(5, 15))
            .TeleportAt(29.5f, to: new(-12, -1.2f))
            .ShouldKill(ActionId.StorageViolationSolo, CasterDps)
            .ShouldKillNoOneElse();

    [Test]
    public void HoldingTheTetherByATowerKillsItsSoaker()
        => Loop(PhysRangedDps)
            .TeleportAt(28.2f, to: new(5, 13))
            .ShouldKill(ActionId.Blaster_7B0A, RegenHealer);

    [Test]
    public void HoldersInEachOthersBlasterDie()
        => Loop(MeleeDpsA)
            .TeleportAt(28.2f, to: new(-8, 8))
            .ShouldKill(ActionId.Blaster_7B0A, MeleeDpsA, PhysRangedDps);

    // M2 never comes for R's.
    [Test]
    public void ATetherNobodyTakesOverKillsItsHolder()
    {
        var run = ScenarioRun.Execute(typeof(TopP1ProgramLoopScenario), 0, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsB,
            Overrides = o => Pin((TopP1ProgramLoopStateOverrides)o),
            Takeovers = [new(28f, null)],
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Deaths.Select(death => death.Role), Has.Member(PhysRangedDps));
    }

    // M2 is on MT's tether first, and MT has to get to the other past M2 without taking it back.
    [TestCase(-2f, -4f)]
    [TestCase(-1.5f, -4f)]
    public void ATakerWhoGetsTheOthersTetherLeavesThemTheirOwn(float x, float z)
    {
        var run = ScenarioRun.Execute(typeof(TopP1ProgramLoopScenario), 0, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = OffTank,
            Overrides = o => Pin((TopP1ProgramLoopStateOverrides)o),
            Takeovers = [new(29.5f, new Vector2(-2, 0.3f), Bot: MeleeDpsB), new(29.5f, new Vector2(x, z), Bot: MainTank)],
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void ADeadHoldersTetherGoesToAnother()
    {
        var holders = 0;
        ScenarioRun.Execute(typeof(TopP1ProgramLoopScenario), 0, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = PhysRangedDps,
            Overrides = o => Pin((TopP1ProgramLoopStateOverrides)o),
            Takeovers = [new(24f, new Vector2(0, 20.5f))],
            StopAt = 25f,
            WriteArtifactsOnFailure = false,
            Probe = p => holders = PerRole.All.Count(role => p.Member(role) is { } member && member.IsAlive() && member.HasTetherInSlot0(TetherId.PassableTether)),
        });
        Assert.That(holders, Is.EqualTo(2));
    }

    [Test]
    public void TheEightTowerSpotsAreUsedOnceEachInTwoSetsPerSide()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var towers = new TopP1ProgramLoopState(new Rng(seed), SimParty.Empty, new()).Towers;
            Assert.That(towers.SelectMany(set => set.Cardinals.Select(set.Position)).Distinct().Count(), Is.EqualTo(8), $"seed {seed}");
            Assert.That(towers.Count(set => set.Clockwise), Is.EqualTo(2), $"seed {seed}");
        }
    }
}
