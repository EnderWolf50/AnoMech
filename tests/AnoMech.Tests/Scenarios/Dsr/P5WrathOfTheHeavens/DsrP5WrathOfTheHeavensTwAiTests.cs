using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;
using ActionId = AnoMech.Scenarios.Dsr.DsrConstants.ActionId;

namespace AnoMech.Tests;

// Taiwan's Tuufless strat, Vedrfolnir north: blue north-west, the tethers crossed to the south, five
// down the east wall. The three dodge clockwise, four spread east away from Grinnaux, the Cauterize
// marker goes behind Charibert. Thunderstruck mark themselves Ignore 1 and Ignore 2 and end right and
// left of Grinnaux as the party faces him.
public class DsrP5WrathOfTheHeavensTwAiTests
{
    private const float SpiralPierce = 17.8f;
    private const float Marked = 18f;
    private const float Proteans = 24.1f;
    private const float ThunderstruckRunsOut = 31.4f;

    private static readonly PartyRole[] Eastern = [ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    private static readonly int Taiwan = new DsrP5WrathOfTheHeavensScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is DsrP5WrathOfTheHeavensTwAi)
        .index;

    [Test]
    public void RegionsPutTaiwanLast()
        => Assert.That(new DsrP5WrathOfTheHeavensScenario().AiStrats.Select(ai => ai.Group), Is.EqualTo(new[] { "NA", "TW" }));

    // MT Ignasse's tether, ST Vellguine's, H1 the blue marker; the Cauterize marker on any of the five.
    [Test]
    public void EveryoneTakesTheirSpots([Values] bool grinnauxNorth, [Values(0, 1, 2, 3)] int vedrfolnir, [Range(0, 4)] int cauterize)
    {
        var marked = Eastern[cauterize];
        var four = Eastern.Where(r => r != marked).ToArray();
        var at = Run(o => Pin(o, grinnauxNorth, vedrfolnir, marked)).At;
        (float X, float Z)[] fromNorth = grinnauxNorth
            ? [(10.2f, -14.3f), (12.8f, -6.7f), (14.7f, 2.3f), (10.1f, 9.7f)]
            : [(10.1f, -9.7f), (14.7f, -2.3f), (12.8f, 6.7f), (10.2f, 14.3f)];
        Assert.Multiple(() =>
        {
            Expect(at[SpiralPierce], [RegenHealer, MainTank, OffTank], "stack", (-18.1f, -8.5f), (-10f, 17.3f), (10f, 17.3f));
            Expect(at[SpiralPierce], Eastern, "stack", (16.6f, -7.8f), (17.7f, -4f), (18.4f, 0f), (17.5f, 4f), (16.2f, 7.9f));
            Expect(at[Proteans], [MainTank, OffTank, RegenHealer], "proteans", (-17f, 1.5f), (-10.6f, 11.7f), (-8.8f, -14.3f));
            Expect(at[Proteans], four, "proteans", fromNorth);
            Expect(at[Proteans], [marked], "proteans", (0f, grinnauxNorth ? 17.6f : -17.6f));
        });
    }

    [Test]
    public void ThunderstruckEndByTheirMarksAndTheRestUnderGrinnaux([Values] bool grinnauxNorth, [Values(0, 1, 2, 3)] int vedrfolnir)
    {
        var (at, marks) = Run(o => Pin(o, grinnauxNorth, vedrfolnir, CasterDps));
        var (right, z) = grinnauxNorth ? (3.6f, -11.8f) : (-3.6f, 11.8f);
        Assert.Multiple(() =>
        {
            Assert.That(marks, Is.EquivalentTo(new Dictionary<PartyRole, Sign> { [ShieldHealer] = Sign.Ignore1, [CasterDps] = Sign.Ignore2 }));
            Expect(at[ThunderstruckRunsOut], [ShieldHealer, CasterDps], "Thunderstruck", (right, z), (-right, z));
            foreach (var role in PerRole.All.Where(r => r is not (ShieldHealer or CasterDps)))
                Expect(at[ThunderstruckRunsOut], [role], "gathered", (0.2f, grinnauxNorth ? -4.8f : 4.8f));
        });
    }

    [Test]
    public void AForcedMarkBringsThunderstruckAndItsSide([Values] PartyRole player, [Values] ThunderstruckMark mark, [Values(1, 2, 3)] int seed)
    {
        var (at, marks) = Run(o =>
        {
            o.Mark[player] = mark;
            o.Vedrfolnir = Direction.N;
            o.GrinnauxNearVedrfolnir = true;
        }, seed, player);
        Assert.Multiple(() =>
        {
            Assert.That(marks[player], Is.EqualTo(mark == ThunderstruckMark.Ignore1 ? Sign.Ignore1 : Sign.Ignore2));
            Assert.That(marks.Values, Is.EquivalentTo(new[] { Sign.Ignore1, Sign.Ignore2 }));
            Expect(at[ThunderstruckRunsOut], [player], "Thunderstruck", (mark == ThunderstruckMark.Ignore1 ? 3.6f : -3.6f, -11.8f));
        });
    }

    [Test]
    public void AMarkOverrulesAPickOfNothing()
        => Assert.That(Run(o =>
        {
            o.Vedrfolnir = Direction.N;
            o.GrinnauxNearVedrfolnir = true;
            o.Pick[MainTank] = WrathPick.Nothing;
            o.Mark[MainTank] = ThunderstruckMark.Ignore1;
        }, seed: 1, MainTank).Marks[MainTank], Is.EqualTo(Sign.Ignore1));

    // Two sources draw the puddle 6y wide, more than the scenario burns: the path has to stay out of that too.
    [Test]
    public void NobodyIsWithinSixYalmsOfALitPuddle([Values] bool grinnauxNorth, [Range(0, 3)] int spot, [Values] bool cauterizeFirst)
    {
        var seen = new Dictionary<SimEventObject, float>();
        var cauterize = cauterizeFirst ? Eastern[0] : Eastern[4];
        var target = Eastern.Where(r => r != cauterize).ElementAt(spot);
        var thunderstruck = Eastern.Where(r => r != target).Take(2).ToArray();
        var burnt = new List<string>();
        Run(o =>
        {
            Pin(o, grinnauxNorth, 0, cauterize);
            foreach (var role in Eastern)
                o.Pick[role] = role == target ? WrathPick.LiquidHeaven : role == cauterize ? WrathPick.Cauterize
                    : thunderstruck.Contains(role) ? WrathPick.Thunderstruck : WrathPick.Nothing;
        }, probe: p =>
        {
            foreach (var puddle in p.World.Children.OfType<SimEventObject>().Where(o => o.EObjRowId == DsrConstants.EObjId.LiquidHeavenPuddle))
            {
                seen.TryAdd(puddle, p.Time);
                if (p.Time < seen[puddle] + 0.6f || p.Time > ThunderstruckRunsOut) continue;
                burnt.AddRange(PerRole.All.Where(r => Flat(p.Member(r)!.Position - puddle.Position) < 6f)
                    .Select(r => $"{r} at {p.Time:F2}, {Flat(p.Member(r)!.Position - puddle.Position):F1}y from {puddle.Position}"));
            }
        });
        Assert.That(seen, Has.Count.EqualTo(5));
        Assert.That(burnt, Is.Empty, () => string.Join(Environment.NewLine, burnt.Take(6)));
    }

    // Blue baits beside Grinnaux: the circles must not land on the party's way in.
    [Test]
    public void AltarFlareStaysOffTheGroup([Values] bool grinnauxNorth, [Values(WrathPick.IgnasseTether, WrathPick.VellguineTether, WrathPick.SkywardLeap)] WrathPick chased, [Values(1, 2, 3)] int seed)
        => Run(o =>
        {
            Pin(o, grinnauxNorth, 0, CasterDps);
            o.AltarFlareOn = chased;
        }, seed);

    [Test]
    public void AltarFlareBaitedBesideGrinnauxAndCarriedInDies()
        => Negative<DsrP5WrathOfTheHeavensScenario>(RegenHealer, Taiwan)
            .Overrides<DsrP5WrathOfTheHeavensStateOverrides>(o =>
            {
                Pin(o, true, 0, CasterDps);
                o.AltarFlareOn = WrathPick.SkywardLeap;
            })
            .TeleportAt(24.3f, to: new(0.2f, -4.8f))
            .ShouldKillSomeone(ActionId.AltarFlareHit);

    [Test]
    public void ThunderstruckStayingWithTheGroupKillsIt()
        => Negative<DsrP5WrathOfTheHeavensScenario>(ShieldHealer, Taiwan)
            .Overrides<DsrP5WrathOfTheHeavensStateOverrides>(o => Pin(o, true, 0, CasterDps))
            .FreezeAt(29.3f)
            .ShouldKill(ActionId.ChainLightningHit, AllBut(ShieldHealer, CasterDps));

    // H2 Thunderstruck and D4 with it, on top of the Cauterize marker where that is D4's.
    private static void Pin(DsrP5WrathOfTheHeavensStateOverrides o, bool grinnauxNorth, int vedrfolnir, PartyRole cauterize)
    {
        o.Vedrfolnir = Direction.Cardinal[vedrfolnir];
        o.GrinnauxNearVedrfolnir = grinnauxNorth;
        o.Pick[MainTank] = WrathPick.IgnasseTether;
        o.Pick[OffTank] = WrathPick.VellguineTether;
        o.Pick[RegenHealer] = WrathPick.SkywardLeap;
        o.Pick[cauterize] = WrathPick.Cauterize;
        o.Mark[ShieldHealer] = ThunderstruckMark.Ignore1;
        o.Mark[CasterDps] = ThunderstruckMark.Ignore2;
    }

    private static void Expect(Dictionary<PartyRole, Vector3> at, PartyRole[] roles, string what, params (float X, float Z)[] spots)
    {
        Assert.That(roles, Has.Length.EqualTo(spots.Length), what);
        foreach (var (role, spot) in roles.Zip(spots))
            Assert.That(Flat(at[role] - new Vector3(spot.X, 0f, spot.Z)), Is.LessThan(0.6f), $"{what}: {role} at {at[role]}, not {spot}");
    }

    // Positions turned so Vedrfolnir is north, and the marks once both are on.
    private static (Dictionary<float, Dictionary<PartyRole, Vector3>> At, Dictionary<PartyRole, Sign> Marks) Run(
        Action<DsrP5WrathOfTheHeavensStateOverrides> tweak, int seed = 1, PartyRole? player = null, Action<ScenarioProbe>? probe = null)
    {
        var north = Direction.N;
        var at = new Dictionary<float, Dictionary<PartyRole, Vector3>>();
        var marks = new Dictionary<PartyRole, Sign>();
        var run = ScenarioRun.Execute(typeof(DsrP5WrathOfTheHeavensScenario), Taiwan, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            Overrides = o =>
            {
                var overrides = (DsrP5WrathOfTheHeavensStateOverrides)o;
                tweak(overrides);
                north = overrides.Vedrfolnir!;
            },
            Probe = p =>
            {
                probe?.Invoke(p);
                foreach (var time in new[] { SpiralPierce, Proteans, ThunderstruckRunsOut })
                    if (p.Crossed(time))
                        at[time] = PerRole.All.ToDictionary(r => r, r => new Direction(-north.RadiansFromNorth).Apply(p.Member(r)!.Position));
                if (p.Crossed(Marked)) marks = MarksOn(p);
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        return (at, marks);
    }

    // What the client was last sent, an ActorControlTarget per sign.
    private static Dictionary<PartyRole, Sign> MarksOn(ScenarioProbe probe)
    {
        var marks = new Dictionary<PartyRole, Sign>();
        foreach (var row in ((FakeBattleCharas)Natives.BattleCharas).Timeline.Rows.Where(r => r["kind"] == "ac_target" && r["id"] == "0x1F6"))
            foreach (var role in PerRole.All.Where(r => probe.Member(r)!.EntityId.ToString("X8") == row["target"]))
                marks[role] = (Sign)Convert.ToUInt32(row["p"].Split(',')[0], 16);
        return marks;
    }

    private static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
}
