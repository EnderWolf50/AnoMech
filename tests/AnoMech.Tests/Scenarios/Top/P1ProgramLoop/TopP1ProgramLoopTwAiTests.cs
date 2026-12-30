using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top.P1ProgramLoop;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Moogle's Program Loop: of the two with a number, the one earlier in H1 MT ST D1 D2 D3 D4 H2 takes
// the first tower, and later the first cardinal without one, clockwise from A.
public class TopP1ProgramLoopTwAiTests
{
    private const float Pulled = 9.5f;
    private const float WaymarkRing = 13.01f;

    private static readonly PartyRole[] Priority = [RegenHealer, MainTank, OffTank, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps, ShieldHealer];
    private static readonly float[] TowersResolve = [28.4f, 37.4f, 46.4f, 55.4f];

    private static readonly int Taiwan = new TopP1ProgramLoopScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is TopP1ProgramLoopTwAi)
        .index;

    [Test]
    public void RegionsPutTaiwanLast()
        => Assert.That(new TopP1ProgramLoopScenario().AiStrats.Select(ai => ai.Group), Is.EqualTo(new[] { "NA", "NA", "TW" }));

    // Seven rounds of a round robin: every two seats share a number once.
    [Test]
    public void TheHigherPriorityTakesTheFirstTowerAndCardinalClockwiseFromA([Range(0, 6)] int round, [Values(1, 2, 3)] int seed)
    {
        var numbers = Enumerable.Range(0, 4)
            .SelectMany(k => new[] { k == 0 ? Priority[7] : Priority[(round + k) % 7], Priority[(round + 7 - k) % 7] })
            .Select((role, i) => (role, number: i / 2 + 1))
            .ToDictionary(x => x.role, x => x.number);
        var towers = new TopP1ProgramLoopState(new Rng(seed * 7 + round), SimParty.Empty, new()).Towers;
        var at = Run(Priority[seed], o =>
        {
            o.Towers = towers;
            foreach (var (role, number) in numbers) o.Number[role] = number;
        });
        Assert.Multiple(() =>
        {
            for (var set = 0; set < 4; set++)
            {
                var positions = at[TowersResolve[set]];
                PartyRole[] Pair(int number) => Priority.Where(role => numbers[role] == number).ToArray();
                var soakers = Pair(set + 1);
                var holders = Pair((set + 2) % 4 + 1);
                var cardinals = towers[set].Cardinals;
                var free = Enumerable.Range(0, 4).Except(cardinals).ToArray();
                for (var i = 0; i < 2; i++)
                {
                    var tower = towers[set].Position(cardinals[i]);
                    Assert.That(Apart(positions[soakers[i]], tower), Is.LessThan(2.5f), $"set {set + 1}: {soakers[i]} soaks tower {i + 1}");
                    var cardinal = Vector3.Normalize(Cardinal(cardinals[i], 1f)) * 12f;
                    Assert.That(Apart(positions[soakers[i]], cardinal), Is.LessThan(3f), $"set {set + 1}: {soakers[i]} is on the cardinal's side of it");
                    var holder = positions[holders[i]];
                    Assert.That(holder.Length(), Is.GreaterThan(WaymarkRing + 1f), $"set {set + 1}: {holders[i]} is outside the waymarks");
                    Assert.That(Apart(holder, Cardinal(free[i], holder.Length())), Is.LessThan(1f), $"set {set + 1}: {holders[i]} is on free cardinal {i + 1}");
                }
            }
        });
    }

    // The guide's hand-over: from C and D, towers on A and B, to A and B.
    [Test]
    public void FromCAndDTheTethersGoToAAndB()
    {
        var at = Run(MainTank, o =>
        {
            o.Towers = [new(0, 1, true), new(2, 3, true), new(0, 1, false), new(2, 3, false)];
            foreach (var (role, i) in new[] { MainTank, OffTank, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps, RegenHealer, ShieldHealer }.Select((role, i) => (role, i)))
                o.Number[role] = i / 2 + 1;
        });
        Assert.Multiple(() =>
        {
            Assert.That(Apart(at[TowersResolve[0]][PhysRangedDps], new(0, 0, 17.5f)), Is.LessThan(0.5f));
            Assert.That(Apart(at[TowersResolve[0]][CasterDps], new(-17.5f, 0, 0)), Is.LessThan(0.5f));
            Assert.That(Apart(at[TowersResolve[1]][RegenHealer], new(0, 0, -17.5f)), Is.LessThan(0.5f));
            Assert.That(Apart(at[TowersResolve[1]][ShieldHealer], new(17.5f, 0, 0)), Is.LessThan(0.5f));
            Assert.That(Apart(at[TowersResolve[2]][MainTank], new(0, 0, 15f)), Is.LessThan(0.5f));
            Assert.That(Apart(at[TowersResolve[2]][OffTank], new(-15f, 0, 0)), Is.LessThan(0.5f));
        });
    }

    [Test]
    public void TheMainTankPullsFromAWithEveryoneElseAtC()
    {
        var at = Run(OffTank, _ => { })[Pulled];
        Assert.That(at[MainTank].Z, Is.LessThan(-4f));
        Assert.That(PerRole.All.Where(role => role != MainTank).Select(role => at[role].Z), Is.All.GreaterThan(12f));
    }

    private static Vector3 Cardinal(int index, float radius) => Direction.Cardinal[index].Apply(new Vector3(0, 0, -radius));

    private static float Apart(Vector3 a, Vector3 b) => Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z));

    private static Dictionary<float, Dictionary<PartyRole, Vector3>> Run(PartyRole player, Action<TopP1ProgramLoopStateOverrides> tweak)
    {
        var captured = new Dictionary<float, Dictionary<PartyRole, Vector3>>();
        var run = ScenarioRun.Execute(typeof(TopP1ProgramLoopScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            Overrides = o => tweak((TopP1ProgramLoopStateOverrides)o),
            Probe = p =>
            {
                foreach (var time in TowersResolve.Prepend(Pulled))
                    if (p.Crossed(time))
                        captured[time] = PerRole.All.ToDictionary(r => r, r => p.Member(r)!.Position);
            },
        });
        Assert.That(run.Passed, run.ToString);
        return captured;
    }
}
