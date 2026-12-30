using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top;
using AnoMech.Scenarios.Top.P5Omega;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Moogle's Omega. First Hello World: Attack on one Dynamis stack, Ignore on two and second in line,
// Bind on two alone, nothing on the first in line; Ignore 1 > Ignore 2 > Bind 1 > Bind 2 > Bind 3 fill
// the monitors from the left, Attack 1 > 2 > 3 > 4 > the Binds left over, last first, the wall behind.
// Second: Ignore on three stacks, Attack on two, nothing on the second in line.
public class TopP5OmegaTwAiTests
{
    private const float FirstDodge = 24.1f;
    private const float SecondDodge = 28.1f;
    private const float FirstHelloWorld = 41.2f;
    private const float SecondMarks = 40f;
    private const float SecondHelloWorld = 57.5f;

    private static readonly Vector2 Near = new(1.8f, 9.7f);
    private static readonly Vector2 Far = new(-9.7f, 1.7f);
    private static readonly Vector2 MonitorLeft = new(-9.2f, -9.2f);
    private static readonly Vector2 MonitorRight = new(9.2f, -9.2f);
    private static readonly Vector2 TetherLeft = new(-9.2f, -16.4f);
    private static readonly Vector2 TetherRight = new(9.2f, -16.4f);
    private static readonly Vector2[] Wall = [new(-19.2f, 1.5f), new(-2.9f, 18.9f), new(2.9f, 18.9f), new(19.2f, 1.5f)];

    private static readonly int Taiwan = new TopP5OmegaScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is TopP5OmegaTwAi)
        .index;

    [Test]
    public void RegionsPutTaiwanLast()
        => Assert.That(new TopP5OmegaScenario().AiStrats.Select(ai => ai.Group), Is.EqualTo(new[] { "NA", "TW" }));

    // MT OT first in line, H1 H2 second.
    private static void PinLines(TopP5OmegaStateOverrides o)
    {
        foreach (var (role, order, type) in new[]
                 {
                     (MainTank, HelloWorldOrderOption.First, HelloWorldTypeOption.Near),
                     (OffTank, HelloWorldOrderOption.First, HelloWorldTypeOption.Far),
                     (RegenHealer, HelloWorldOrderOption.Second, HelloWorldTypeOption.Near),
                     (ShieldHealer, HelloWorldOrderOption.Second, HelloWorldTypeOption.Far),
                 })
        {
            o.HelloWorldOrder[role] = order;
            o.HelloWorldType[role] = type;
        }
    }

    // Extra Dynamis on MT, OT, H2 and M1.
    [Test]
    public void OneIgnoreAndOneBindTakeTheMonitorsAndFourAttacksTheWall([Values] bool left)
        => FirstHelloWorldStands(left, extra: [MainTank, OffTank, ShieldHealer, MeleeDpsA],
            marks: new() { [RegenHealer] = OmegaMark.Attack2, [MeleeDpsB] = OmegaMark.Attack4, [PhysRangedDps] = OmegaMark.Attack1, [CasterDps] = OmegaMark.Attack3 },
            spots: [ShieldHealer, MeleeDpsA, PhysRangedDps, RegenHealer, CasterDps, MeleeDpsB]);

    [Test]
    public void TwoIgnoresLeaveBothBindsForTheWallLastFirst([Values] bool left)
        => FirstHelloWorldStands(left, extra: [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB],
            marks: new()
            {
                [RegenHealer] = OmegaMark.Ignore2, [ShieldHealer] = OmegaMark.Ignore1, [MeleeDpsA] = OmegaMark.Bind1, [MeleeDpsB] = OmegaMark.Bind2,
                [PhysRangedDps] = OmegaMark.Attack2, [CasterDps] = OmegaMark.Attack1,
            },
            spots: [ShieldHealer, RegenHealer, CasterDps, PhysRangedDps, MeleeDpsB, MeleeDpsA]);

    [Test]
    public void ThreeBindsFillOneMonitorAndTwoWallSpots([Values] bool left)
        => FirstHelloWorldStands(left, extra: [ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps],
            marks: new()
            {
                [MeleeDpsA] = OmegaMark.Bind3, [MeleeDpsB] = OmegaMark.Bind1, [PhysRangedDps] = OmegaMark.Bind2,
                [RegenHealer] = OmegaMark.Attack1, [CasterDps] = OmegaMark.Attack2,
            },
            spots: [ShieldHealer, MeleeDpsB, RegenHealer, CasterDps, MeleeDpsA, PhysRangedDps]);

    // Only three Bind signs exist: the fourth goes without.
    [Test]
    public void AFourthWithTwoStacksAloneGoesUnmarked()
    {
        PartyRole[] extra = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
        var run = Run(MainTank, o =>
        {
            PinLines(o);
            foreach (var role in PerRole.All) o.ExtraDynamis[role] = extra.Contains(role);
        });
        Assert.That(run.Marks.Values.Where(s => s is >= Sign.Bind1 and <= Sign.Bind3), Is.EquivalentTo(new[] { Sign.Bind1, Sign.Bind2, Sign.Bind3 }));
        Assert.That(run.Marks.Keys.Intersect(extra).Count(), Is.EqualTo(3));
    }

    // Three stacks after the first Hello World: MT and OT, who went first with two. H1 and H2 hold the second.
    [Test]
    public void TheSecondHelloWorldFacesTheBeetle([Values(0, 2, 4, 6)] int beetle)
    {
        var front = Direction.All[beetle];
        var at = Run(CasterDps, o =>
        {
            PinLines(o);
            foreach (var role in PerRole.All) o.ExtraDynamis[role] = role is MainTank or OffTank or ShieldHealer or MeleeDpsA;
            o.BettleSpawnDirection = front;
            o.SecondMark[MainTank] = OmegaMark.Ignore2;
            o.SecondMark[MeleeDpsA] = OmegaMark.Attack3;
            o.SecondMark[MeleeDpsB] = OmegaMark.Attack1;
            o.SecondMark[PhysRangedDps] = OmegaMark.Attack4;
        }).At[SecondHelloWorld];
        Stands(at, front, new()
        {
            [RegenHealer] = Near, [ShieldHealer] = Far, [OffTank] = TetherLeft, [MainTank] = TetherRight,
            [MeleeDpsB] = Wall[0], [CasterDps] = Wall[1], [MeleeDpsA] = Wall[2], [PhysRangedDps] = Wall[3],
        });
    }

    // Shield and leg blades: a step off the centre on Omega-M's side. Sword and staff: that side's wall.
    // Shield and staff: half way there. Sword and leg blades: a step on Omega-F's side.
    [TestCase(true, true, 1f, 1f, 4.5f)]
    [TestCase(false, false, 1f, 16f, 19.5f)]
    [TestCase(true, false, 1f, 7f, 11f)]
    [TestCase(false, true, -1f, 1f, 4.5f)]
    public void TheDodgesStandOnTheGuidesSideAndRing(bool shield, bool legs, float towardsM, float from, float to)
    {
        foreach (var second in new[] { false, true })
        {
            var f = second ? Direction.SE : Direction.NE;
            var at = Run(MainTank, o =>
            {
                o.FirstAttackDirection = Direction.NE;
                o.SecondAttackDirection = Direction.SE;
                (o.FirstFAttack, o.FirstMAttack) = second ? (OmegaAttack.Staff, OmegaAttack.Sword) : (legs ? OmegaAttack.Legs : OmegaAttack.Staff, shield ? OmegaAttack.Shield : OmegaAttack.Sword);
                (o.SecondFAttack, o.SecondMAttack) = (legs ? OmegaAttack.Legs : OmegaAttack.Staff, shield ? OmegaAttack.Shield : OmegaAttack.Sword);
            }).At[second ? SecondDodge : FirstDodge][MainTank];
            var m = f.Flip().Apply(new Vector3(0, 0, -1));
            Assert.That(MathF.Sign(Vector3.Dot(at, m)), Is.EqualTo(towardsM), $"{at}");
            Assert.That(at.Length(), Is.InRange(from, to));
            Assert.That(MathF.Min(MathF.Abs(at.X), MathF.Abs(at.Z)), Is.LessThan(0.4f), "on a cardinal");
        }
    }

    // Every mark of both Hello Worlds is reached from any seat, whatever else that seat asked for.
    [Test]
    public void AChosenMarkIsTheSeatsMark([Values] OmegaMark mark, [Values] bool second)
    {
        Assume.That(!second || mark.Kind() != OmegaMarkKind.Bind);
        foreach (var order in new HelloWorldOrderOption?[] { null, HelloWorldOrderOption.First, HelloWorldOrderOption.Any, HelloWorldOrderOption.Second, HelloWorldOrderOption.None })
        {
            var run = Run(OffTank, o =>
            {
                (second ? o.SecondMark : o.FirstMark)[OffTank] = mark;
                o.HelloWorldOrder[OffTank] = order;
                o.ExtraDynamis[OffTank] = mark.Kind() == OmegaMarkKind.Attack;
            }, second);
            Assert.That(run.Marks[OffTank], Is.EqualTo(SignOf(mark)), $"with {order}");
        }
    }

    [Test]
    public void AMarkInEachHelloWorldIsKeptWhereTheFirstAllowsTheSecond([Values] OmegaMark first, [Values] OmegaMark second)
    {
        var allowed = second.Kind() != OmegaMarkKind.Bind && first switch
        {
            OmegaMark.Attack1 or OmegaMark.Attack2 or OmegaMark.Attack3 or OmegaMark.Attack4 => second <= OmegaMark.Attack4,
            OmegaMark.Bind1 or OmegaMark.Bind2 => true,
            OmegaMark.Bind3 => second is OmegaMark.Ignore1 or OmegaMark.Ignore2,
            _ => false,
        };
        if (second.Kind() != OmegaMarkKind.Bind) Assert.That(TopP5OmegaStateOverrides.CanFollow(first, second), Is.EqualTo(allowed));
        if (!allowed) return;
        void Choose(TopP5OmegaStateOverrides o)
        {
            o.FirstMark[CasterDps] = first;
            o.SecondMark[CasterDps] = second;
        }
        Assert.That(Run(CasterDps, Choose).Marks[CasterDps], Is.EqualTo(SignOf(first)));
        Assert.That(Run(CasterDps, Choose, second: true).Marks[CasterDps], Is.EqualTo(SignOf(second)));
    }

    [Test]
    public void ASecondMarkIsKeptWhateverElseTheSeatAskedFor(
        [Values(OmegaMark.Attack1, OmegaMark.Ignore1)] OmegaMark mark, [Values] HelloWorldOrderOption order, [Values] HelloWorldTypeOption type, [Values] bool extra)
        => Assert.That(Run(MainTank, o =>
        {
            o.SecondMark[MainTank] = mark;
            o.HelloWorldOrder[MainTank] = order;
            o.HelloWorldType[MainTank] = type;
            o.ExtraDynamis[MainTank] = extra;
        }, second: true).Marks[MainTank], Is.EqualTo(SignOf(mark)));

    [Test]
    public void ChangingTheSecondMarkMidRunWaitsForTheNextRun()
    {
        var marks = new MarksSent();
        TopP5OmegaStateOverrides? overrides = null;
        var run = ScenarioRun.Execute(typeof(TopP5OmegaScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            TimelinePath = marks.Path,
            Overrides = o => (overrides = (TopP5OmegaStateOverrides)o).SecondMark[MainTank] = OmegaMark.Attack1,
            Probe = p =>
            {
                marks.Watch(p);
                if (p.Crossed(30f)) overrides!.SecondMark[MainTank] = OmegaMark.Attack4;
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.That(marks.Read(from: SecondMarks)[MainTank], Is.EqualTo(Sign.Attack1));
    }

    // Eight marks at once leave so few deals that rolling misses them.
    [Test]
    public void ADealTooRareToRollIsFound()
    {
        PerRole.ForceSeats = true;
        var o = new TopP5OmegaStateOverrides();
        o.FirstMark[MainTank] = OmegaMark.Bind1;
        o.FirstMark[OffTank] = OmegaMark.Bind2;
        o.SecondMark[MainTank] = OmegaMark.Ignore1;
        o.SecondMark[OffTank] = OmegaMark.Ignore2;
        PartyRole[] attackers = [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB];
        for (var i = 0; i < 4; i++) o.SecondMark[attackers[i]] = OmegaMark.Attack1 + i;
        Assert.That(o.Validate().Problems, Is.Empty);
        for (var seed = 0; seed < 100; seed++)
        {
            var state = new TopP5OmegaState(new Rng(seed), SimParty.Empty, o);
            var monitors = state.MarkedForMonitors;
            PartyRole[] threeStacks = [.. PerRole.All.Where(r => state.DoubleDynamicTargets.Contains(r) && !monitors.Contains(r))];
            Assert.That(threeStacks, Is.SupersetOf(new[] { MainTank, OffTank }), $"seed {seed}");
            Assert.That(attackers.Intersect(threeStacks), Is.Empty, $"seed {seed}");
            Assert.That(new[] { state.HelloWorldTargets[2], state.HelloWorldTargets[3] }, Is.EquivalentTo(new[] { PhysRangedDps, CasterDps }), $"seed {seed}");
            Assert.That(state.Marked(OmegaMarkKind.Bind).Take(2), Is.EqualTo(new[] { MainTank, OffTank }), $"seed {seed}");
        }
    }

    [Test]
    public void AMarkOneSeatsFirstTakesFromAnothersSecondIsReported()
    {
        PerRole.ForceSeats = true;
        var overrides = new TopP5OmegaStateOverrides();
        overrides.FirstMark[MainTank] = OmegaMark.Bind2;
        overrides.SecondMark[MainTank] = OmegaMark.Attack1;
        Assert.That(overrides.Validate().Problems, Is.Empty);
        overrides.FirstMark[OffTank] = OmegaMark.Ignore1;
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
    }

    [Test]
    public void SeatsThatLeaveAMarkNoRoomAreReported()
    {
        PerRole.ForceSeats = true;
        var overrides = new TopP5OmegaStateOverrides();
        overrides.FirstMark[MainTank] = OmegaMark.Attack4;
        overrides.FirstMark[OffTank] = OmegaMark.Ignore2;
        Assert.That(overrides.Validate().Problems, Is.Empty);
        overrides.FirstMark[RegenHealer] = OmegaMark.Bind1;
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));

        overrides = new TopP5OmegaStateOverrides();
        overrides.FirstMark[MainTank] = OmegaMark.Ignore1;
        foreach (var role in PerRole.All.Skip(1).Take(4)) overrides.ExtraDynamis[role] = true;
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1), "a fifth extra stack");

        overrides = new TopP5OmegaStateOverrides();
        overrides.SecondMark[MainTank] = overrides.SecondMark[OffTank] = OmegaMark.Attack2;
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1), "the same mark twice");
    }

    private static Sign SignOf(OmegaMark mark) => Enum.Parse<Sign>(mark.ToString());

    // `spots`: left monitor, right monitor, then the wall from the left.
    private static void FirstHelloWorldStands(bool left, PartyRole[] extra, Dictionary<PartyRole, OmegaMark> marks, PartyRole[] spots)
    {
        var run = Run(MainTank, o =>
        {
            PinLines(o);
            foreach (var role in PerRole.All) o.ExtraDynamis[role] = extra.Contains(role);
            foreach (var (role, mark) in marks) o.FirstMark[role] = mark;
            o.MonitorSide = left ? MonitorSide.Left : MonitorSide.Right;
        });
        Assert.That(marks, Is.All.Matches<KeyValuePair<PartyRole, OmegaMark>>(m => run.Marks[m.Key] == SignOf(m.Value)));
        Assert.That(run.Marks.Keys, Has.No.Member(MainTank).And.No.Member(OffTank));
        Stands(run.At[FirstHelloWorld], left ? Direction.W : Direction.E, new()
        {
            [MainTank] = Near, [OffTank] = Far, [spots[0]] = MonitorLeft, [spots[1]] = MonitorRight,
            [spots[2]] = Wall[0], [spots[3]] = Wall[1], [spots[4]] = Wall[2], [spots[5]] = Wall[3],
        });
    }

    private static void Stands(Dictionary<PartyRole, Vector3> at, Direction front, Dictionary<PartyRole, Vector2> spots)
        => Assert.Multiple(() =>
        {
            foreach (var (role, spot) in spots)
                Assert.That(Vector3.Distance(at[role], front.Apply(new Vector3(spot.X, 0, spot.Y))), Is.LessThan(0.6f), $"{role} at {at[role]}");
        });

    private static (Dictionary<float, Dictionary<PartyRole, Vector3>> At, Dictionary<PartyRole, Sign> Marks) Run(
        PartyRole player, Action<TopP5OmegaStateOverrides> tweak, bool second = false)
    {
        var marks = new MarksSent();
        var captured = new Dictionary<float, Dictionary<PartyRole, Vector3>>();
        var run = ScenarioRun.Execute(typeof(TopP5OmegaScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            TimelinePath = marks.Path,
            Overrides = o => tweak((TopP5OmegaStateOverrides)o),
            Probe = p =>
            {
                marks.Watch(p);
                foreach (var time in new[] { FirstDodge, SecondDodge, FirstHelloWorld, SecondHelloWorld })
                    if (p.Crossed(time))
                        captured[time] = PerRole.All.ToDictionary(r => r, r => p.Member(r)!.Position);
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        return (captured, second ? marks.Read(from: SecondMarks) : marks.Read(to: SecondMarks));
    }
}
