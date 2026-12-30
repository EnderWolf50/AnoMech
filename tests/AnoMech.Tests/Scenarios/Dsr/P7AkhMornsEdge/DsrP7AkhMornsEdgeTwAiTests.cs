using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P7AkhMornsEdge;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class DsrP7AkhMornsEdgeTwAiTests
{
    private const int Strat116 = 0, Strat332 = 1;

    private static readonly PartyRole[] LeftGroup = [RegenHealer, MeleeDpsA, PhysRangedDps];
    private static readonly PartyRole[] RightGroup = [ShieldHealer, MeleeDpsB, CasterDps];

    [Test]
    public void The116SplitComesFirstAndBothAreTaiwans()
    {
        var strats = new DsrP7AkhMornsEdgeScenario().AiStrats;
        Assert.Multiple(() =>
        {
            Assert.That(strats.Select(ai => ai.Group), Is.EqualTo(new[] { "TW", "TW" }));
            Assert.That(strats[Strat116].Name, Does.StartWith("332 116 116"));
            Assert.That(strats[Strat332].Name, Does.StartWith("332 every time"));
        });
    }

    [Test]
    public void The332SplitNeverChanges()
    {
        foreach (var towers in TowersTaken(Strat332, _ => { }))
            AssertSplit(towers, LeftGroup, RightGroup, [MainTank, OffTank]);
    }

    [TestCase(null, OffTank, MainTank)]
    [TestCase(OffTank, OffTank, MainTank)]
    [TestCase(MainTank, MainTank, OffTank)]
    public void After332SixGoLeftAndEachTankGoesBehindOnce(PartyRole? picked, PartyRole second, PartyRole third)
    {
        var rounds = TowersTaken(Strat116, o => o.SecondInvulnerable = picked);
        AssertSplit(rounds[0], LeftGroup, RightGroup, [MainTank, OffTank]);
        AssertSplit(rounds[1], [.. LeftGroup, .. RightGroup], [third], [second]);
        AssertSplit(rounds[2], [.. LeftGroup, .. RightGroup], [second], [third]);
    }

    private static void AssertSplit(Dictionary<PartyRole, EdgeTower> towers, PartyRole[] left, PartyRole[] right, PartyRole[] back)
        => Assert.Multiple(() =>
        {
            Assert.That(In(towers, EdgeTower.FrontLeft), Is.EquivalentTo(left));
            Assert.That(In(towers, EdgeTower.FrontRight), Is.EquivalentTo(right));
            Assert.That(In(towers, EdgeTower.Back), Is.EquivalentTo(back));
        });

    private static IEnumerable<PartyRole> In(Dictionary<PartyRole, EdgeTower> towers, EdgeTower tower) =>
        towers.Where(t => t.Value == tower).Select(t => t.Key);

    // Who stands in which tower as each round's first hit lands, the same as its last.
    private static List<Dictionary<PartyRole, EdgeTower>> TowersTaken(int strat, Action<DsrP7AkhMornsEdgeStateOverrides> tweak)
    {
        var overrides = new DsrP7AkhMornsEdgeStateOverrides();
        tweak(overrides);
        var rounds = new DsrP7AkhMornsEdgeState(new Rng(1), overrides).Rounds;
        var taken = new List<Dictionary<PartyRole, EdgeTower>>();
        var run = ScenarioRun.Execute(typeof(DsrP7AkhMornsEdgeScenario), strat, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            Overrides = o => tweak((DsrP7AkhMornsEdgeStateOverrides)o),
            Probe = p =>
            {
                foreach (var round in rounds)
                {
                    if (p.Crossed(round.FirstHitAt - 0.3f)) taken.Add(TowersNow(p));
                    if (p.Crossed(round.LastHitAt)) Assert.That(TowersNow(p), Is.EqualTo(taken[^1]));
                }
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.That(taken, Has.Count.EqualTo(3));
        return taken;
    }

    private static Dictionary<PartyRole, EdgeTower> TowersNow(ScenarioProbe p) => PerRole.All.ToDictionary(role => role, role =>
        Enum.GetValues<EdgeTower>().Single(tower =>
            Vector3.Distance(p.Member(role)!.Position, DsrP7AkhMornsEdgeState.SpotIn(tower, DsrP7AkhMornsEdgeState.TowerDistance)) < 4f));
}
