using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Uwu.UltimaOrbs;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Ultima lands about 9.6 and Aetheric Boom 19.8, when the orbs appear. Three pairs fuse at 23.8 and
// the north-west one at 31.8. Orbs go off within 1.5y of a player: about 22.4 and 30.5.
public class UltimaOrbsTwAiTests
{
    private static readonly PartyRole[] TheOtherSix = [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    // Shield Wall, Rampart and a Paladin's own: 72% together, 52% on Rampart and Guardian alone.
    private const ushort ShieldWall = 194;
    private const ushort Rampart = 1191;
    private const ushort Guardian = 3829;
    private const ushort HolySheltron = 2674;
    private const ushort KnightsResolve = 2675;
    private const ushort HallowedGround = 82;

    private static NegativeRun<UltimaOrbsScenario> Orbs(PartyRole player) => Negative<UltimaOrbsScenario>(player);

    private static ScenarioRun Run(PartyRole player, ScenarioRunOptions options)
        => ScenarioRun.Execute(typeof(UltimaOrbsScenario), 0, Random.Shared.Next(), options with { PlayerRole = player });

    private static Vector2 Flat(SimCharacter member) => new(member.Position.X, member.Position.Z);

    [Test]
    public void ThePartyStandsWhereTheGuideShows([Values] PartyRole player)
    {
        var misplaced = new List<string>();
        void Expect(ScenarioProbe p, float time, Vector2 spot, params PartyRole[] roles)
        {
            if (!p.Crossed(time)) return;
            foreach (var role in roles)
                if (p.Member(role) is { } member && Vector2.Distance(Flat(member), spot) is var off and > 0.5f)
                    misplaced.Add($"{role} at {time}: {off:F1}y off");
        }

        var run = Run(player, new ScenarioRunOptions
        {
            Probe = p =>
            {
                Expect(p, 19.7f, new(2f, -2f), MainTank);
                Expect(p, 19.7f, new(2f, 2f), OffTank);
                Expect(p, 19.7f, new(-2f, 2f), TheOtherSix);
                Expect(p, 22f, new(8.2f, -8.2f), MainTank);
                Expect(p, 22f, new(8.2f, 8.2f), OffTank);
                Expect(p, 22f, new(-8.2f, 8.2f), TheOtherSix);
                Expect(p, 28f, new(-8.2f, -8.2f), MainTank);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(misplaced, Is.Empty);
    }

    [Test]
    public void UltimaFillsABarOnlyWithEveryoneAlive([Values] bool someoneIsDown)
    {
        int? bars = null;
        Run(CasterDps, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (someoneIsDown && p.Crossed(7f)) ((ISimPartyMember)p.Member(CasterDps)!).OnKilled(byEnvironment: false);
                if (p.Crossed(10.5f)) bars = p.World.Party.LimitBreak.FilledBars;
            },
        });
        Assert.That(bars, Is.EqualTo(someoneIsDown ? 0 : 1));
    }

    // An orb met on the way out would go off before the tank is ready for it.
    [Test]
    public void TheBoomCarriesNobodyIntoAnOrb([Values] PartyRole player)
    {
        var orbs = 0;
        var run = Run(player, new ScenarioRunOptions
        {
            Probe = p =>
            {
                if (p.Crossed(20.9f)) orbs = p.World.Children.OfType<SimEnemy>().Count(e => e.BNpcBaseId == BNpcBaseId.Ultimaplasm && e.IsAlive());
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(orbs, Is.EqualTo(8));
    }

    [Test]
    public void AethericBoomPushesEveryoneTen([Values] PartyRole player)
    {
        var before = new Dictionary<PartyRole, Vector2>();
        var pushed = new List<float>();
        var run = Run(player, new ScenarioRunOptions
        {
            Probe = p =>
            {
                foreach (var role in PerRole.All)
                    if (p.Member(role) is { } member)
                    {
                        if (p.Crossed(19.4f)) before[role] = Flat(member);
                        if (p.Crossed(20.85f)) pushed.Add(Vector2.Distance(Flat(member), before[role]));
                    }
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(pushed, Has.Count.EqualTo(8).And.All.EqualTo(10f).Within(0.3f));
    }

    [Test]
    public void TheOffTanksLimitBreakLeavesOneBarAfterUltima()
    {
        int before = 0, after = 0;
        var run = Run(CasterDps, new ScenarioRunOptions
        {
            Probe = p =>
            {
                if (p.Crossed(9f)) before = p.World.Party.LimitBreak.FilledBars;
                if (p.Crossed(11f)) after = p.World.Party.LimitBreak.FilledBars;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That((before, after), Is.EqualTo((0, 1)));
    }

    [Test]
    public void AnOffTankWhoNeverPressesTheLimitBreakLosesThePartyToUltima()
        => Orbs(OffTank)
            .WithMitigationChecks()
            .FreezeAt(7f)
            .ShouldKillSomeone(ActionId.Ultima);

    [TestCase(MainTank, 20.9f)]
    [TestCase(OffTank, 20.9f)]
    [TestCase(MainTank, 24f)]
    public void ATankWhoLeavesAPairAloneLosesThePartyToFusionBurst(PartyRole tank, float at)
        => Orbs(tank)
            .TeleportAt(at, to: new(12f, 0f))
            .ShouldKillSomeone(ActionId.FusionBurst);

    [Test]
    public void AnyoneButATankAloneInABurstDies()
        => Orbs(CasterDps)
            .TeleportAt(24.5f, to: new(-8.2f, -8.2f))
            .At(24.4f, p => p.Member(MainTank)!.StopMoving())
            .ShouldKill(ActionId.UltimaplasmBurst, CasterDps);

    private static ScenarioRun OffTankWith(params ushort[] statuses) => Run(OffTank, new ScenarioRunOptions
    {
        UserActionsEnabled = true,
        WriteArtifactsOnFailure = false,
        Takeovers = [new Takeover(21.9f, new Vector2(8.2f, 8.2f))],
        Probe = p =>
        {
            if (p.Crossed(21f))
                foreach (var status in statuses) p.Member(OffTank)!.AddStatus(status, 10f);
        },
    });

    [Test]
    public void TheOffTankLivesOnLimitBreakOneAndFullMitigation()
    {
        var run = OffTankWith(ShieldWall, Rampart, Guardian, HolySheltron, KnightsResolve);
        Assert.That(run.Passed, run.ToString);
    }

    [TestCase(new[] { Rampart, Guardian })]
    [TestCase(new[] { HallowedGround })]
    [TestCase(new[] { HallowedGround, ShieldWall, Rampart })]
    public void TooLittleMitigationOrOnlyInvulnerabilityKillsTheOffTank(ushort[] statuses)
    {
        var run = OffTankWith(statuses);
        Assert.That(run.Deaths.FirstOrDefault(), Is.Not.Null.And.Property(nameof(Death.ActionId)).EqualTo(ActionId.UltimaplasmBurst), run.ToString());
    }

    [Test]
    public void ABotOffTanksLimitBreakOneCoversTheirOrbs()
    {
        var covered = false;
        var run = Run(CasterDps, new ScenarioRunOptions
        {
            UserActionsEnabled = true,
            Probe = p => covered |= p.Crossed(22.8f) && p.Member(OffTank)!.HasStatus(ShieldWall),
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(covered, Is.True);
    }
}
