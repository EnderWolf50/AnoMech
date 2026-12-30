using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P2SanctityOfTheWard;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Taiwan's Tuufless strat. Sword 1's group (MT H1 M1 R1) across from Zephirin and sword 2's (OT H2 M2
// R2) on his side, swapping role partners to match, both a little round from the intercardinal the way
// the paladins charge and on that way once the first spheres are gone. Then pairs MT R1 north, OT R2
// south, H1 M1 west, H2 M2 east, swapped so the meteors stand north and south.
public class DsrP2SanctityOfTheWardTwAiTests
{
    private const float SwordsStart = 19.5f;
    private const float SwordsEnd = 25.8f;
    private const float Pairs = 12.6f;
    private const float FirstTowers = 16.6f;
    private const float SecondTowers = 30.0f;

    [Test]
    public void GroupsStandRoundFromZephirinsLine([Values(1, 3, 5, 7)] int zephirin, [Values] bool clockwise, [Values(1, 2)] int seed)
    {
        var at = Run(o =>
        {
            o.Zephirin = Direction.All[zephirin];
            o.Clockwise = clockwise;
            o.Sword[RegenHealer] = SwordMark.One;
            o.Sword[CasterDps] = SwordMark.Two;
        }, seed);
        var way = clockwise ? 1f : -1f;
        var line = zephirin * 45f;
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
            {
                var side = role is MainTank or RegenHealer or MeleeDpsA or PhysRangedDps ? line + 180f : line;
                Assert.That(Turn(side, Bearing(at[SwordsStart][role])) * way, Is.InRange(11f, 16f), $"{role} before");
                Assert.That(Turn(side, Bearing(at[SwordsEnd][role])) * way, Is.InRange(32f, 34f), $"{role} after");
                Assert.That(Flat(at[SwordsEnd][role]), Is.InRange(19.5f, 20.6f), $"{role} at the wall");
            }
        });
    }

    // Sword 1 on M2 and sword 2 on H1: both pairs swap, the tanks and ranged stay.
    [TestCase(MeleeDpsB, RegenHealer, new[] { MainTank, ShieldHealer, MeleeDpsB, PhysRangedDps })]
    [TestCase(OffTank, MainTank, new[] { OffTank, RegenHealer, MeleeDpsA, PhysRangedDps })]
    [TestCase(CasterDps, OffTank, new[] { MainTank, RegenHealer, MeleeDpsA, CasterDps })]
    [TestCase(MainTank, OffTank, new[] { MainTank, RegenHealer, MeleeDpsA, PhysRangedDps })]
    [TestCase(MainTank, MeleeDpsA, new[] { MainTank, RegenHealer, MeleeDpsB, PhysRangedDps })]
    public void WrongSwordsSwapRolePartners(PartyRole one, PartyRole two, PartyRole[] acrossFromZephirin)
    {
        var at = Run(o =>
        {
            o.Zephirin = Direction.NE;
            o.Clockwise = true;
            o.Sword[one] = SwordMark.One;
            o.Sword[two] = SwordMark.Two;
        });
        Assert.That(PerRole.All.Where(role => at[SwordsStart][role].Z > 0f), Is.EquivalentTo(acrossFromZephirin));
    }

    // Every pair of gaze points: the bots look away from both.
    [Test]
    public void NobodySeesEitherGaze([Range(0, 7)] int thordan, [Range(2, 6)] int eye)
        => Run(o =>
        {
            o.Thordan = Direction.All[thordan];
            o.EyeOffset = eye;
        });

    // N, E, S, W pairs, in PartyRole order.
    [TestCase(MainTank, OffTank, "MT R1, H2 M2, OT R2, H1 M1")]
    [TestCase(RegenHealer, OffTank, "H1 R1, H2 M2, OT R2, MT M1")]
    [TestCase(RegenHealer, ShieldHealer, "H1 R1, OT M2, H2 R2, MT M1")]
    [TestCase(MainTank, ShieldHealer, "MT R1, OT M2, H2 R2, H1 M1")]
    [TestCase(MainTank, RegenHealer, "MT R1, H2 M2, H1 R2, OT M1")]
    [TestCase(MeleeDpsA, MeleeDpsB, "MT M1, H2 R2, OT M2, H1 R1")]
    [TestCase(MeleeDpsA, PhysRangedDps, "MT R1, H2 M2, OT M1, H1 R2")]
    [TestCase(PhysRangedDps, CasterDps, "MT R1, H2 M2, OT R2, H1 M1")]
    public void PairsPutTheMeteorsNorthAndSouth(PartyRole a, PartyRole b, string pairs)
    {
        var at = Run(o => Meteors(o, a, b))[Pairs];
        var found = string.Join(", ", new[] { 0f, 90f, 180f, 270f }.Select(side =>
            string.Join(" ", PerRole.All.Where(role => MathF.Abs(Turn(side, Bearing(at[role]))) < 5f).Select(role => Short[role]))));
        Assert.That(found, Is.EqualTo(pairs));
        Assert.That(at.Values.Select(Flat), Is.All.InRange(10f, 13.5f));
    }

    // The guide's three worked examples: the tower each takes first, by hour or inner corner, then second.
    [TestCase(RegenHealer, OffTank, new[] { 11, 10, 8, 6, 5, 4 }, new[] { "NW", "NE" },
        "H1 11, OT 6, MT 8, M1 10, R1 NE, M2 NW, R2 5, H2 4", "OT N, H1 S, MT W, H2 E, M1 NW, R1 NE, M2 SE, R2 SW")]
    [TestCase(MeleeDpsA, MeleeDpsB, new[] { 0, 1, 9, 4, 7 }, new[] { "NE", "SE", "SW" },
        "M1 0, MT 1, R1 9, R2 4, M2 7, OT SW, H2 SE, H1 NE", "M2 N, M1 S, R1 W, R2 E, MT NE, H2 SE, OT SW, H1 NW")]
    [TestCase(MeleeDpsA, PhysRangedDps, new[] { 11, 1, 10, 2, 4, 7 }, new[] { "NE", "SE" },
        "R1 1, MT 11, M1 7, M2 2, H2 4, R2 10, H1 NE, OT SE", "M1 N, R1 S, R2 W, M2 E, MT NE, H2 SE, OT SW, H1 NW")]
    public void TheGuidesExamples(PartyRole a, PartyRole b, int[] outer, string[] inner, string first, string second)
    {
        var seed = SeedWith(a, b, outer, inner);
        var at = Run(o => Meteors(o, a, b), seed);
        Assert.Multiple(() =>
        {
            foreach (var (role, tower) in Spots(first)) Assert.That(Flat(at[FirstTowers][role] - FirstTower(tower)), Is.LessThan(3f), $"{role} in {tower}");
            foreach (var (role, tower) in Spots(second)) Assert.That(Flat(at[SecondTowers][role] - SecondTower(tower)), Is.LessThan(3f), $"{role} in {tower}");
        });
    }

    [Test]
    public void EveryTowerLayoutClears([Range(0, 59)] int seed, [Values] bool cursed)
        => Run(o =>
        {
            o.MeteorsOnly = true;
            o.BothMeteorsOnOneSide = cursed;
        }, seed);

    // Comets where they land, two players' seven each, no closer than 5y.
    [Test]
    public void CometsGoClockwiseAndApart([Values(1, 2, 3, 4, 5, 6)] int seed, [Values] bool cursed)
    {
        var comets = new List<Vector3>();
        Run(o =>
        {
            Meteors(o, MainTank, OffTank);
            o.BothMeteorsOnOneSide = cursed;
        }, seed, probe: p =>
        {
            foreach (var comet in p.World.Children.OfType<SimEnemy>().Where(e => e.BNpcBaseId == DsrConstants.BNpcBaseId.HolyComet))
                if (!comets.Contains(comet.Position)) comets.Add(comet.Position);
        });
        Assert.That(comets, Has.Count.EqualTo(14));
        var closest = comets.SelectMany((a, i) => comets.Skip(i + 1).Select(b => Flat(a - b))).Min();
        Assert.That(closest, Is.GreaterThan(5.3f));
        Assert.That(Enumerable.Range(0, 12).Select(i => Turn(Bearing(comets[i]), Bearing(comets[i + 2]))), Is.All.Positive);
    }

    [Test]
    public void TheRollsAreDealtAsPicked([Values] PartyRole role, [Values] SwordMark sword, [Values] bool meteor)
    {
        var overrides = new DsrP2SanctityOfTheWardStateOverrides();
        overrides.Sword.Mine = sword;
        overrides.Sword[role] = sword;
        overrides.Meteor.Mine = meteor;
        overrides.Meteor[role] = meteor;
        for (var seed = 0; seed < 20; seed++)
        {
            var state = new DsrP2SanctityOfTheWardState(new Rng(seed), role, overrides);
            Assert.That(state.OneSword == role ? SwordMark.One : state.TwoSwords == role ? SwordMark.Two : SwordMark.None, Is.EqualTo(sword));
            Assert.That(state.Meteors.Contains(role), Is.EqualTo(meteor));
            Assert.That(DsrP2SanctityOfTheWardState.IsSupport(state.Meteors[0]), Is.EqualTo(DsrP2SanctityOfTheWardState.IsSupport(state.Meteors[1])));
            Assert.That(state.OuterTowers.Count + state.InnerTowers.Count, Is.EqualTo(8));
        }
    }

    private static readonly Dictionary<PartyRole, string> Short = new()
    {
        [MainTank] = "MT", [OffTank] = "OT", [RegenHealer] = "H1", [ShieldHealer] = "H2",
        [MeleeDpsA] = "M1", [MeleeDpsB] = "M2", [PhysRangedDps] = "R1", [CasterDps] = "R2",
    };

    private static readonly string[] Points = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];

    private static IEnumerable<(PartyRole Role, string Tower)> Spots(string text) => text.Split(", ")
        .Select(entry => entry.Split(' ')).Select(e => (Short.Single(s => s.Value == e[0]).Key, e[1]));

    private static Vector3 FirstTower(string tower) => int.TryParse(tower, out var hour)
        ? Compass.AtBearing(hour * MathF.PI / 6f, 18f)
        : Compass.Point(Array.IndexOf(Points, tower), 6f);

    private static Vector3 SecondTower(string tower) => Compass.Point(Array.IndexOf(Points, tower), 18f);

    private static void Meteors(DsrP2SanctityOfTheWardStateOverrides o, PartyRole a, PartyRole b)
    {
        o.MeteorsOnly = true;
        o.Meteor[a] = true;
        o.Meteor[b] = true;
    }

    // The player can't pick a layout, so this looks for the seed that rolls it.
    private static int SeedWith(PartyRole a, PartyRole b, int[] outer, string[] inner)
    {
        var overrides = new DsrP2SanctityOfTheWardStateOverrides();
        Meteors(overrides, a, b);
        return Enumerable.Range(0, 100_000).First(seed =>
        {
            var state = new DsrP2SanctityOfTheWardState(new Rng(seed), MainTank, overrides);
            return state.Meteors.Contains(a) && state.OuterTowers.ToHashSet().SetEquals(outer)
                && state.InnerTowers.Select(t => Points[t.Index()]).ToHashSet().SetEquals(inner);
        });
    }

    private static Dictionary<float, Dictionary<PartyRole, Vector3>> Run(Action<DsrP2SanctityOfTheWardStateOverrides> tweak, int seed = 1, Action<ScenarioProbe>? probe = null)
    {
        var at = new Dictionary<float, Dictionary<PartyRole, Vector3>>();
        var run = ScenarioRun.Execute(typeof(DsrP2SanctityOfTheWardScenario), 0, seed, new ScenarioRunOptions
        {
            Overrides = o => tweak((DsrP2SanctityOfTheWardStateOverrides)o),
            Probe = p =>
            {
                probe?.Invoke(p);
                foreach (var time in new[] { SwordsStart, SwordsEnd, Pairs, FirstTowers, SecondTowers })
                    if (p.Crossed(time))
                        at[time] = PerRole.All.ToDictionary(r => r, r => p.Member(r)!.Position);
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        return at;
    }

    private static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();

    private static float Bearing(Vector3 position) => Compass.BearingOf(position) * 180f / MathF.PI;

    private static float Turn(float from, float to) => MathF.IEEERemainder(to - from, 360f);
}
