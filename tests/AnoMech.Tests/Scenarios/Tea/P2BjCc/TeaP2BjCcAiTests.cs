using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea.P2BjCc;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class TeaP2BjCcAiTests
{
    private const int Naur = 0;
    private const int Caviar = 1;

    // Room for the bots' jitter, 0.2y either way, and for the last step of a walk.
    private const float Tolerance = 0.4f;

    // Whoever holds the first nisis, each letter goes over within the pair.
    [TestCase(Naur, 45f, new[] { MeleeDpsA, MainTank, MeleeDpsB, RegenHealer, PhysRangedDps, OffTank, CasterDps, ShieldHealer })]
    [TestCase(Caviar, 50f, new[] { MeleeDpsA, MainTank, MeleeDpsB, OffTank, PhysRangedDps, RegenHealer, CasterDps, ShieldHealer })]
    public void NisisPassBetweenFixedPairs(int strat, float after, PartyRole[] pairs)
    {
        foreach (var nisiOnDps in new[] { false, true })
        {
            Dictionary<PartyRole, NisiLetter?> held = [];
            Execute(strat, o => o.NisiOnDps = nisiOnDps, (after, p => held = PerRole.All.ToDictionary(r => r, r => TeaP2BjCcScenario.NisiOf(p.Member(r)!))));
            Assert.Multiple(() =>
            {
                foreach (var pair in pairs.Chunk(2)) Assert.That(held[pair[0]], Is.Not.Null.And.EqualTo(held[pair[1]]), $"{pair[0]} and {pair[1]}");
            });
        }
    }

    // From the Gelid Gaol outwards, both of each Final Judgment on the same spot.
    [TestCase(Naur, new[] { NisiLetter.Alpha, NisiLetter.Gamma, NisiLetter.Beta, NisiLetter.Delta })]
    [TestCase(Caviar, new[] { NisiLetter.Alpha, NisiLetter.Beta, NisiLetter.Delta, NisiLetter.Gamma })]
    public void TheLineBehindTheGaolGoesByFinalJudgment(int strat, NisiLetter[] order)
    {
        Dictionary<PartyRole, float> fromTheGaol = [];
        TeaP2BjCcState? state = null;
        Execute(strat, _ => { }, (130.8f, p =>
        {
            state = State(p);
            foreach (var role in PerRole.All) fromTheGaol[role] = Vector3.Distance(p.Member(role)!.Position, state.Objects.GelidGaol!.Position);
        }));
        Assert.That(PerRole.All.OrderBy(r => fromTheGaol[r]).Select(r => state!.Judgment[r]), Is.EqualTo(order.SelectMany(letter => new[] { letter, letter })));
    }

    // Water goes west with D1, D3 and D4, but for whoever has lightning: they stand by the other healer.
    [Test]
    public void CaviarSplitsTheFirstWaterAndLightning(
        [Values(RegenHealer, ShieldHealer)] PartyRole water, [Values(MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps)] PartyRole lightning)
    {
        var other = water == RegenHealer ? ShieldHealer : RegenHealer;
        var at = At(Caviar, 53f, o =>
        {
            o.FirstWaterHealer = water;
            o.FirstCompressed[lightning] = Compressed.Lightning;
        });
        var expected = new Dictionary<PartyRole, Vector2>
        {
            [MainTank] = new(-9.2f, -13f), [OffTank] = new(-11.4f, 12f),
            [water] = new(-13.8f, 0f), [other] = other == RegenHealer ? new(0.5f, -2.3f) : new(1.5f, 0.5f),
            [MeleeDpsA] = new(-11.3f, -4f), [MeleeDpsB] = new(2.5f, 10f), [PhysRangedDps] = new(-11.4f, 0f), [CasterDps] = new(-10.6f, 3f),
        };
        expected[lightning] = lightning switch
        {
            MeleeDpsA => new(0.2f, -5.2f),
            MeleeDpsB => new(3.2f, 3.2f),
            PhysRangedDps => new(4.2f, -1f),
            _ => new(4.2f, -0.6f),
        };
        AssertAt(at, expected);
    }

    // D1 and H1 north, D2 and H2 south; D3 north and D4 south, but the other way round when that would
    // put both marks on one circle.
    [TestCase(MeleeDpsA, MeleeDpsB, false)]
    [TestCase(MeleeDpsA, CasterDps, false)]
    [TestCase(MeleeDpsB, PhysRangedDps, false)]
    [TestCase(PhysRangedDps, CasterDps, false)]
    [TestCase(MeleeDpsA, PhysRangedDps, true)]
    [TestCase(MeleeDpsB, CasterDps, true)]
    public void CaviarPutsOneMarkOnEachEnumeration(PartyRole one, PartyRole another, bool rangedSwap)
        => AssertAt(At(Caviar, 68.6f, o => o.Enumeration[one] = o.Enumeration[another] = true), new()
        {
            [MeleeDpsA] = new(-0.3f, -6.9f), [RegenHealer] = new(0f, -2.5f),
            [MeleeDpsB] = new(-1f, 6.6f), [ShieldHealer] = new(0f, 2.5f),
            [PhysRangedDps] = rangedSwap ? new(2.3f, 5.1f) : new(2.6f, -4.2f),
            [CasterDps] = rangedSwap ? new(1.9f, -4.5f) : new(1.5f, 5.3f),
        });

    [TestCase(MainTank, -13.6f, -9.6f)]
    [TestCase(OffTank, -13.4f, 8.9f)]
    public void CaviarDropsTheIceBesideTheWestTornado(PartyRole iceTank, float x, float z)
        => AssertAt(At(Caviar, 68.6f, o => o.IceTank = iceTank), new() { [iceTank] = new(x, z) });

    [Test]
    public void CaviarStacksTheSecondWaterEast([Values(MeleeDpsA, PhysRangedDps, CasterDps)] PartyRole water)
    {
        var at = At(Caviar, 82.8f, o =>
        {
            o.FirstCompressed[MeleeDpsB] = Compressed.Lightning;
            o.SecondCompressed[water] = Compressed.Water;
        });
        var expected = new Dictionary<PartyRole, Vector2>
        {
            [MainTank] = new(8.4f, -13.3f), [OffTank] = new(-4.9f, 13f), [RegenHealer] = new(0f, -2.4f), [ShieldHealer] = new(0f, 2.4f),
            [MeleeDpsA] = new(14.1f, -2.5f), [MeleeDpsB] = new(5f, 14f), [PhysRangedDps] = new(15.2f, 0f), [CasterDps] = new(14.6f, 2.4f),
        };
        expected[water] = new(17.5f, 0f);
        AssertAt(at, expected);
    }

    // D3, D4 and D2 in a row from the north, in front of the shield as Cruise Chaser faces north-west.
    [Test]
    public void CaviarLinesUpInFrontOfTheShield()
        => AssertAt(At(Caviar, 92.7f, _ => { }), new()
        {
            [PhysRangedDps] = new(-6.4f, -6.2f), [CasterDps] = new(-7f, -1.8f), [MeleeDpsB] = new(-6f, 2.6f),
            [MeleeDpsA] = new(0f, -11.5f), [OffTank] = new(-4.4f, 5.1f), [RegenHealer] = new(0f, -2.4f), [ShieldHealer] = new(0f, 2.4f),
        });

    // The healer who had the first water takes the last lightning west with the DPS who had the second.
    [Test]
    public void CaviarSwapsTheHealersForTheThirdStacks([Values(RegenHealer, ShieldHealer)] PartyRole firstWater)
    {
        var other = firstWater == RegenHealer ? ShieldHealer : RegenHealer;
        AssertAt(At(Caviar, 112.5f, o =>
        {
            o.FirstWaterHealer = firstWater;
            o.FirstCompressed[MeleeDpsB] = Compressed.Lightning;
            o.SecondCompressed[PhysRangedDps] = Compressed.Water;
            o.ThirdCompressed[CasterDps] = Compressed.Water;
        }), new()
        {
            [firstWater] = new(-9.4f, 0.4f), [PhysRangedDps] = new(-7.4f, -2.2f),
            [CasterDps] = new(17.5f, 0f), [other] = new(12.6f, 0f), [MeleeDpsA] = new(14.3f, -2.3f),
            [MainTank] = new(-2f, -12f), [OffTank] = new(-12f, 12.7f), [MeleeDpsB] = new(0f, 13.5f),
        });
    }

    // Only the DPS move for the third pass, each to the tank or healer the letters give them.
    [Test]
    public void CaviarSendsTheDpsToTheirSupports([Values] bool nisiOnDps)
    {
        Dictionary<PartyRole, Vector2> before = [], during = [];
        Dictionary<PartyRole, NisiLetter?> held = [];
        TeaP2BjCcState? state = null;
        Execute(Caviar, o => o.NisiOnDps = nisiOnDps,
            (97.4f, p => before = Positions(p)),
            (100f, p => during = Positions(p)),
            (104.3f, p =>
            {
                state = State(p);
                held = PerRole.All.ToDictionary(r => r, r => TeaP2BjCcScenario.NisiOf(p.Member(r)!));
            }));
        Assert.Multiple(() =>
        {
            foreach (var support in TeaP2BjCcState.Supports) Assert.That(Vector2.Distance(before[support], during[support]), Is.LessThan(0.1f), $"{support}");
            foreach (var receiver in nisiOnDps ? TeaP2BjCcState.Supports : TeaP2BjCcState.Dps)
                Assert.That(held[receiver], Is.EqualTo(state!.Judgment[receiver]), $"{receiver}");
        });
    }

    private static void AssertAt(Dictionary<PartyRole, Vector2> at, Dictionary<PartyRole, Vector2> expected)
        => Assert.Multiple(() =>
        {
            foreach (var (role, spot) in expected) Assert.That(Vector2.Distance(at[role], spot), Is.LessThan(Tolerance), $"{role} at {at[role]}, not {spot}");
        });

    private static Dictionary<PartyRole, Vector2> Positions(ScenarioProbe p)
        => PerRole.All.ToDictionary(r => r, r => p.Member(r)!.Position is var at ? new Vector2(at.X, at.Z) : default);

    private static Dictionary<PartyRole, Vector2> At(int strat, float time, Action<TeaP2BjCcStateOverrides> set)
    {
        Dictionary<PartyRole, Vector2> at = [];
        Execute(strat, set, (time, p => at = Positions(p)));
        return at;
    }

    private static TeaP2BjCcState State(ScenarioProbe p) => p.Game.Catalog.Scenarios.OfType<TeaP2BjCcScenario>().Single().LastState!;

    private static void Execute(int strat, Action<TeaP2BjCcStateOverrides> set, params (float Time, Action<ScenarioProbe> Look)[] looks)
    {
        var run = ScenarioRun.Execute(typeof(TeaP2BjCcScenario), strat, Random.Shared.Next(), new ScenarioRunOptions
        {
            StopAt = looks.Max(l => l.Time) + 1f,
            Overrides = o => set((TeaP2BjCcStateOverrides)o),
            Probe = p =>
            {
                foreach (var (time, look) in looks)
                    if (p.Crossed(time)) look(p);
            },
        });
        Assert.That(run.Passed, run.ToString);
    }
}
