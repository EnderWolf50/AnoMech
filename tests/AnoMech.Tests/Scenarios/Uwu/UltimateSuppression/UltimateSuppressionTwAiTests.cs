using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Uwu.UltimateSuppression;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// MT's limit break 3 goes off at 14.90 and 20.95, so the party is covered until about 28.95: the
// Eruptions (17.2 to 23.2), Garuda's Mistral Song, both Feather Rains (24.8, 26.8), the Whirlwinds
// and the first laser (27.2). The lasers at 31.33 and 35.45 and the Feather Rain at 43.17 are not.
public class UltimateSuppressionTwAiTests
{
    private const int NewMinto = 1;

    private static readonly uint[] Lasers =
        [ActionId.AetherochemicalLaserCenter, ActionId.AetherochemicalLaserRight, ActionId.AetherochemicalLaserLeft];
    private static readonly PartyRole[] NonTanks = [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    // Light Pillar, two Mistral Songs, two Eruptions, then the gaol.
    private static List<PartyRole> GaolOn(PartyRole gaoled) => [.. NonTanks.Where(role => role != gaoled), gaoled];

    private static NegativeRun<UltimateSuppressionScenario> Suppression(PartyRole player, uint secondLaser = ActionId.AetherochemicalLaserCenter)
        => Negative<UltimateSuppressionScenario>(player, NewMinto).Overrides<UltimateSuppressionStateOverrides>(o =>
        {
            o.Assignments = GaolOn(RegenHealer);
            o.Lasers = [ActionId.AetherochemicalLaserCenter, secondLaser, ActionId.AetherochemicalLaserCenter];
            o.LandslideBait = CasterDps;
        });

    private static ScenarioRun Run(PartyRole player, ScenarioRunOptions options, Action<UltimateSuppressionStateOverrides>? overrides = null)
        => ScenarioRun.Execute(typeof(UltimateSuppressionScenario), NewMinto, Random.Shared.Next(), options with
        {
            PlayerRole = player,
            Overrides = o => overrides?.Invoke((UltimateSuppressionStateOverrides)o),
        });

    [Test]
    public void EverySeatClearsWithMitigationRequired([Values] PartyRole player, [Values] bool required)
    {
        var run = Run(player, new ScenarioRunOptions { UserActionsEnabled = required });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void AnyoneCanBeGaoledUnderAnySecondLaser(
        [Values(RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps)] PartyRole gaoled, [Range(0, 2)] int second)
    {
        var run = Run(gaoled, new ScenarioRunOptions(), o =>
        {
            o.Assignments = GaolOn(gaoled);
            o.Lasers = [Lasers[0], Lasers[second], Lasers[0]];
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void TitanMayTurnToAnyoneForTheLandslide([Values] PartyRole bait)
    {
        var run = Run(CasterDps, new ScenarioRunOptions(), o => o.LandslideBait = bait);
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void ThePartyStandsWhereTheGuideShows([Values] PartyRole player)
    {
        var misplaced = new List<string>();
        void Expect(ScenarioProbe p, float time, Vector2 spot, params PartyRole[] roles)
        {
            if (!p.Crossed(time)) return;
            foreach (var role in roles)
                if (p.Member(role) is { } member && Vector2.Distance(new(member.Position.X, member.Position.Z), spot) is var off and > 0.5f)
                    misplaced.Add($"{role} at {time}: {off:F1}y off");
        }

        var run = Run(player, new ScenarioRunOptions
        {
            Probe = p =>
            {
                Expect(p, 14f, new(4.4f, 4.4f), MainTank);
                Expect(p, 14f, new(-3.6f, -3.6f), OffTank);
                Expect(p, 24.6f, new(0f, -8.8f), NonTanks.Where(role => role != RegenHealer).ToArray());
                Expect(p, 32.6f, new(-8.8f, -2.6f), AllBut(OffTank));
                Expect(p, 34.6f, new(-14.9f, -3.4f), AllBut(OffTank));
                Expect(p, 38.6f, new(-8.8f, -2.6f), AllBut(OffTank));
                Expect(p, 38.6f, new(-11.6f, -8.4f), OffTank);
            },
        }, o => o.Assignments = GaolOn(RegenHealer));
        Assert.That(run.Passed, run.ToString);
        Assert.That(misplaced, Is.Empty);
    }

    [Test]
    public void AMainTankWhoNeverPressesTheLimitBreakLosesThePartyToEruption()
        => Suppression(MainTank)
            .WithMitigationChecks()
            .FreezeAt(12f)
            .ShouldKillSomeone(ActionId.EruptionPuddle);

    [Test]
    public void ALateFirstLimitBreakLosesThePartyToEruption()
        => Suppression(MainTank)
            .WithMitigationChecks()
            .FreezeAt(12f)
            .At(17.6f, Press)
            .ShouldKillSomeone(ActionId.EruptionPuddle);

    [Test]
    public void AMainTankWhoPressesOnlyOnceLosesThePartyAfterItRunsOut()
        => Suppression(MainTank)
            .WithMitigationChecks()
            .FreezeAt(12f)
            .At(14.9f, Press)
            .ShouldKillSomeone(ActionId.EruptionPuddle);

    [TestCase(true)]
    [TestCase(false)]
    public void TheMainTanksOwnPressesCoverTheParty(bool required)
    {
        var barsBetweenPresses = 0;
        var run = Run(MainTank, new ScenarioRunOptions
        {
            UserActionsEnabled = required,
            Takeovers = [new Takeover(12f, null)],
            StopAt = 28.5f,
            Probe = p =>
            {
                if (p.Crossed(20.5f)) barsBetweenPresses = p.World.Party.LimitBreak.FilledBars;
                if (required && (p.Crossed(15.1f) || p.Crossed(21.2f))) Press(p);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(barsBetweenPresses, Is.EqualTo(3), "the Eruptions fill the gauge again");
    }

    [Test]
    public void TheEruptionsFillTheGaugeOnlyOnce()
    {
        int? barsAfterBoth = null;
        var run = Run(CasterDps, new ScenarioRunOptions { Probe = p => { if (p.Crossed(25f)) barsAfterBoth = p.World.Party.LimitBreak.FilledBars; } });
        Assert.That(run.Passed, run.ToString);
        Assert.That(barsAfterBoth, Is.Zero);
    }

    private static void Press(ScenarioProbe p)
    {
        var tank = p.Member(MainTank)!;
        JobActions.ApplyEffects(tank, LimitBreakHandler.ActionId(((ISimPartyMember)tank).ClassJob, 3), (ulong)tank.GameObjectId, Random.Shared);
    }

    // The limit break has run out: the centre line runs from Ultima's corner through the middle.
    [Test]
    public void TheSecondLaserKillsAnyoneStillInTheMiddle()
        => Suppression(MeleeDpsA)
            .TeleportAt(30.5f, to: new(0, 0))
            .ShouldKill(ActionId.AetherochemicalLaserCenter, MeleeDpsA);

    [Test]
    public void AGaoledPlayerWhoStaysDiesToTheSecondLaser()
        => Suppression(RegenHealer)
            .FreezeAt(29f)
            .ShouldKill(ActionId.AetherochemicalLaserCenter, RegenHealer);

    [Test]
    public void LightPillarsHurtButDoNotKillAfterTheLimitBreak()
    {
        var run = Run(RegenHealer, new ScenarioRunOptions { Takeovers = [new Takeover(28.9f, new Vector2(-8.8f, -2.6f))], StopAt = 31f },
            o => o.Assignments = [ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps, RegenHealer]);
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void TheOffTankHasThermalLowAndTakesMesohigh()
    {
        PartyRole[] before = [], after = [];
        var run = Run(OffTank, new ScenarioRunOptions
        {
            Probe = p =>
            {
                if (p.Crossed(32f)) before = WithThermalLow(p);
                if (p.Crossed(39.5f)) after = WithThermalLow(p);
            },
        }, o => o.ThermalLowHealer = ShieldHealer);
        Assert.That(run.Passed, run.ToString);
        Assert.That(before, Is.EquivalentTo(new[] { OffTank, ShieldHealer }));
        Assert.That(after, Is.EquivalentTo(new[] { ShieldHealer }));
    }

    private static PartyRole[] WithThermalLow(ScenarioProbe p)
        => PerRole.All.Where(role => p.Member(role)?.FindStatus(StatusId.ThermalLow) != null).ToArray();

    [Test]
    public void StayingAtDAfterTheLastFeatherRainCryKills()
        => Suppression(CasterDps)
            .Overrides<UltimateSuppressionStateOverrides>(o => o.FeatherRainTargets = [CasterDps, MainTank, OffTank, MeleeDpsA, MeleeDpsB])
            .FreezeAt(41f)
            .ShouldKill(ActionId.FeatherRain, CasterDps);
}
