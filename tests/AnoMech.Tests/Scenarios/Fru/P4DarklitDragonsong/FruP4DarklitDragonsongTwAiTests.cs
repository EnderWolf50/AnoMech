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
    private const float Start = FruP4DarklitDragonsongScenario.UsurperAppearsAt;
    private const float AkhRhai = Start + 6.5f;
    private const float Pulled = Start + 13.5f;
    private const float BeforeDarklit = Start + 16.05f;
    private const float InTheTowers = Start + 32.1f;
    private const float SpiritTaker = Start + 35.5f;
    private const float Waters = Start + 40.1f;
    private const float FarDance = Start + 43.7f;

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

    // Beside her: facing her from the centre, the main tank on her left and the rest on her right. He
    // then pulls her in, and the line-up stands before Darklit.
    [Test]
    public void ThePartyBaitsAkhRhaiBesideHerAndTheTankPullsHerIn([Values] bool north)
    {
        var positions = new Dictionary<PartyRole, Vector3>();
        var lineup = new Dictionary<PartyRole, Vector3>();
        var her = new Dictionary<float, Vector3>();
        Run(RegenHealer, MainTank, MeleeDpsA, MeleeDpsB, 0, p =>
        {
            if (p.Crossed(AkhRhai)) Capture(p, positions);
            if (p.Crossed(BeforeDarklit)) Capture(p, lineup);
            foreach (var time in new[] { AkhRhai, Pulled, BeforeDarklit })
                if (p.Crossed(time))
                    her[time] = p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == BNpcBaseId.UsurperP4).Position;
        }, north: north);
        var side = north ? 1 : -1;
        Assert.Multiple(() =>
        {
            foreach (var (role, at) in positions.Where(p => p.Key != Player))
                Assert.That(Flat(at - new Vector3(role == MainTank ? -7f : 7f, 0, -10f) * side), Is.LessThan(1.5f), $"{role} at {at}");
            Assert.That(Flat(her[AkhRhai] - new Vector3(0, 0, -10 * side)), Is.LessThan(0.1f), $"she appears at {her[AkhRhai]}");
            Assert.That(Flat(her[Pulled]), Is.LessThan(5.5f), $"the tank pulls her to {her[Pulled]}");
            foreach (var (role, at) in lineup.Where(p => p.Key != Player))
                Assert.That(Flat(at - Lineup[role]), Is.LessThan(0.6f), $"{role} lines up at {at}");
            Assert.That(Flat(her[BeforeDarklit]), Is.LessThan(0.1f), $"she casts Darklit from {her[BeforeDarklit]}");
        });
    }

    private static readonly Dictionary<PartyRole, Vector3> Lineup = new()
    {
        [RegenHealer] = new(-9.2f, 0, -4.8f), [ShieldHealer] = new(-3.6f, 0, -6.9f), [MainTank] = new(3.6f, 0, -6.9f), [OffTank] = new(9.2f, 0, -4.8f),
        [MeleeDpsA] = new(-9.2f, 0, 6f), [MeleeDpsB] = new(-3.6f, 0, 8.6f), [PhysRangedDps] = new(3.6f, 0, 8.6f),
    };

    // H1, chained, and H2, free, both hold a Water in the north. H2 keeps the seat for the cones and trades sides with a free DPS on the way out of the wing.
    [Test]
    public void WatersOnOneSideSwapOnlyWhileDodgingTheWing()
    {
        var (towers, waters) = (new Dictionary<PartyRole, Vector3>(), new Dictionary<PartyRole, Vector3>());
        Run(RegenHealer, MainTank, MeleeDpsA, MeleeDpsB, 0, p =>
        {
            if (p.Crossed(InTheTowers)) Capture(p, towers);
            if (p.Crossed(Waters)) Capture(p, waters);
        }, tetherWater: 0, freeWater: 0);
        Assert.Multiple(() =>
        {
            Assert.That(towers[ShieldHealer].Z, Is.LessThan(0f));
            Assert.That(towers[PhysRangedDps].Z, Is.GreaterThan(0f));
            Assert.That(waters[ShieldHealer].Z, Is.GreaterThan(0f));
            Assert.That(waters[PhysRangedDps].Z, Is.LessThan(0f));
        });
    }

    [Test]
    public void ThePlayerIsChainedOrNotAsPicked([Values] PartyRole player, [Values] bool chained, [Range(1, 6)] int seed)
    {
        var isChained = false;
        Pick(player, seed, o => o.PlayerChained = chained, p =>
        {
            if (p.Crossed(Start + 23f)) isChained = p.Member(player)!.HasStatus(StatusId.RefulgentChain);
        });
        Assert.That(isChained, Is.EqualTo(chained));
    }

    [Test]
    public void ThePlayerTradesSidesOnlyWhenPicked([Values] PartyRole player, [Values] bool swaps, [Range(1, 6)] int seed)
    {
        var (towers, waters) = (new Dictionary<PartyRole, Vector3>(), new Dictionary<PartyRole, Vector3>());
        Pick(player, seed, o => (o.PlayerChained, o.PlayerSwaps) = (false, swaps), p =>
        {
            if (p.Crossed(InTheTowers)) Capture(p, towers);
            if (p.Crossed(Waters)) Capture(p, waters);
        });
        Assert.That(towers[player].Z < 0 != waters[player].Z < 0, Is.EqualTo(swaps), $"{towers[player]} to {waters[player]}");
    }

    [Test]
    public void TheSwapRowForcesNothingWhereItIsNotShown()
    {
        var window = new FruP4DarklitDragonsongSettingsWindow { Overrides = { PlayerChained = false, PlayerSwaps = true } };
        window.ShowRegion("TW");
        Assert.That(window.Overrides.PlayerSwaps, Is.True);
        window.ShowRegion("NA");
        Assert.That((window.Overrides.PlayerChained, window.Overrides.PlayerSwaps), Is.EqualTo(((bool?)false, (bool?)null)));
        window.Overrides.PlayerChained = true;
        window.Overrides.PlayerSwaps = true;
        window.ShowRegion("TW");
        Assert.That(window.Overrides.PlayerSwaps, Is.Null);
    }

    private static void Pick(PartyRole player, int seed, Action<FruP4DarklitDragonsongStateOverrides> pick, Action<ScenarioProbe> probe)
    {
        var run = ScenarioRun.Execute(typeof(FruP4DarklitDragonsongScenario), Taiwan, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            Overrides = o => pick((FruP4DarklitDragonsongStateOverrides)o),
            Probe = probe,
        });
        Assert.That(run.Passed, Is.True, run.ToString);
    }

    [Test]
    public void TheTankBaitsTheFarDanceOnTheHalfTheWingSpared([Values] bool eastWing, [Values] PartyRole spiritTaker)
    {
        var positions = new Dictionary<PartyRole, Vector3>();
        Run(RegenHealer, MainTank, MeleeDpsA, MeleeDpsB, 0, p => { if (p.Crossed(FarDance)) Capture(p, positions); },
            eastWing: eastWing, spiritTaker: spiritTaker);
        Assert.That(positions[MainTank].X, eastWing ? Is.LessThan(-15f) : Is.GreaterThan(15f));
    }

    [Test]
    public void SpiritTakerFindsTheFreeFourOutsideTheTowersAndNobodyWithinFiveYalms([Range(0, 3)] int tetherWater, [Range(0, 3)] int freeWater)
    {
        var positions = new Dictionary<PartyRole, Vector3>();
        Run(RegenHealer, MainTank, MeleeDpsA, MeleeDpsB, 0, p => { if (p.Crossed(SpiritTaker)) Capture(p, positions); }, tetherWater, freeWater);
        Assert.Multiple(() =>
        {
            Assert.That(Flat(positions[ShieldHealer] - new Vector3(-9.5f, 0, -4f)), Is.LessThan(1f));
            Assert.That(Flat(positions[OffTank] - new Vector3(9.5f, 0, -4f)), Is.LessThan(1f));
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
        int? tetherWater = null, int? freeWater = null, bool? north = null, bool? eastWing = null, PartyRole? spiritTaker = null)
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
                overrides.EastWing = eastWing;
                overrides.SpiritTakerTarget = spiritTaker;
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
