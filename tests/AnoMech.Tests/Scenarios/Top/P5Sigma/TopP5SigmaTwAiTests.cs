using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top;
using AnoMech.Scenarios.Top.P5Sigma;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Moogle's Sigma: half a turn clockwise out of the cones, then of the towers either side of where
// one faces the pair, or the solo where there is no pair; Attack 1-4 on the players with Dynamis.
public class TopP5SigmaTwAiTests
{
    private const float HalfTurned = 35.5f;
    private const float TowersResolve = 43.6f;
    private const float SecondHelloWorld = 67.7f;

    private static readonly int Taiwan = new TopP5SigmaScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is TopP5SigmaTwAi)
        .index;

    [Test]
    public void RegionsPutTaiwanLast()
        => Assert.That(new TopP5SigmaScenario().AiStrats.Select(ai => ai.Group), Is.EqualTo(new[] { "NA", "EU", "TW" }));

    [Test]
    public void EveryoneTakesTheNeighbouringPairTowerElseTheSolo([Values] bool far, [Values] bool flipped, [Values(0, 3)] int north)
    {
        var at = Run(MainTank, o =>
        {
            o.CloseFarTether = far ? GlitchType.Far : GlitchType.Mid;
            o.TowerNorthFlip = flipped;
            o.NewNorthA = Direction.All[north];
        });
        var towersNorth = north * 45f + (flipped ? 180f : 0f);
        var towers = (far
                ? new[] { (0f, 2), (135f, 2), (225f, 2), (90f, 1), (270f, 1) }
                : [(112.5f, 2), (247.5f, 2), (22.5f, 1), (337.5f, 1), (157.5f, 1), (202.5f, 1)])
            .Select(t => (Bearing: t.Item1 + towersNorth, Players: t.Item2)).ToArray();
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
            {
                var facing = Bearing(at[HalfTurned][role]);
                var beside = towers.Where(t => Apart(t.Bearing, facing) is > 12f and < 55f).ToArray();
                var expected = beside.OrderByDescending(t => t.Players).First();
                Assert.That(beside.Count(t => t.Players == expected.Players), Is.EqualTo(1), $"{role} has one choice");
                Assert.That(Apart(Bearing(at[TowersResolve][role]), expected.Bearing), Is.LessThan(10f), $"{role} from {facing:F0}");
            }
        });
    }

    // Seen with Omega-F north and the lasers turning counter-clockwise.
    [TestCase(SigmaMark.Attack1, -19.5f, 0f)]
    [TestCase(SigmaMark.Attack2, -13.5f, -14.2f)]
    [TestCase(SigmaMark.Attack3, 13.5f, -14.2f)]
    [TestCase(SigmaMark.Attack4, 19.5f, 0f)]
    [TestCase(SigmaMark.None, 0f, 19.3f)]
    public void AForcedMarkPutsTheSeatOnItsSpot(SigmaMark mark, float x, float z)
    {
        foreach (var role in new[] { OffTank, CasterDps })
        {
            var at = Run(role, o =>
            {
                o.Mark[role] = mark;
                o.NewNorthB = Direction.N;
                o.SpinnerRotation = Rotation.CounterClockwise;
            });
            Assert.That(Vector3.Distance(at[SecondHelloWorld][role], new Vector3(x, 0, z)), Is.LessThan(3.2f), $"{role} at {at[SecondHelloWorld][role]}");
        }
    }

    private static float Bearing(Vector3 p) => MathF.Atan2(p.X, -p.Z) * 180f / MathF.PI;

    private static float Apart(float a, float b) => MathF.Abs(((a - b) % 360f + 540f) % 360f - 180f);

    private static Dictionary<float, Dictionary<PartyRole, Vector3>> Run(PartyRole player, Action<TopP5SigmaStateOverrides> tweak)
    {
        var captured = new Dictionary<float, Dictionary<PartyRole, Vector3>>();
        var run = ScenarioRun.Execute(typeof(TopP5SigmaScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            Overrides = o => tweak((TopP5SigmaStateOverrides)o),
            Probe = p =>
            {
                foreach (var time in new[] { HalfTurned, TowersResolve, SecondHelloWorld })
                    if (p.Crossed(time))
                        captured[time] = PerRole.All.ToDictionary(r => r, r => p.Member(r)!.Position);
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        return captured;
    }
}
