using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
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
    private const float LinedUp = 19f;
    private static readonly int[] CircleCrossTriangleSquare = [2, 0, 3, 1];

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

    [Test]
    public void AnAttackMarkOverrulesTheOtherTwoSettings([Values] SigmaMark mark)
    {
        var overrides = new TopP5SigmaStateOverrides();
        overrides.Mark[CasterDps] = mark;
        overrides.HelloWorld[CasterDps] = HelloWorldOption.Near;
        overrides.Dynamis[CasterDps] = mark == SigmaMark.None;
        PerRole.ForceSeats = true;
        var (slots, membership) = overrides.ResolveHelloWorld(MainTank);
        Assert.That(slots, Is.Empty);
        Assert.That(membership, Is.EqualTo(new Dictionary<PartyRole, bool> { [CasterDps] = false }));
        Assert.That(overrides.ResolveDynamis(MainTank)[CasterDps], Is.EqualTo(mark != SigmaMark.None));
    }

    [Test]
    public void SeatsThatLeaveAMarkNoRoomAreReported()
    {
        PerRole.ForceSeats = true;
        var overrides = new TopP5SigmaStateOverrides();
        overrides.Mark[CasterDps] = SigmaMark.Attack1;
        foreach (var role in PerRole.All.Where(r => r is not (CasterDps or PhysRangedDps))) overrides.Dynamis[role] = true;
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));

        overrides = new TopP5SigmaStateOverrides();
        overrides.Mark[CasterDps] = SigmaMark.Attack4;
        foreach (var role in PerRole.All.Where(r => r is not (CasterDps or PhysRangedDps))) overrides.HelloWorld[role] = HelloWorldOption.No;
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
    }

    // Left to right facing Omega-M: circle, cross, triangle, square.
    [Test]
    public void TheColumnsStandCircleCrossTriangleSquare()
    {
        PartyRole[] order = [MainTank, OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
        var at = Run(MainTank, o =>
        {
            o.Order = order;
            o.NewNorthA = Direction.N;
        });
        var fromTheLeft = order.Chunk(2).OrderBy(pair => at[LinedUp][pair[0]].X).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(fromTheLeft.Select(pair => pair[0]), Is.EqualTo(CircleCrossTriangleSquare.Select(pair => order[pair * 2])));
            foreach (var pair in fromTheLeft) Assert.That(at[LinedUp][pair[0]].X, Is.EqualTo(at[LinedUp][pair[1]].X).Within(0.6f));
        });
    }

    [Test]
    public void TheMarksNameHelloWorldThenDynamisThenTheRest([Range(1, 4)] int seed)
    {
        var marks = new MarksSent();
        var run = ScenarioRun.Execute(typeof(TopP5SigmaScenario), Taiwan, seed, new ScenarioRunOptions
        {
            TimelinePath = marks.Path,
            Overrides = o =>
            {
                var overrides = (TopP5SigmaStateOverrides)o;
                overrides.HelloWorld[MainTank] = HelloWorldOption.Near;
                overrides.HelloWorld[OffTank] = HelloWorldOption.Far;
                overrides.Mark[RegenHealer] = SigmaMark.Attack2;
                overrides.Mark[PhysRangedDps] = SigmaMark.Attack4;
                overrides.Mark[MeleeDpsA] = SigmaMark.None;
                overrides.Mark[MeleeDpsB] = SigmaMark.None;
            },
            Probe = marks.Watch,
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        var sent = marks.Read();
        Assert.Multiple(() =>
        {
            Assert.That(sent[MainTank], Is.EqualTo(Sign.Bind1));
            Assert.That(sent[OffTank], Is.EqualTo(Sign.Bind2));
            Assert.That(sent[RegenHealer], Is.EqualTo(Sign.Attack2));
            Assert.That(sent[PhysRangedDps], Is.EqualTo(Sign.Attack4));
            Assert.That(new[] { sent[ShieldHealer], sent[CasterDps] }, Is.EquivalentTo(new[] { Sign.Attack1, Sign.Attack3 }));
            Assert.That(new[] { sent[MeleeDpsA], sent[MeleeDpsB] }, Is.EquivalentTo(new[] { Sign.Ignore1, Sign.Ignore2 }));
        });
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
                foreach (var time in new[] { LinedUp, HalfTurned, TowersResolve, SecondHelloWorld })
                    if (p.Crossed(time))
                        captured[time] = PerRole.All.ToDictionary(r => r, r => p.Member(r)!.Position);
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        return captured;
    }
}
