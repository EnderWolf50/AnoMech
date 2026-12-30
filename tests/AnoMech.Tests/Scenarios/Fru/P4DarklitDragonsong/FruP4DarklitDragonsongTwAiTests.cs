using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P4DarklitDragonsong;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Fru.FruConstants;

namespace AnoMech.Tests;

// The chained healer keeps the north tower's west seat, and the two chained DPS line up west to
// east in D1 D2 D3 D4 order. A bowtie stays; in a box the tank swaps with the east DPS, in an
// hourglass with the west one.
public class FruP4DarklitDragonsongTwAiTests
{
    private const float AkhRhai = 6.5f;
    private const float BeforeDarklit = 16.05f;
    private const float InTheTowers = 32.1f;
    private const float SpiritTaker = 35.5f;

    private static readonly int Taiwan = new FruP4DarklitDragonsongScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is FruP4DarklitDragonsongTwAi)
        .index;

    private static IEnumerable<TestCaseData> Chains()
        => from healer in new[] { RegenHealer, ShieldHealer }
           from tank in new[] { MainTank, OffTank }
           from pair in new[] { (MeleeDpsA, MeleeDpsB), (MeleeDpsA, PhysRangedDps), (MeleeDpsA, CasterDps),
               (MeleeDpsB, PhysRangedDps), (MeleeDpsB, CasterDps), (PhysRangedDps, CasterDps) }
           from shape in Enumerable.Range(0, 3)
           select new TestCaseData(healer, tank, pair.Item1, pair.Item2, shape)
               .SetArgDisplayNames($"{healer}", $"{tank}", $"{pair.Item1}-{pair.Item2}", $"{shape}");

    [TestCaseSource(nameof(Chains))]
    public void TheTankSwapsWithTheDpsTheChainsAskFor(PartyRole healer, PartyRole tank, PartyRole west, PartyRole east, int shape)
    {
        var towers = new Dictionary<PartyRole, Vector3>();
        List<(PartyRole, PartyRole)> chains = [];
        Run(healer, tank, west, east, shape, p =>
        {
            if (!p.Crossed(InTheTowers)) return;
            Capture(p, towers);
            chains = p.World.Children.OfType<SimTether>()
                .Where(t => t.IsActive && t.TetherId == TetherId.CurseOfEverlastingLight)
                .Select(t => (((ISimPartyMember)t.A!).Role, ((ISimPartyMember)t.B!).Role)).ToList();
        });

        bool Chained(PartyRole a, PartyRole b) => chains.Contains((a, b)) || chains.Contains((b, a));
        PartyRole At(bool isWest, bool isNorth)
            => new[] { healer, tank, west, east }.Single(role => towers[role].X < 0 == isWest && towers[role].Z < 0 == isNorth);
        Assert.Multiple(() =>
        {
            Assert.That(At(true, true), Is.EqualTo(healer), "the healer keeps the north-west");
            Assert.That(Chained(healer, At(true, false)) && Chained(healer, At(false, false)), Is.True, "the healer's chains run south");
            Assert.That(Chained(At(false, true), At(true, false)) && Chained(At(false, true), At(false, false)), Is.True, "so do the north-east's");
            if (At(false, true) != tank)
                Assert.That(At(false, true) == west ? At(false, false) : At(true, false), Is.EqualTo(At(false, true) == west ? east : west),
                    "only the tank and one DPS swap");
        });
    }

    // Facing her from the centre: the main tank on the left marker, 4 or 2, the rest on the right one, 1 or 3.
    [Test]
    public void ThePartyBaitsAkhRhaiOnTheMarkersOfTheSideSheAppearsOn([Values] bool north)
    {
        var positions = new Dictionary<PartyRole, Vector3>();
        var her = new Dictionary<float, Vector3>();
        Run(RegenHealer, MainTank, MeleeDpsA, MeleeDpsB, 0, p =>
        {
            if (p.Crossed(AkhRhai)) Capture(p, positions);
            foreach (var time in new[] { AkhRhai, BeforeDarklit })
                if (p.Crossed(time))
                    her[time] = p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == BNpcBaseId.UsurperP4).Position;
        }, north: north);
        var side = north ? 1 : -1;
        Assert.Multiple(() =>
        {
            foreach (var (role, at) in positions.Where(p => p.Key != Player))
                Assert.That(Flat(at - new Vector3(role == MainTank ? -7.07f : 7.07f, 0, -7.07f) * side), Is.LessThan(1.5f), $"{role} at {at}");
            Assert.That(Flat(her[AkhRhai] - new Vector3(0, 0, -10 * side)), Is.LessThan(0.1f), $"she appears at {her[AkhRhai]}");
            Assert.That(Flat(her[BeforeDarklit]), Is.LessThan(0.1f), $"she casts Darklit from {her[BeforeDarklit]}");
        });
    }

    [Test]
    public void SpiritTakerFindsTheFreeHealerInTheMiddleAndNobodyWithinFiveYalms([Range(0, 3)] int tetherWater, [Range(0, 3)] int freeWater)
    {
        var positions = new Dictionary<PartyRole, Vector3>();
        Run(RegenHealer, MainTank, MeleeDpsA, MeleeDpsB, 0, p => { if (p.Crossed(SpiritTaker)) Capture(p, positions); }, tetherWater, freeWater);
        Assert.Multiple(() =>
        {
            Assert.That(Flat(positions[ShieldHealer]), Is.LessThan(1f));
            foreach (var north in new[] { RegenHealer, MainTank })
            {
                Assert.That(positions[north].Z, Is.InRange(-7.07f, 0f), $"{north} is north, but south of the line through 1 and 4");
                foreach (var south in new[] { MeleeDpsA, MeleeDpsB })
                    Assert.That(Flat(positions[north] - positions[south]), Is.GreaterThan(9.5f), $"the chain {north}-{south}");
            }
            foreach (var a in PerRole.All)
            foreach (var b in PerRole.All.Where(b => b > a))
                Assert.That(Flat(positions[a] - positions[b]), Is.GreaterThan(5f), $"{a} and {b}");
        });
    }

    private const PartyRole Player = CasterDps;

    private static void Run(PartyRole healer, PartyRole tank, PartyRole west, PartyRole east, int shape, Action<ScenarioProbe> probe,
        int? tetherWater = null, int? freeWater = null, bool? north = null)
    {
        var run = ScenarioRun.Execute(typeof(FruP4DarklitDragonsongScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = Player,
            Overrides = o =>
            {
                var overrides = (FruP4DarklitDragonsongStateOverrides)o;
                overrides.ChainedHealer = healer;
                overrides.ChainedTank = tank;
                overrides.DpsOrder = [west, east, .. new[] { MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps }.Except([west, east])];
                overrides.Shape = shape;
                overrides.TetherWaterIndex = tetherWater;
                overrides.FreeWaterIndex = freeWater;
                overrides.UsurperNorth = north;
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

    private static void ExpectQuadrant(Dictionary<PartyRole, Vector3> positions, PartyRole role, bool west, bool north)
    {
        var p = positions[role];
        Assert.That(p.X < 0, Is.EqualTo(west), $"{role} at ({p.X:F1}, {p.Z:F1}) should be {(west ? "west" : "east")}");
        Assert.That(p.Z < 0, Is.EqualTo(north), $"{role} at ({p.X:F1}, {p.Z:F1}) should be {(north ? "north" : "south")}");
    }

    private static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
}
