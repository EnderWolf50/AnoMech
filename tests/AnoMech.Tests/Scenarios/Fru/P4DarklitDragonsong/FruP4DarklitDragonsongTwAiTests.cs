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
        var (northeast, southeast, southwest) =
            !Chained(healer, tank) ? (tank, east, west)
            : Chained(tank, east) ? (east, tank, west)
            : (west, east, tank);
        Assert.Multiple(() =>
        {
            ExpectQuadrant(towers, healer, west: true, north: true);
            ExpectQuadrant(towers, northeast, west: false, north: true);
            ExpectQuadrant(towers, southeast, west: false, north: false);
            ExpectQuadrant(towers, southwest, west: true, north: false);
        });
    }

    [Test]
    public void TheMainTankBaitsAkhRhaiOnFourAndTheRestOnOne()
    {
        var positions = new Dictionary<PartyRole, Vector3>();
        Run(RegenHealer, MainTank, MeleeDpsA, MeleeDpsB, 0, p => { if (p.Crossed(AkhRhai)) Capture(p, positions); });
        Assert.Multiple(() =>
        {
            foreach (var (role, at) in positions.Where(p => p.Key != Player))
                Assert.That(Flat(at - new Vector3(role == MainTank ? -7.07f : 7.07f, 0, -7.07f)), Is.LessThan(1.5f), $"{role} at {at}");
        });
    }

    [Test]
    public void SpiritTakerFindsTheFreeHealerInTheMiddleAndNobodyWithinFiveYalms()
    {
        var positions = new Dictionary<PartyRole, Vector3>();
        Run(RegenHealer, MainTank, MeleeDpsA, MeleeDpsB, 0, p => { if (p.Crossed(SpiritTaker)) Capture(p, positions); });
        Assert.Multiple(() =>
        {
            Assert.That(Flat(positions[ShieldHealer]), Is.LessThan(1f));
            Assert.That(positions[RegenHealer].Z, Is.GreaterThan(-7.07f), "south of the line through 1 and 4");
            foreach (var a in PerRole.All)
            foreach (var b in PerRole.All.Where(b => b > a))
                Assert.That(Flat(positions[a] - positions[b]), Is.GreaterThan(5f), $"{a} and {b}");
        });
    }

    private const PartyRole Player = CasterDps;

    private static void Run(PartyRole healer, PartyRole tank, PartyRole west, PartyRole east, int shape, Action<ScenarioProbe> probe)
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
