using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top.P6AlphaOmega;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Times are the phase's, whatever the start. Every roll is pinned: both Cosmo Arrows In first, both
// exaflares from N clockwise, proteans and spreads on MT OT RH SH first, wild charges on MT, flares
// on MT OT M1 and the stack on RH.
//
//   12.92 Cosmo Memory. 18.14 21.25 Flash Gale on MT (0,-7.5) and OT (11,11), the rest around (-7.5,7.5).
//   44.74 Cosmo Dive: MT (0,-7), OT (7,1), the rest around (-8.5,8.5).
//   55.70 exaflares from N NE E SE, first blasts 67.4-70.4; puddles from 65.73 every 2.005, 2.7 to land.
//   81.90 83.91 proteans 11.5y out; 90.23 wild charge south, OT (0,5.4), MT (0,7), the rest behind.
//   177.66 puddles in the middle. 182.83 183.86 188.84 189.87 spreads. 193.06 comets, 203.19 meteors enrage.
//   200.86 flares on MT E, OT S, M1 W, 18y out; stack north at 14.5.
//   212.73 228.90 Magic Number, 6 s to live.
public class TopP6AlphaOmegaScenarioTests
{
    private static Action<TopP6AlphaOmegaStateOverrides> Pinned(AlphaOmegaStart start, Action<TopP6AlphaOmegaStateOverrides>? tweak = null) => o =>
    {
        o.Start = start;
        for (var cast = 0; cast < 2; cast++)
        {
            o.ArrowsInFirst[cast] = true;
            o.ExaflareStarts[cast] = Direction.N;
            o.ExaflaresClockwise[cast] = true;
        }
        o.FirstProteans = o.FirstSpreads = [MainTank, OffTank, RegenHealer, ShieldHealer];
        o.WildChargeTarget = MainTank;
        foreach (var role in new[] { MainTank, OffTank, MeleeDpsA }) o.MeteorDuty[role] = MeteorDuty.Flare;
        o.MeteorDuty[RegenHealer] = MeteorDuty.Stack;
        tweak?.Invoke(o);
    };

    private static NegativeRun<TopP6AlphaOmegaScenario> From(AlphaOmegaStart start, PartyRole player, Action<TopP6AlphaOmegaStateOverrides>? tweak = null)
        => Negative<TopP6AlphaOmegaScenario>(player).Overrides(Pinned(start, tweak));

    private static ScenarioRun Run(AlphaOmegaStart start, PartyRole player, ScenarioRunOptions options, int seed = 1)
        => ScenarioRun.Execute(typeof(TopP6AlphaOmegaScenario), 0, seed, options with { PlayerRole = player, Overrides = o => Pinned(start)((TopP6AlphaOmegaStateOverrides)o) });

    private static void Press(ScenarioProbe p, PartyRole role)
    {
        var member = p.Member(role)!;
        JobActions.ApplyEffects(member, LimitBreakHandler.ActionId(((ISimPartyMember)member).ClassJob, 3), (ulong)member.GameObjectId, Random.Shared);
    }

    // -- Starts --

    [Test]
    public void EveryStartClearsFromEverySeat([Values] AlphaOmegaStart start, [Values] PartyRole player)
    {
        var run = ScenarioRun.Execute(typeof(TopP6AlphaOmegaScenario), 0, 7 * (int)start + (int)player,
            new ScenarioRunOptions { PlayerRole = player, Overrides = o => ((TopP6AlphaOmegaStateOverrides)o).Start = start });
        Assert.That(run.Passed, run.ToString);
    }

    [TestCase(AlphaOmegaStart.Beginning, StatusId.QuickeningDynamis, 3)]
    [TestCase(AlphaOmegaStart.CosmoArrow2, StatusId.BrilliantDynamis, 2)]
    [TestCase(AlphaOmegaStart.CosmoMeteor, StatusId.SparkOfDynamis, 3)]
    public void AStartPicksUpWhereThePhaseWouldBe(AlphaOmegaStart start, int meleeStatus, int bars)
    {
        var (status, filled, limitBreakGivesItBack) = (false, 0, false);
        Run(start, MainTank, new ScenarioRunOptions
        {
            StopAt = 1f,
            Probe = p =>
            {
                if (!p.Crossed(0.2f)) return;
                status = p.Member(MeleeDpsA)!.HasStatus((ushort)meleeStatus);
                filled = p.World.Party.LimitBreak.FilledBars;
                limitBreakGivesItBack = p.Member(CasterDps)!.HasStatus(StatusId.BrilliantDynamis);
            },
        });
        Assert.That(status);
        Assert.That(filled, Is.EqualTo(bars));
        Assert.That(limitBreakGivesItBack, Is.EqualTo(start != AlphaOmegaStart.Beginning));
    }

    // -- Limit breaks --

    [Test]
    public void CosmoMemoryKillsEveryoneWithoutATankLimitBreak()
        => From(AlphaOmegaStart.Beginning, MainTank).WithMitigationChecks().FreezeAt(8f)
            .ShouldKill(ActionId.CosmoMemory, PerRole.All);

    [Test]
    public void AMainTanksOwnPressCoversCosmoMemory()
    {
        var run = Run(AlphaOmegaStart.Beginning, MainTank, new ScenarioRunOptions
        {
            UserActionsEnabled = true, StopAt = 16f, Takeovers = [new Takeover(8f, null)],
            Probe = p => { if (p.Crossed(9f)) Press(p, MainTank); },
        });
        Assert.That(run.Passed, run.ToString);
    }

    // The player holds it past the strat's `due`; the one after it waits for the gauge.
    [TestCase(0, AlphaOmegaStart.CosmoMeteor, CasterDps, 180.65f, 185.1f)]
    [TestCase(0, AlphaOmegaStart.CosmoMeteor, CasterDps, 180.65f, 187.3f)]
    [TestCase(0, AlphaOmegaStart.MagicNumber, OffTank, 209.28f, 212.2f)]
    [TestCase(1, AlphaOmegaStart.MagicNumber, MainTank, 209.28f, 212.2f)]
    [TestCase(0, AlphaOmegaStart.Beginning, MainTank, 8.73f, 12.2f)]
    [TestCase(1, AlphaOmegaStart.Beginning, MainTank, 8.73f, 12.2f)]
    public void ALateButTimelyLimitBreakStillClears(int strat, AlphaOmegaStart start, PartyRole role, float due, float lands)
    {
        var landed = false;
        var run = ScenarioRun.Execute(typeof(TopP6AlphaOmegaScenario), strat, 5, new ScenarioRunOptions
        {
            PlayerRole = role,
            UserActionsEnabled = true,
            Overrides = o => ((TopP6AlphaOmegaStateOverrides)o).Start = start,
            Probe = p =>
            {
                var opening = TopP6AlphaOmegaState.TimeOf(start);
                if (p.Crossed(due - opening - 0.1f)) DebugBotControl.Enabled = false;
                if (p.Crossed(due - opening + 0.1f)) DebugBotControl.Enabled = true;
                if (!p.Crossed(lands - opening)) return;
                landed = p.World.Party.LimitBreak.FilledBars == 3;
                if (!landed) return;
                var member = p.Member(role)!;
                JobActions.Resolve(member, LimitBreakHandler.ActionId(((ISimPartyMember)member).ClassJob, 3), (ulong)member.GameObjectId, Random.Shared, Vector3.Zero);
            },
        });
        Assert.That(landed);
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void TheGaugeIsFullForTheSecondDiveAndAfterEveryLimitBreakUntilTheEnrage()
    {
        float[] limitBreaks = [8.73f, 156.38f, 165.74f, 180.65f, 190f, 209.28f, 215.42f, 225.09f, 231.2f, 253.12f];
        var full = new List<float>();
        var run = ScenarioRun.Execute(typeof(TopP6AlphaOmegaScenario), 0, 3, new ScenarioRunOptions
        {
            Probe = p =>
            {
                foreach (var time in limitBreaks)
                    if (p.Crossed(time - 0.05f) && p.World.Party.LimitBreak.FilledBars == 3) full.Add(time);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(full, Is.EqualTo(limitBreaks));
    }

    // From the press to the end of the animation.
    [Test]
    public void NobodyMovesDuringTheirOwnLimitBreak([Values(0, 1)] int strat, [Values(1, 2, 3)] int seed)
    {
        var (cosmoMemory, first, second) = strat == 0 ? (MainTank, OffTank, MainTank) : (MainTank, MainTank, OffTank);
        (PartyRole Role, float From, float Lasts)[] limitBreaks =
        [
            (cosmoMemory, 8.73f, 3.8f), (MeleeDpsA, 156.38f, 8.1f), (MeleeDpsB, 165.74f, 8.1f), (CasterDps, 180.65f, 12.5f), (PhysRangedDps, 190f, 8.1f),
            (first, 209.28f, 3.8f), (RegenHealer, 215.42f, 10f), (second, 225.09f, 3.8f), (ShieldHealer, 231.2f, 10f), (MeleeDpsA, 253.12f, 8.1f),
        ];
        var pressedAt = new Vector3[limitBreaks.Length];
        var moved = new HashSet<string>();
        var run = ScenarioRun.Execute(typeof(TopP6AlphaOmegaScenario), strat, seed, new ScenarioRunOptions
        {
            Probe = p =>
            {
                for (var i = 0; i < limitBreaks.Length; i++)
                {
                    var (role, from, lasts) = limitBreaks[i];
                    if (p.Crossed(from)) pressedAt[i] = p.Member(role)!.Position;
                    if (p.Time > from && p.Time < from + lasts && Vector3.Distance(p.Member(role)!.Position, pressedAt[i]) > 0.05f) moved.Add($"{role} after {from}");
                }
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(moved, Is.Empty);
    }

    [Test]
    public void TheCometsWipeThePartyWithoutTheCastersLimitBreak()
        => From(AlphaOmegaStart.CosmoMeteor, CasterDps).WithMitigationChecks().FreezeAt(180.4f - 169.5f)
            .ShouldKill(ActionId.CosmoMeteorEnrage, PerRole.All);

    [TestCase(0f, true)]
    [TestCase(6f, false)]
    public void ACastersLimitBreakClearsOnlyTheCometsItReaches(float east, bool clearsAll)
    {
        var standing = -1;
        Run(AlphaOmegaStart.CosmoMeteor, CasterDps, new ScenarioRunOptions
        {
            UserActionsEnabled = true, WriteArtifactsOnFailure = false, StopAt = 192.5f - 169.5f, Takeovers = [new Takeover(180.5f - 169.5f, null)],
            Probe = p =>
            {
                if (p.Crossed(185f - 169.5f))
                {
                    ((FakeLocalPlayerInput)Natives.PlayerInput).LastActionLocation = p.World.Coordinates.ToGlobal(new Vector3(east, 0f, 0f));
                    Press(p, CasterDps);
                }
                if (p.Crossed(192f - 169.5f)) standing = p.World.Children.OfType<SimEnemy>().Count(e => e is { BNpcBaseId: BNpcBaseId.CosmoComet, Dead: false });
            },
        });
        Assert.That(standing == 0, Is.EqualTo(clearsAll), $"{standing} comets left");
    }

    [Test]
    public void TheMeteorsWipeThePartyWithoutTheRangedLimitBreak()
        => From(AlphaOmegaStart.CosmoMeteor, PhysRangedDps, o => o.MeteorDuty[PhysRangedDps] = MeteorDuty.None).WithMitigationChecks()
            .FreezeAt(189.9f - 169.5f)
            .TeleportAt(194f - 169.5f, to: new(0f, -14.5f))
            .ShouldKill(ActionId.CosmoMeteorEnrage, PerRole.All);

    [TestCase(MainTank)]
    [TestCase(OffTank)]
    public void MagicNumberKillsEveryoneWithoutItsTankLimitBreak(PartyRole tank)
        => From(AlphaOmegaStart.MagicNumber, tank).WithMitigationChecks().FreezeAt((tank == OffTank ? 209f : 224.9f) - 203.5f)
            .ShouldKill(ActionId.MagicNumber, PerRole.All);

    [TestCase(RegenHealer)]
    [TestCase(ShieldHealer)]
    public void MagicNumberRunsOutWithoutItsHealerLimitBreak(PartyRole healer)
        => From(AlphaOmegaStart.MagicNumber, healer).WithMitigationChecks().FreezeAt((healer == RegenHealer ? 215f : 231f) - 203.5f)
            .ShouldDieOfStatus(StatusId.MagicNumber, PerRole.All);

    // -- Flash Gale --

    [Test]
    public void FlashGaleKillsWhoeverIsFarthestWhenTheOffTankIsNot()
        => From(AlphaOmegaStart.Beginning, OffTank).TeleportAt(17.9f, to: new(5f, 0f)).ShouldKillSomeone(ActionId.FlashGale);

    [Test]
    public void FlashGaleSplashesAroundTheMainTank()
        => From(AlphaOmegaStart.Beginning, MeleeDpsA).TeleportAt(17.9f, to: new(3f, -7.5f)).ShouldKill(ActionId.FlashGale, MeleeDpsA);

    [Test]
    public void FlashGaleTurnsToTheNearestOnceTheMainTankIsDown()
        => From(AlphaOmegaStart.Beginning, MainTank).TeleportAt(16f, to: new(0f, -21f))
            .ShouldKill(TheEnvironment, MainTank).ShouldKillSomeone(ActionId.FlashGale);

    [Test]
    public void FlashGaleFollowsAProvoke()
    {
        SimCharacter? target = null;
        Run(AlphaOmegaStart.Beginning, OffTank, new ScenarioRunOptions
        {
            StopAt = 18f, UserActionsEnabled = true,
            Probe = p =>
            {
                var boss = p.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.AlphaOmega);
                if (p.Crossed(16f)) JobActions.ApplyEffects(p.Member(OffTank)!, JobActions.Provoke, (ulong)boss!.GameObjectId, Random.Shared);
                if (p.Crossed(17f)) target = boss!.Target;
            },
        });
        Assert.That((target as ISimPartyMember)?.Role, Is.EqualTo(OffTank));
    }

    // -- Cosmo Arrow --

    [TestCase(true, 0f, 12f)]
    [TestCase(false, 14f, 14f)]
    public void DiesToTheFirstArrows(bool inFirst, float x, float z)
        => From(AlphaOmegaStart.CosmoArrow1, RegenHealer, o => o.ArrowsInFirst[0] = inFirst).TeleportAt(28f - 13.5f, to: new(x, z))
            .ShouldKill(ActionId.CosmoArrowOmen, RegenHealer);

    [TestCase(true, 31f, 7f)]
    [TestCase(true, 33f, 12f)]
    [TestCase(true, 37f, 2f)]
    [TestCase(false, 33f, 7f)]
    [TestCase(false, 35f, 12f)]
    public void DiesToTheRollingArrows(bool inFirst, float time, float offset)
        => From(AlphaOmegaStart.CosmoArrow1, RegenHealer, o => o.ArrowsInFirst[0] = inFirst).TeleportAt(time - 13.5f, to: new(-offset, offset))
            .ShouldKill(ActionId.CosmoArrowDamage, RegenHealer);

    // -- Cosmo Dive --

    [Test]
    public void ANonTankNearestToAlphaOmegaDiesToCosmoDive()
        => From(AlphaOmegaStart.CosmoArrow1, ShieldHealer).TeleportAt(44.4f - 13.5f, to: new(-4f, 1f)).ShouldKill(ActionId.CosmoDive_7BA7, ShieldHealer);

    [Test]
    public void TheCosmoDiveStackGoesOnTheFarthest()
        => From(AlphaOmegaStart.CosmoArrow1, ShieldHealer).TeleportAt(44.4f - 13.5f, to: new(13f, 13f)).ShouldKill(ActionId.CosmoDive_7BA8, ShieldHealer);

    // -- Unlimited Wave Cannon --

    [TestCase(67f, 0f, -17f, ActionId.WaveCannon_7BAD)]
    [TestCase(68.6f, 0f, -16f, ActionId.WaveCannon_7BAE)]
    [TestCase(70.6f, 0f, 1f, ActionId.WaveCannon_7BAE)]
    public void DiesToAnExaflare(float time, float x, float z, uint action)
        => From(AlphaOmegaStart.UnlimitedWaveCannon1, CasterDps).TeleportAt(time - 48f, to: new(x, z)).ShouldKill(action, CasterDps);

    [Test]
    public void DiesStandingInTheFirstPuddles()
        => From(AlphaOmegaStart.UnlimitedWaveCannon1, CasterDps).FreezeAt(66f - 48f).ShouldKill(ActionId.WaveCannon_7BAF, CasterDps);

    // -- Wave Cannon --

    [Test]
    public void ASharedProteanKillsBoth()
        => From(AlphaOmegaStart.WaveCannon1, RegenHealer).TeleportAt(81.5f - 77f, to: new(0.5f, -11f)).ShouldKill(ActionId.WaveCannonProtean, RegenHealer, MainTank);

    [Test]
    public void TheWildChargeKillsEveryoneWithOneMissing()
        => From(AlphaOmegaStart.WaveCannon1, RegenHealer).TeleportAt(89f - 77f, to: new(-10f, 0f)).ShouldKill(ActionId.WaveCannonWildCharge, AllBut(RegenHealer));

    [Test]
    public void TheWildChargeKillsEveryoneWithOneDead()
        => From(AlphaOmegaStart.WaveCannon1, RegenHealer).TeleportAt(86f - 77f, to: new(-21f, 0f))
            .ShouldKill(TheEnvironment, RegenHealer).ShouldKill(ActionId.WaveCannonWildCharge, AllBut(RegenHealer));

    [Test]
    public void ANonTankInFrontOfTheWildChargeDies()
        => From(AlphaOmegaStart.WaveCannon1, RegenHealer).TeleportAt(89f - 77f, to: new(0f, 4f)).ShouldKill(ActionId.WaveCannonWildCharge, RegenHealer);

    [TestCase(false)]
    [TestCase(true)]
    public void TheTankInFrontOfTheWildChargeLivesOnAnInvulnerability(bool presses)
    {
        var run = Run(AlphaOmegaStart.WaveCannon1, OffTank, new ScenarioRunOptions
        {
            UserActionsEnabled = true, StopAt = 92f - 77f, WriteArtifactsOnFailure = false, Takeovers = [new Takeover(83.5f - 77f, null), new Takeover(84.6f - 77f, new Vector2(0f, 5.4f))],
            Probe = p =>
            {
                var tank = p.Member(OffTank)!;
                if (presses && p.Crossed(86f - 77f))
                    JobActions.ApplyEffects(tank, JobActions.InvulnerabilityOf(((ISimPartyMember)tank).ClassJob)!.Value, (ulong)tank.GameObjectId, Random.Shared);
            },
        });
        Assert.That(run.Deaths.Select(d => (d.Role, d.ActionId)), Is.EqualTo(presses ? [] : new[] { (OffTank, (uint?)ActionId.WaveCannonWildCharge) }), run.ToString);
    }

    // -- Cosmo Meteor --

    [Test]
    public void DiesStayingInTheMeteorPuddles()
        => From(AlphaOmegaStart.CosmoMeteor, RegenHealer).FreezeAt(178f - 169.5f).ShouldKill(ActionId.CosmoMeteorPuddle, RegenHealer);

    [Test]
    public void TouchingSpreadsKillBoth()
        => From(AlphaOmegaStart.CosmoMeteor, RegenHealer).TeleportAt(182.5f - 169.5f, to: new(0f, 12f)).ShouldKill(ActionId.CosmoMeteorSpread, RegenHealer, OffTank);

    // Two flares 5y apart: neither outlives the other's.
    [Test]
    public void TwoFlaresTogetherKillEachOther()
        => From(AlphaOmegaStart.CosmoMeteor, OffTank).TeleportAt(199f - 169.5f, to: new(18f, 5f)).ShouldKill(ActionId.CosmoMeteorFlare, OffTank, MainTank);

    [Test]
    public void AFlareInTheStackKillsTheStack()
        => From(AlphaOmegaStart.CosmoMeteor, OffTank).TeleportAt(199f - 169.5f, to: new(0f, -12f))
            .ShouldKill(ActionId.CosmoMeteorFlare, RegenHealer, ShieldHealer, MeleeDpsB, PhysRangedDps, CasterDps);

    [Test]
    public void TheStackKillsWithOneMissing()
        => From(AlphaOmegaStart.CosmoMeteor, ShieldHealer).TeleportAt(199f - 169.5f, to: new(0f, 0f))
            .ShouldKill(ActionId.CosmoMeteorStack, RegenHealer, MeleeDpsB, PhysRangedDps, CasterDps);

    // -- Rolls --

    [Test]
    public void EachSeatGetsTheMeteorDutyItAskedFor([Values] MeteorDuty duty, [Values(1, 2, 3)] int seed)
    {
        FakeGame.Install();
        PerRole.ForceSeats = true;
        var overrides = new TopP6AlphaOmegaStateOverrides();
        overrides.MeteorDuty[MeleeDpsB] = duty;
        var state = new TopP6AlphaOmegaState(new Rng(seed), new SimParty(), overrides);
        Assert.That(state.FlareTargets, Is.Unique.And.Count.EqualTo(3));
        Assert.That(state.FlareTargets, Does.Not.Contain(state.StackTarget));
        Assert.That(state.FlareTargets.Contains(MeleeDpsB), Is.EqualTo(duty == MeteorDuty.Flare));
        Assert.That(state.StackTarget == MeleeDpsB, Is.EqualTo(duty == MeteorDuty.Stack));
    }
}
