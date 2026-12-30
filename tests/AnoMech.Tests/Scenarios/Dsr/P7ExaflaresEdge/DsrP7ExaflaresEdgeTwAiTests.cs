using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P7ExaflaresEdge;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;
using ActionId = AnoMech.Scenarios.Dsr.DsrConstants.ActionId;

namespace AnoMech.Tests;

// Taiwan's Exaflare's Edge: wait south-east of Thordan, just out of Flames or just inside Ice, step
// into the exaflare at his back as his sword goes off, then straight back as the lines start rolling.
public class DsrP7ExaflaresEdgeTwAiTests
{
    // The state a run on that seed rolls: it draws first from the run's own stream.
    private static DsrP7ExaflaresEdgeState StateOf(int seed) => new(new Rng(seed), new DsrP7ExaflaresEdgeStateOverrides());

    private const float SwordGoesOff = 9.0f;
    private const float FirstRoll = 10.8f;
    private const float SecondRoll = 12.7f;
    private const float LastRoll = 18.3f;

    private static readonly int Taiwan = new DsrP7ExaflaresEdgeScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is DsrP7ExaflaresEdgeTwAi)
        .index;

    [Test]
    public void RegionsPutTaiwanLast()
        => Assert.That(new DsrP7ExaflaresEdgeScenario().AiStrats.Select(ai => ai.Group), Is.EqualTo(new[] { "NA", "TW" }));

    [TestCase(true, 8.2f, 4.8f)]
    [TestCase(false, 5.2f, 3f)]
    public void ThePartyWaitsSouthEastThenDodgesBehindThordan(bool flames, float x, float z)
    {
        foreach (var player in PerRole.All)
        {
            var run = ScenarioRun.Execute(typeof(DsrP7ExaflaresEdgeScenario), Taiwan, seed: (int)player, new ScenarioRunOptions
            {
                PlayerRole = player,
                Overrides = o => ((DsrP7ExaflaresEdgeStateOverrides)o).FlamesOfAscalon = flames,
                Probe = p =>
                {
                    foreach (var (time, spot) in new[]
                             {
                                 (SwordGoesOff, new Vector3(x, 0, z)), (FirstRoll, new Vector3(0, 0, 8)),
                                 (SecondRoll, new Vector3(0, 0, 13)), (LastRoll, new Vector3(0, 0, 13)),
                             })
                        if (p.Crossed(time))
                            foreach (var role in PerRole.All)
                                Assert.That(Vector3.Distance(p.Member(role)!.Position, spot), Is.LessThan(0.6f), $"{role} at {time}: {p.Member(role)!.Position}");
                },
            });
            Assert.That(run.Passed, Is.True, run.ToString);
        }
    }

    // The run's soak samples the layouts; this goes through them all.
    [Test]
    public void NoLayoutReachesTheSpotStraightBackAfterItsFirstRoll()
    {
        for (var seed = 0; seed < 20000; seed++)
            foreach (var step in StateOf(seed).Exaflares.SelectMany(e => e.Lines).SelectMany(l => l.Steps.Skip(1)))
                Assert.That(Vector3.Distance(step, new Vector3(0, 0, 13)), Is.GreaterThan(6.4f), $"seed {seed}");
    }

    [Test]
    public void StayingInTheExaflareAtHisBackDiesWhenALineReachesIt()
    {
        var back = new Vector3(0, 0, 8);
        var seed = Enumerable.Range(0, 1000).First(s => StateOf(s).Exaflares
            .SelectMany(e => e.Lines).Any(l => l.Steps.Any(step => Vector3.Distance(step, back) < 5f)));
        Negative<DsrP7ExaflaresEdgeScenario>(CasterDps, Taiwan)
            .Seed(seed)
            .FreezeAt(10.8f)
            .ShouldKill(ActionId.ExaflaresEdgeFollowUp, CasterDps);
    }

    [Test]
    public void SteppingStraightBackTooEarlyDiesWhenTheRearExaflareRollsBack()
    {
        var back = new Vector3(0, 0, 13);
        var seed = Enumerable.Range(0, 1000).First(s => StateOf(s).Exaflares
            .SelectMany(e => e.Lines).Any(l => Vector3.Distance(l.Steps[0], back) < 5f));
        Negative<DsrP7ExaflaresEdgeScenario>(CasterDps, Taiwan)
            .Seed(seed)
            .TeleportAt(10.5f, to: new(0, 13))
            .ShouldKill(ActionId.ExaflaresEdgeFollowUp, CasterDps);
    }
}
