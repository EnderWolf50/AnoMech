using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top.P1Pantokrator;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Every roll is pinned. Numbers: 1 RH OT, 2 C SH, 3 M1 R, 4 MT M2, the first of each on the north
// side. The first flames point east and west and turn clockwise.
//
//   22.0 missiles on RH and OT; stacks on M1 (north side) and R, each group at 41° past its side.
//   48.8 Wave Cannons on R (W), C (E) and SH (117°); 57.8 on RH (243°), M1 (202°) and M2 (158°).
public class TopP1PantokratorScenarioTests
{
    private static readonly PartyRole[] Numbered = [RegenHealer, OffTank, CasterDps, ShieldHealer, MeleeDpsA, PhysRangedDps, MainTank, MeleeDpsB];

    private static void Pin(TopP1PantokratorStateOverrides o)
    {
        for (var i = 0; i < Numbered.Length; i++) o.Number[Numbered[i]] = i / 2 + 1;
        o.FirstFlames = 3;
        o.Clockwise = true;
        o.WaveCannonTargets = [PhysRangedDps, CasterDps, ShieldHealer, RegenHealer, MeleeDpsA, MeleeDpsB];
    }

    private static NegativeRun<TopP1PantokratorScenario> Walk(PartyRole player)
        => Negative<TopP1PantokratorScenario>(player).Overrides<TopP1PantokratorStateOverrides>(Pin);

    [Test]
    public void DiesWalkingIntoWall()
        => Walk(MeleeDpsB)
            .TeleportAt(8f, to: new(0, 20.5f))
            .ShouldKill(TheEnvironment, MeleeDpsB);

    [Test]
    public void AMissileInTheGroupKillsItsStack()
        => Walk(RegenHealer)
            .TeleportAt(21.7f, to: At(41, 12.25f))
            .ShouldKill(ActionId.CondensedWaveCannonKyrios, RegenHealer, CasterDps, MeleeDpsA, MainTank);

    [Test]
    public void AStackOneShortKillsTheOthers()
        => Walk(CasterDps)
            .TeleportAt(21.7f, to: At(70, 8))
            .ShouldKill(ActionId.CondensedWaveCannonKyrios, MeleeDpsA, MainTank)
            .ShouldKillNoOneElse();

    [Test]
    public void TwoWaveCannonsOnOneSpotKillBoth()
        => Walk(ShieldHealer)
            .TeleportAt(48f, to: At(90, 9))
            .ShouldKill(ActionId.WaveCannonKyrios, ShieldHealer, CasterDps)
            .ShouldKillNoOneElse();

    [Test]
    public void AnothersWaveCannonMakesYourOwnLethal()
        => Walk(MeleeDpsA)
            .TeleportAt(48f, to: At(90, 9))
            .TeleportAt(50f, to: At(202, 9))
            .ShouldKill(ActionId.WaveCannonKyrios, MeleeDpsA)
            .ShouldKillNoOneElse();

    [Test]
    public void TheFarthestPlayerTakesTheDiffuseWaveCannon()
        => Walk(PhysRangedDps)
            .TeleportAt(48f, to: At(270, 17))
            .ShouldKill(ActionId.DiffuseWaveCannonKyrios, PhysRangedDps, RegenHealer);

    [Test]
    public void ATankWithoutInvulnerabilityDies()
        => Walk(MainTank)
            .WithMitigationChecks()
            .TeleportAt(43f, to: At(0, 13.4f))
            .ShouldKill(ActionId.DiffuseWaveCannonKyrios, MainTank);

    [Test]
    public void StandingInTheFlamesFailsTheRunWithDamageDown()
        => Hit(new Takeover(15.5f, At(90, 10)), "Flame Thrower hit R2");

    // Where the group stood 2.7s before.
    [Test]
    public void StandingInABallisticImpactFailsTheRunWithDamageDown()
        => Hit(new Takeover(24.1f, At(41, 12.25f)), "Ballistic Impact hit R2");

    private static void Hit(Takeover mistake, string reason)
    {
        var weakened = false;
        var run = ScenarioRun.Execute(typeof(TopP1PantokratorScenario), 0, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            Overrides = o => Pin((TopP1PantokratorStateOverrides)o),
            Takeovers = [mistake],
            StopAt = mistake.At + 1.5f,
            WriteArtifactsOnFailure = false,
            Probe = p => weakened = p.Member(CasterDps)!.HasStatus(StatusId.DamageDown),
        });
        Assert.Multiple(() =>
        {
            Assert.That(run.MechanicFailures.Select(failure => failure.Reason).Distinct(), Is.EqualTo(new[] { reason }), run.ToString);
            Assert.That(weakened, Is.True);
            Assert.That(run.Deaths, Is.Empty);
        });
    }

    // Of the first round's two missiles (number 1) and two stacks (number 3), the dead one's stays away.
    [TestCase(0, ActionId.GuidedMissileKyrios)]
    [TestCase(4, ActionId.CondensedWaveCannonKyrios)]
    public void TheDeadGetNoMissileAndNoStack(int seat, uint actionId)
    {
        var cast = 0;
        void Count(AoeQuery query)
        {
            if (query.ActionId == actionId) cast++;
        }

        AoeQuery.Evaluated += Count;
        try
        {
            var run = ScenarioRun.Execute(typeof(TopP1PantokratorScenario), 0, seed: 1, new ScenarioRunOptions
            {
                PlayerRole = Numbered[seat],
                Overrides = o => Pin((TopP1PantokratorStateOverrides)o),
                Takeovers = [new(20f, new Vector2(0, 20.5f))],
                StopAt = 22.9f,
                WriteArtifactsOnFailure = false,
            });
            Assert.That(run.Deaths[0].Role, Is.EqualTo(Numbered[seat]));
        }
        finally
        {
            AoeQuery.Evaluated -= Count;
        }
        Assert.That(cast, Is.EqualTo(1));
    }

    [Test]
    public void EveryRollComesUp()
    {
        var states = Enumerable.Range(0, 200).Select(seed => new TopP1PantokratorState(new Rng(seed), SimParty.Empty, new())).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(states.Select(state => (state.FirstFlames, state.Clockwise)).Distinct().Count(), Is.EqualTo(12));
            Assert.That(states.Select(state => state.WaveCannonTargets), Is.All.EquivalentTo(AllBut(MainTank, OffTank)));
            Assert.That(states.SelectMany(state => state.WaveCannonTargets.Take(3)).Distinct(), Is.EquivalentTo(AllBut(MainTank, OffTank)));
            Assert.That(states.SelectMany(state => state.WaveCannonTargets.Skip(3)).Distinct(), Is.EquivalentTo(AllBut(MainTank, OffTank)));
        });
    }

    private static Vector2 At(float bearing, float radius)
        => new(radius * MathF.Sin(bearing * MathF.PI / 180f), -radius * MathF.Cos(bearing * MathF.PI / 180f));
}
