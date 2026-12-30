using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P3Nidhogg;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;
using ActionId = AnoMech.Scenarios.Dsr.DsrConstants.ActionId;

namespace AnoMech.Tests;

// Taiwan's Easthogg: the counted towers start MT D3 north-west, ST D4 north-east, H1 D1 south-west,
// H2 D2 south-east, and the tanks take both Soul Tethers together under Nidhogg, invulnerable.
public class DsrP3NidhoggTwAiTests
{
    private const float CountedTowers = 79.7f;
    private const float SoulTether = 87.1f;

    private static readonly int Taiwan = new DsrP3NidhoggScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is DsrP3NidhoggTwAi)
        .index;

    [Test]
    public void RegionsPutTaiwanLast()
        => Assert.That(new DsrP3NidhoggScenario().AiStrats.Select(ai => ai.Group), Is.EqualTo(new[] { "NA", "EU", "TW" }));

    [Test]
    public void TheCountedTowersStartOnTaiwansSpots()
    {
        var positions = new Dictionary<PartyRole, Vector3>();
        Run(0, 0, p => { if (p.Crossed(CountedTowers)) Capture(p, positions); });
        Assert.Multiple(() =>
        {
            foreach (var (role, west, north) in new[]
                     {
                         (MainTank, true, true), (PhysRangedDps, true, true), (OffTank, false, true), (CasterDps, false, true),
                         (RegenHealer, true, false), (MeleeDpsA, true, false), (ShieldHealer, false, false), (MeleeDpsB, false, false),
                     })
                Assert.That(Flat(positions[role] - new Vector3(west ? -8 : 8, 0, north ? -8 : 8)), Is.LessThan(4f), $"{role} at {positions[role]}");
        });
    }

    // H1 high, D1 up arrow, D4 down arrow.
    [Test]
    public void TheFirstJumpGoesCircleSouthUpWestDownEast()
    {
        var at = new Dictionary<PartyRole, Vector3>();
        var run = ScenarioRun.Execute(typeof(DsrP3NidhoggScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            UserActionsEnabled = true,
            Overrides = o => DsrP3NidhoggScenarioTests.Pin((DsrP3NidhoggStateOverrides)o),
            Probe = p => { if (p.Crossed(33.2f)) Capture(p, at); },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(at[RegenHealer].Z, Is.GreaterThan(5f), "circle south");
            Assert.That(at[MeleeDpsA].X, Is.LessThan(-5f), "up arrow west");
            Assert.That(at[CasterDps].X, Is.GreaterThan(5f), "down arrow east");
            Assert.That(at[OffTank].Z, Is.LessThan(-5f), "the rest stacked north");
        });
    }

    [Test]
    public void AMeleeWhoFilledATowerLeavesItsBaitToTheHealerOrRanged([Range(0, 3)] int shape, [Range(0, 3)] int tetherTower)
    {
        var at = new Dictionary<PartyRole, Vector3>();
        Run(shape, tetherTower, p => { if (p.Crossed(81.7f)) Capture(p, at); });
        foreach (var tower in PerRole.All.Where(r => !r.IsTank()).GroupBy(r => (at[r].X > 0, at[r].Z > 0) switch
                 {
                     (true, false) => 0, (true, true) => 1, (false, true) => 2, _ => 3,
                 }).Where(t => t.Key != tetherTower && t.Any(IsMelee) && !t.All(IsMelee)))
            Assert.That(IsMelee(tower.MaxBy(r => Flat(at[r]))), Is.False, $"tower {tower.Key}: {string.Join(", ", tower.Select(r => $"{r} {at[r]}"))}");
    }

    // D1 and H1 fill the south-west tower: H1 baits wherever in it the player stands.
    [Test]
    public void WhereAPlayerStandsInTheTowerDoesNotMoveTheBait([Values(MeleeDpsA, RegenHealer)] PartyRole player, [Values(-2f, -0.5f, 0.5f, 2f)] float beyondCentre)
    {
        var tower = new Vector2(-8.2f, 8.2f);
        var spot = tower + Vector2.Normalize(tower) * beyondCentre;
        var bot = player == MeleeDpsA ? RegenHealer : MeleeDpsA;
        var at = Vector3.Zero;
        ScenarioRun.Execute(typeof(DsrP3NidhoggScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            UserActionsEnabled = true,
            WriteArtifactsOnFailure = false,
            StopAt = 81.8f,
            Overrides = o => { var pinned = (DsrP3NidhoggStateOverrides)o; DsrP3NidhoggScenarioTests.Pin(pinned); pinned.CounterTowerShape = 0; pinned.TetherTower = 0; },
            Takeovers = [new Takeover(79.9f, spot)],
            Probe = p => { if (p.Crossed(81.7f)) at = p.Member(bot)!.Position; },
        });
        var stayed = Flat(at - new Vector3(tower.X, 0, tower.Y)) < 3f;
        Assert.That(stayed, Is.EqualTo(bot == RegenHealer), $"{bot} at {at}");
    }

    private static bool IsMelee(PartyRole role) => role is MeleeDpsA or MeleeDpsB;

    [Test]
    public void TheTanksTakeSoulTetherTogetherAndInvulnerable([Range(0, 3)] int tetherTower, [Values(MainTank, OffTank, RegenHealer)] PartyRole player)
    {
        var positions = new Dictionary<PartyRole, Vector3>();
        var holders = new List<PartyRole>();
        var invulnerable = new List<PartyRole>();
        Run(1, tetherTower, p =>
        {
            if (!p.Crossed(SoulTether)) return;
            Capture(p, positions);
            holders = p.World.Children.OfType<SimTether>().Where(t => t.IsActive && t.B is ISimPartyMember)
                .OrderBy(t => Flat(t.A!.Position))
                .Select(t => ((ISimPartyMember)t.B!).Role).ToList();
            invulnerable = PerRole.All.Where(r => p.Member(r)!.ActiveStatusSnapshot
                .Any(s => Mitigation.ByStatusId.TryGetValue(s.StatusId, out var m) && m.Damage >= 1f)).ToList();
        }, player);
        Assert.Multiple(() =>
        {
            Assert.That(holders, Is.EqualTo(new[] { MainTank, OffTank }), "Nidhogg's tether on MT, the clone's on ST");
            Assert.That(positions[MainTank] is { Z: < -1f and > -6f } mt && MathF.Abs(mt.X) < 1f, Is.True, $"MT at {positions[MainTank]}");
            Assert.That(invulnerable, Is.SupersetOf(new[] { MainTank, OffTank }.Where(r => r != player)));
            Assert.That(Flat(positions[MainTank] - positions[OffTank]), Is.LessThan(3f));
            foreach (var role in PerRole.All.Where(r => r is not (MainTank or OffTank)))
                Assert.That(MathF.Min(Flat(positions[role] - positions[MainTank]), Flat(positions[role] - positions[OffTank])), Is.GreaterThan(5f), $"{role}");
        });
    }

    [TestCase(MainTank)]
    [TestCase(OffTank)]
    public void AStackedTankWithoutInvulnerabilityDies(PartyRole player)
        => Stacked(player).ShouldKill(ActionId.SoulTether, player).ShouldKillNoOneElse();

    [TestCase(MainTank)]
    [TestCase(OffTank)]
    public void AStackedTankWithInvulnerabilityLives(PartyRole player)
    {
        var run = ScenarioRun.Execute(typeof(DsrP3NidhoggScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            UserActionsEnabled = true,
            Takeovers = [new Takeover(HandsOffAt, null)],
            Probe = p => { if (p.Crossed(HandsOffAt + 0.1f)) p.Member(player)!.AddStatus(HallowedGround, 10f); },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
    }

    private const float HandsOffAt = 85.45f;
    private const ushort HallowedGround = 82;

    private static NegativeRun<DsrP3NidhoggScenario> Stacked(PartyRole player)
        => Negative<DsrP3NidhoggScenario>(player, Taiwan).Seed(1).WithMitigationChecks().FreezeAt(HandsOffAt);

    private static void Run(int shape, int tetherTower, Action<ScenarioProbe> probe, PartyRole player = RegenHealer)
    {
        var run = ScenarioRun.Execute(typeof(DsrP3NidhoggScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            UserActionsEnabled = true,
            Overrides = o =>
            {
                var overrides = (DsrP3NidhoggStateOverrides)o;
                overrides.CounterTowerShape = shape;
                overrides.TetherTower = tetherTower;
            },
            Probe = probe,
        });
        Assert.That(run.Passed, Is.True, run.ToString);
    }

    private static void Capture(ScenarioProbe probe, Dictionary<PartyRole, Vector3> into)
    {
        foreach (var role in PerRole.All)
            if (probe.Member(role) is { } member)
                into[role] = member.Position;
    }

    private static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
}
