using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top.P5Delta;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Moogle's Delta, seen with the eye as north: the beetle on the left, Final Omega on the right. The
// spots below are in that frame. Tether slots in order are MT OT (blue inner), H1 H2 (blue outer),
// M1 M2 (green inner), R C (green outer), the first of each pair on the eye's side.
public class TopP5DeltaTwAiTests
{
    private static readonly PartyRole[] Order =
        [MainTank, OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    private const uint Yellow = BNpcBaseId.RocketPunchYellow;
    private const uint Blue = BNpcBaseId.RocketPunchBlue;

    private const float Tethered = 17.5f;
    private const float FistsAimed = 30f;
    private const float ArmsAimed = 35.4f;
    private const float Monitors = 40.45f;
    private const float HelloWorld = 53.9f;
    private const float Passed = 58.5f;

    private static readonly int Taiwan = new TopP5DeltaScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is TopP5DeltaTwAi)
        .index;

    [Test]
    public void RegionsPutTaiwanLast()
        => Assert.That(new TopP5DeltaScenario().AiStrats.Select(ai => ai.Group), Is.EqualTo(new[] { "NA", "EU", "TW" }));

    [Test]
    public void GreenTethersStandAtTheBeetleAndBlueAtFinalOmega([Values] bool eyeNorth)
        => Stands(Run(eyeNorth)[Tethered], eyeNorth, new()
        {
            [MainTank] = new(9f, -7.5f), [OffTank] = new(9f, 7.5f),
            [RegenHealer] = new(13f, -3.2f), [ShieldHealer] = new(13f, 3.2f),
            [MeleeDpsA] = new(-7.5f, -10f), [MeleeDpsB] = new(-7.5f, 10f),
            [PhysRangedDps] = new(-12.3f, -9.8f), [CasterDps] = new(-12.3f, 9.8f),
        });

    // Fists of one colour on a side: the outer pair crosses, takes the other fist and the other arm.
    [Test]
    public void OnlyTheOuterPairsSwapForFists([Values] bool eyeNorth, [Values] bool blueSwap, [Values] bool greenSwap)
    {
        var at = Run(eyeNorth, o => o.FistColors =
        [
            Yellow, Blue, blueSwap ? Yellow : Blue, blueSwap ? Blue : Yellow,
            Yellow, Blue, greenSwap ? Yellow : Blue, greenSwap ? Blue : Yellow,
        ]);
        var (blueNorth, blueSouth) = blueSwap ? (ShieldHealer, RegenHealer) : (RegenHealer, ShieldHealer);
        var (greenNorth, greenSouth) = greenSwap ? (CasterDps, PhysRangedDps) : (PhysRangedDps, CasterDps);
        Stands(at[FistsAimed], eyeNorth, new()
        {
            [MainTank] = new(10.5f, -2.8f), [blueNorth] = new(10.5f, -2.8f), [OffTank] = new(10.5f, 2.8f), [blueSouth] = new(10.5f, 2.8f),
            [MeleeDpsA] = new(-9.5f, -10.3f), [greenNorth] = new(-9.5f, -10.3f), [MeleeDpsB] = new(-9.5f, 10.3f), [greenSouth] = new(-9.5f, 10.3f),
        });
        Stands(at[ArmsAimed], eyeNorth, new()
        {
            [MainTank] = new(2f, -3.4f), [OffTank] = new(2f, 3.4f),
            [blueNorth] = new(16.9f, -9.75f), [blueSouth] = new(16.9f, 9.75f),
            [MeleeDpsA] = new(0f, -19.5f), [MeleeDpsB] = new(0f, 19.5f),
            [greenNorth] = new(-16.9f, -9.75f), [greenSouth] = new(-16.9f, 9.75f),
        }, within: 3.5f);
    }

    // The monitor stands farthest out: of the stack, or by Final Omega if it also took Beyond Defense.
    [Test]
    public void BluesStackInTheHalfFinalOmegaSpares([Values] bool eyeNorth, [Values] bool omegaLeft, [Values] bool holderLeft, [Values(0, 1, 2, 3)] int holder)
    {
        var at = Run(eyeNorth, o =>
        {
            o.OmegaMonitorSide = omegaLeft ? Side.Left : Side.Right;
            o.PlayerMonitorSide = holderLeft ? Side.Left : Side.Right;
            o.Monitor[Order[holder]] = true;
        })[Monitors];
        var safe = omegaLeft ? -1 : 1;
        var turn = holderLeft ? -1.2f * safe : 1.2f * safe;
        var spots = Order.Take(4).ToDictionary(r => r, _ => new Vector2(1.4f, 1.6f * safe));
        spots[MainTank] += new Vector2(13f, holder == 0 ? 2.4f * safe : 0);
        spots[Order[holder]] += new Vector2(turn, 2.4f * safe);
        spots[MeleeDpsA] = new(0, -14.5f);
        spots[MeleeDpsB] = new(0, 14.5f);
        spots[PhysRangedDps] = new(-9.2f, -10.8f);
        spots[CasterDps] = new(-9.2f, 10.8f);
        Stands(at, eyeNorth, spots);
    }

    // Unbroken green: danger side under the beetle, safe side across from it. Broken green: danger side
    // to the wall, safe side at the number mark. The two blues without a world at the wall across.
    [Test]
    public void HelloWorldInTheHalfTheBeetleSpares([Values] bool eyeNorth, [Values] bool beetleLeft, [Values] bool greenSwap, [Values(0, 1, 2, 3)] int near)
    {
        var far = (near + 1) % 4;
        var run = Run(eyeNorth, o =>
        {
            o.SwivelCannonSide = beetleLeft ? Side.Left : Side.Right;
            o.HelloWorld[Order[near]] = HelloWorldOption.Near;
            o.HelloWorld[Order[far]] = HelloWorldOption.Far;
            if (greenSwap) o.FistColors = [Yellow, Blue, Blue, Yellow, Yellow, Blue, Yellow, Blue];
        });
        var south = beetleLeft ? 1 : -1;
        Vector2 Safe(float x, float z) => new(x, z * south);
        var (outerNorth, outerSouth) = greenSwap ? (CasterDps, PhysRangedDps) : (PhysRangedDps, CasterDps);
        var idle = Order.Take(4).Except([Order[near], Order[far]]).ToArray();
        Stands(run[HelloWorld], eyeNorth, new()
        {
            [Order[near]] = Safe(0, 6.4f), [Order[far]] = Safe(0, 18.2f),
            [idle[0]] = Safe(11.9f, 14.1f), [idle[1]] = Safe(11.9f, 14.1f),
            [beetleLeft ? MeleeDpsB : MeleeDpsA] = Safe(15.4f, 10.6f), [beetleLeft ? MeleeDpsA : MeleeDpsB] = Safe(-18f, 2.2f),
            [beetleLeft ? outerSouth : outerNorth] = Safe(-10f, 8.6f), [beetleLeft ? outerNorth : outerSouth] = Safe(-13.4f, 12.3f),
        }, within: 0.9f);
        Assert.That(PerRole.All.Where(r => !dynamis.Contains(r)), Is.EquivalentTo(idle), "passed over by both worlds");
    }

    // The partner crosses over, so the two stand too close when the green tether goes live.
    [Test]
    public void AnOuterPlayerWhoDoesNotSwapWipes()
        => Pinned(PhysRangedDps, o => o.FistColors = [Yellow, Blue, Blue, Yellow, Yellow, Blue, Yellow, Blue])
            .FreezeAt(20f)
            .ShouldKill(ActionId.HwTetherBreak, PerRole.All);

    // The danger side joins its partner while both still carry the monitors' debuffs.
    [Test]
    public void BreakingTheOuterGreenTetherOnTheMonitorsDebuffsWipes()
        => Pinned(PhysRangedDps)
            .TeleportAt(43f, to: new(-13.4f, 12.3f))
            .ShouldKill(ActionId.HwTetherBreak, AllBut(MainTank))
            .ShouldKill(ActionId.HelloWorldFail, MainTank);

    private static NegativeRun<TopP5DeltaScenario> Pinned(PartyRole player, Action<TopP5DeltaStateOverrides>? tweak = null)
        => Negative<TopP5DeltaScenario>(player, Taiwan).Overrides<TopP5DeltaStateOverrides>(o =>
        {
            Pin(o, eyeNorth: true);
            o.HelloWorld[MainTank] = HelloWorldOption.Far;
            o.HelloWorld[OffTank] = HelloWorldOption.Near;
            o.Monitor[ShieldHealer] = true;
            o.OmegaMonitorSide = o.PlayerMonitorSide = o.SwivelCannonSide = Side.Left;
            tweak?.Invoke(o);
        });

    private static void Pin(TopP5DeltaStateOverrides o, bool eyeNorth)
    {
        o.EyeSpawn = eyeNorth ? NorthSouth.North : NorthSouth.South;
        o.TetherOrder = Order;
        o.FistColors = [Yellow, Blue, Blue, Yellow, Yellow, Blue, Blue, Yellow];
        o.BeyondDefence[MainTank] = true;
    }

    private HashSet<PartyRole> dynamis = [];

    private static void Stands(Dictionary<PartyRole, Vector3> at, bool eyeNorth, Dictionary<PartyRole, Vector2> spots, float within = 0.6f)
        => Assert.Multiple(() =>
        {
            foreach (var (role, spot) in spots)
                Assert.That(Vector3.Distance(at[role], new Vector3(spot.X, 0, spot.Y) * (eyeNorth ? 1 : -1)), Is.LessThan(within), $"{role} at {at[role]}");
        });

    private Dictionary<float, Dictionary<PartyRole, Vector3>> Run(bool eyeNorth, Action<TopP5DeltaStateOverrides>? tweak = null)
    {
        var captured = new Dictionary<float, Dictionary<PartyRole, Vector3>>();
        var run = ScenarioRun.Execute(typeof(TopP5DeltaScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            Overrides = overrides =>
            {
                var o = (TopP5DeltaStateOverrides)overrides;
                Pin(o, eyeNorth);
                tweak?.Invoke(o);
            },
            Probe = p =>
            {
                foreach (var time in new[] { Tethered, FistsAimed, ArmsAimed, Monitors, HelloWorld })
                    if (p.Crossed(time)) captured[time] = PerRole.All.ToDictionary(r => r, r => p.Member(r)!.Position);
                if (p.Crossed(Passed)) dynamis = PerRole.All.Where(r => p.Member(r)!.HasStatus(StatusId.QuickeningDynamis)).ToHashSet();
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        return captured;
    }
}
