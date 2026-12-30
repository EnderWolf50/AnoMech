using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P1TurnOfTheHeavens;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Fru.P1TurnOfTheHeavens.FruP1TurnOfTheHeavensState;

namespace AnoMech.Tests;

// Cones on the clock spots, then half a step: supports and DPS towards each other for pairs, everyone
// clockwise for spread. Supports stack north and DPS south, in the order H1 H2 MT OT M1 M2 R1 R2 from the
// north. Two tethered supports: the one further south goes south and M1 comes north. Two tethered DPS:
// the one further north goes north and MT comes south. The second strat differs with both tanks
// tethered: MT goes south and OT stays.
public class FruP1TurnOfTheHeavensTwAiTests
{
    private static readonly PartyRole[] NorthToSouth = [RegenHealer, ShieldHealer, MainTank, OffTank, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
    // Clockwise from north.
    private static readonly PartyRole[] Clock = [MainTank, CasterDps, ShieldHealer, MeleeDpsB, OffTank, MeleeDpsA, RegenHealer, PhysRangedDps];

    [Test]
    public void ConesStartFromTheClockSpots()
    {
        var spots = Run([RegenHealer, MeleeDpsB], pairs: true, safeEast: true, ConesAt(0) - 0.1f);
        for (var i = 0; i < 8; i++) Assert.That(Degrees(spots[Clock[i]], i * 45f), Is.InRange(-4f, 4f), $"{Clock[i]} at {spots[Clock[i]]}");
    }

    [Test]
    public void HalfAStepForTheSecondAndFourthCones([Values] bool pairs, [Values(1, 3)] int wave)
    {
        var spots = Run([RegenHealer, MeleeDpsB], pairs, safeEast: true, ConesAt(wave) - 0.05f);
        for (var i = 0; i < 8; i++)
        {
            var halfStep = pairs && !Clock[i].IsDps() ? -22.5f : 22.5f;
            Assert.That(Degrees(spots[Clock[i]], i * 45f + halfStep), Is.InRange(-4f, 4f), $"{Clock[i]} at {spots[Clock[i]]}");
        }
    }

    [Test]
    public void GroupsWaitNorthAndSouthOfTheLightningLine()
    {
        var spots = Run([RegenHealer, MeleeDpsB], pairs: true, safeEast: true, BurnoutAt - 0.1f);
        foreach (var role in PerRole.All)
            Assert.That(spots[role].Z, role is MainTank or RegenHealer or MeleeDpsA or PhysRangedDps ? Is.LessThan(-11.5f) : Is.GreaterThan(11.5f), $"{role}");
    }

    [Test]
    public void StacksSplitByWhoIsTethered([Range(0, 27)] int pair, [Values] bool safeEast, [Values] bool mainTankYields)
    {
        var pairs = (from a in Enumerable.Range(0, 8) from b in Enumerable.Range(a + 1, 7 - a) select (NorthToSouth[a], NorthToSouth[b])).ToList();
        var (first, second) = pairs[pair];
        var north = NorthToSouth.Take(4).ToHashSet();
        if (!second.IsDps()) { north.Remove(mainTankYields && (first, second) == (MainTank, OffTank) ? MainTank : second); north.Add(MeleeDpsA); }
        else if (first.IsDps()) { north.Remove(MainTank); north.Add(first); }

        var side = safeEast ? 1f : -1f;
        var strat = mainTankYields ? 1 : 0;
        var queue = Run([first, second], pairs: true, safeEast, FireLineAt - 0.1f, strat);
        var stacks = Run([first, second], pairs: true, safeEast, StacksAt - 0.1f, strat);
        Assert.Multiple(() =>
        {
            Assert.That(queue.Values.Select(spot => spot.X * side), Is.All.InRange(9.5f, 10.5f));
            Assert.That(PerRole.All.OrderBy(role => queue[role].Z), Is.EqualTo(NorthToSouth.Where(north.Contains).Concat(NorthToSouth.Where(role => !north.Contains(role)))));
            foreach (var role in PerRole.All)
            {
                Assert.That(stacks[role].Z, north.Contains(role) ? Is.InRange(-6.5f, -4.5f) : Is.InRange(4.5f, 6.5f), $"{role} at {stacks[role]}");
                Assert.That(stacks[role].X * side, Is.InRange(3.5f, 9f), $"{role} at {stacks[role]}");
            }
        });
    }

    // Lily Doll's own example: H2 and MT tethered.
    [Test]
    public void TetheredTankGoesSouthInTheGuidesExample()
    {
        var spots = Run([ShieldHealer, MainTank], pairs: true, safeEast: true, StacksAt - 0.1f);
        Assert.That(NorthToSouth.Where(role => spots[role].Z < 0f), Is.EquivalentTo(new[] { RegenHealer, ShieldHealer, OffTank, MeleeDpsA }));
    }

    // The client draws it on the caster.
    [Test]
    public void EachSpreadLightningIsCastFromItsPlayer()
    {
        var gaps = new List<float>();
        ScenarioRun.Execute(typeof(FruP1TurnOfTheHeavensScenario), 0, seed: 1, new ScenarioRunOptions
        {
            StopAt = ConesAt(1) + 0.5f,
            Overrides = o => ((FruP1TurnOfTheHeavensStateOverrides)o).Pairs = false,
            Probe = p =>
            {
                if (!p.Crossed(ConesAt(1) + 0.03f)) return;
                var helpers = p.World.Children.OfType<SimEnemy>().Where(e => e.SpawnConfig.Visibility == SpawnVisibility.InvisibleHelper).ToList();
                gaps.AddRange(PerRole.All.Select(role => helpers.Min(h => Vector3.Distance(h.Position, p.Member(role)!.Position))));
            },
        });
        Assert.That(gaps, Has.Count.EqualTo(8).And.All.LessThan(1f));
    }

    private static float Degrees(Vector3 position, float from)
        => MathF.IEEERemainder(MathF.Atan2(position.X, -position.Z) * 180f / MathF.PI - from, 360f);

    private static Dictionary<PartyRole, Vector3> Run(PartyRole[] tethered, bool pairs, bool safeEast, float at, int strat = 0)
    {
        var spots = new Dictionary<PartyRole, Vector3>();
        var run = ScenarioRun.Execute(typeof(FruP1TurnOfTheHeavensScenario), strat, seed: 1, new ScenarioRunOptions
        {
            Overrides = o =>
            {
                var overrides = (FruP1TurnOfTheHeavensStateOverrides)o;
                overrides.Tethered = tethered;
                overrides.Pairs = pairs;
                overrides.SafeEast = safeEast;
            },
            Probe = p =>
            {
                if (!p.Crossed(at)) return;
                foreach (var role in PerRole.All) spots[role] = p.Member(role)!.Position;
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        return spots;
    }
}
