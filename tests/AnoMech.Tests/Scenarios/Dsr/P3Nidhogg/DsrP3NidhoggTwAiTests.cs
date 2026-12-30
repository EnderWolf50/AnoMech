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
                .Select(t => ((ISimPartyMember)t.B!).Role).ToList();
            invulnerable = PerRole.All.Where(r => p.Member(r)!.ActiveStatusSnapshot
                .Any(s => Mitigation.ByStatusId.TryGetValue(s.StatusId, out var m) && m.Damage >= 1f)).ToList();
        }, player);
        Assert.Multiple(() =>
        {
            Assert.That(holders, Is.EquivalentTo(new[] { MainTank, OffTank }));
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
