using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P4CrystallizeTime;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// With the second wing's origin as north, the Y return has MT and ST ahead on the left and right and
// the other six stacked just ahead of the middle. Knockback immunity holds everyone through the first
// wing and has run out by the second.
public class FruP4CrystallizeTimeTwAiTests
{
    private const float Rewound = 53.6f;
    private const float AfterFirstWing = 57.5f;
    private const float AfterSecondWing = 60.7f;

    private static readonly int Y = new FruP4CrystallizeTimeScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is FruP4CrystallizeTimeTwAi)
        .index;

    [Test]
    public void ARowTheRegionDoesNotShowForcesNothing()
    {
        var window = new FruP4CrystallizeTimeSettingsWindow { Overrides = { PlayerMark = 2, Corner = CrystallizeCorner.SE } };
        window.ShowRegion("TW");
        Assert.That((window.Overrides.PlayerMark, window.Overrides.Corner), Is.EqualTo(((int?)2, (CrystallizeCorner?)null)));
        window.ShowRegion("JP");
        Assert.That(window.Overrides.PlayerMark, Is.Null);
    }

    [TestCase(CrystallizeCorner.NW, 1)]
    [TestCase(CrystallizeCorner.NE, 1)]
    [TestCase(CrystallizeCorner.SE, -1)]
    [TestCase(CrystallizeCorner.SW, -1)]
    public void ReturnsInAYAndIsPushedOnlyByTheSecondWing(CrystallizeCorner corner, int north)
    {
        var at = Run(corner);
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
            {
                var spot = role switch
                {
                    MainTank => new Vector3(-4.7f, 0, -11.5f),
                    OffTank => new Vector3(4.7f, 0, -11.5f),
                    _ => new Vector3(0, 0, -5f),
                } * north;
                Assert.That(Vector3.Distance(at[Rewound][role], spot), Is.LessThan(1f), $"{role} returned to {at[Rewound][role]}, expected {spot}");
                Assert.That(Vector3.Distance(at[AfterFirstWing][role], at[Rewound][role]), Is.LessThan(0.1f), $"{role} moved by the first wing");
                Assert.That((at[AfterSecondWing][role].Z - at[Rewound][role].Z) * north, Is.GreaterThan(10f), $"{role} not pushed by the second wing");
            }
        });
    }

    // The red ice with no Eruption north of them sprints past the unlinked hourglass before it goes off,
    // where JP · Mana waits it out in the east or west.
    [Test]
    public void TheLoneRedIceIsNorthBeforeTheSecondHourglasses([Values] bool slowNorthwest)
    {
        var at = new List<Vector3>();
        var run = ScenarioRun.Execute(typeof(FruP4CrystallizeTimeScenario), Y, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = RegenHealer,
            Overrides = o =>
            {
                var overrides = (FruP4CrystallizeTimeStateOverrides)o;
                overrides.SlowNorthwest = slowNorthwest;
                overrides.Debuffs = new Dictionary<PartyRole, CrystallizeDebuff>
                {
                    [RegenHealer] = CrystallizeDebuff.RedAero, [ShieldHealer] = CrystallizeDebuff.RedAero,
                    [MainTank] = CrystallizeDebuff.RedIce, [OffTank] = CrystallizeDebuff.RedIce,
                    [MeleeDpsA] = CrystallizeDebuff.BlueEruption, [MeleeDpsB] = CrystallizeDebuff.BlueIce,
                    [PhysRangedDps] = CrystallizeDebuff.BlueDarkness, [CasterDps] = CrystallizeDebuff.BlueWater,
                };
            },
            Probe = p => { if (p.Crossed(28.2f)) at.Add(p.Member(slowNorthwest ? OffTank : MainTank)!.Position); },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.That(at.Single().Z, Is.LessThan(-16f), $"{at.Single()}");
        Assert.That(at.Single().X > 0, Is.EqualTo(slowNorthwest), $"{at.Single()}");
    }

    // H1 is always the west one of a pair, H2 always the east one.
    [Test]
    public void TheRedIceThePlayerPicksIsTheirs([Values] PartyRole player, [Values] bool lone, [Values(1, 2, 3)] int seed)
    {
        Vector3? before = null, second = null;
        var statusSeen = false;
        var run = ScenarioRun.Execute(typeof(FruP4CrystallizeTimeScenario), Y, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            Overrides = o =>
            {
                ((FruP4CrystallizeTimeStateOverrides)o).PlayerDebuffs = [CrystallizeDebuff.RedIce];
                ((FruP4CrystallizeTimeStateOverrides)o).PlayerIsLoneIce = lone;
            },
            Probe = p =>
            {
                if (p.Crossed(16f)) statusSeen = p.Member(player)!.HasStatus(AnoMech.Scenarios.Fru.FruConstants.StatusId.Wyrmclaw);
                if (p.Crossed(25f)) before = p.Member(player)!.Position;
                if (p.Crossed(28.2f)) second = p.Member(player)!.Position;
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.That(statusSeen, Is.True);
        Assert.That(MathF.Abs(before!.Value.Z) < 3f && MathF.Abs(before.Value.X) > 11f, Is.True, $"{before}");
        Assert.That(second!.Value.Z, lone ? Is.LessThan(-16f) : Is.InRange(-14.5f, -8f), $"{second}");
    }

    [Test]
    public void TheRedIcePickDecidesTheHourglassesAndGoesWithItsRow()
    {
        var window = new FruP4CrystallizeTimeSettingsWindow { Overrides = { PlayerIsLoneIce = true } };
        window.ShowRegion("TW");
        Assert.That(window.Overrides.PlayerIsLoneIce, Is.Null, "without Red + Ice picked");
    }

    // Attack 1 east, 2 south-east, 3 south-west, 4 west: the puddle beside the waymark of that number.
    [Test]
    public void ABluePlayerCleansesInThePuddleOfTheirMark([Range(1, 4)] int mark, [Values] CrystallizeCorner corner)
    {
        Vector3? cleansedAt = null;
        var carried = false;
        var run = ScenarioRun.Execute(typeof(FruP4CrystallizeTimeScenario), Y, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsB,
            Overrides = o =>
            {
                ((FruP4CrystallizeTimeStateOverrides)o).PlayerMark = mark;
                ((FruP4CrystallizeTimeStateOverrides)o).Corner = corner;
            },
            Probe = p =>
            {
                if (p.Member(MeleeDpsB) is not { } player) return;
                var carries = player.HasStatus(AnoMech.Scenarios.Fru.FruConstants.StatusId.Wyrmfang);
                if (carried && !carries) cleansedAt ??= player.Position;
                carried = carries;
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.That(cleansedAt, Is.Not.Null);
        Assert.That(cleansedAt!.Value.X > 0, Is.EqualTo(mark <= 2), $"{cleansedAt}");
        Assert.That(cleansedAt.Value.Z > 5f, Is.EqualTo(mark is 2 or 3), $"{cleansedAt}");
    }

    [Test]
    public void TheFourWithBlueAreMarkedThePlayerWithTheirPick([Range(1, 4)] int mark)
    {
        var marks = new MarksSent();
        var blue = new List<PartyRole>();
        var run = ScenarioRun.Execute(typeof(FruP4CrystallizeTimeScenario), Y, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsB,
            TimelinePath = marks.Path,
            StopAt = 25f,
            Overrides = o => ((FruP4CrystallizeTimeStateOverrides)o).PlayerMark = mark,
            Probe = p =>
            {
                marks.Watch(p);
                if (p.Crossed(16f)) blue.AddRange(PerRole.All.Where(r => p.Member(r)!.HasStatus(AnoMech.Scenarios.Fru.FruConstants.StatusId.Wyrmfang)));
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        var sent = marks.Read();
        Assert.That(sent.Keys, Is.EquivalentTo(blue));
        Assert.That(sent.Values, Is.EquivalentTo(new[] { Sign.Attack1, Sign.Attack2, Sign.Attack3, Sign.Attack4 }));
        Assert.That(sent[MeleeDpsB], Is.EqualTo(Sign.Attack1 + mark - 1));
    }

    [Test]
    public void TheTankDownwindDiesToTheFirstWingWithoutImmunity()
    {
        var options = new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o => ((FruP4CrystallizeTimeStateOverrides)o).Corner = CrystallizeCorner.NE,
            Probe = p =>
            {
                if (!p.Crossed(Rewound) || p.Member(MainTank) is not { } tank) return;
                foreach (var immunity in new ushort[] { 160, 1209, 2663 }) tank.RemoveStatus(immunity);
            },
        };
        var run = ScenarioRun.Execute(typeof(FruP4CrystallizeTimeScenario), Y, seed: 1, options);
        Assert.That(run.Passed, Is.False, run.ToString);
    }

    private static Dictionary<float, Dictionary<PartyRole, Vector3>> Run(CrystallizeCorner corner)
    {
        var captured = new Dictionary<float, Dictionary<PartyRole, Vector3>>();
        var options = new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o => ((FruP4CrystallizeTimeStateOverrides)o).Corner = corner,
            Probe = p =>
            {
                foreach (var time in new[] { Rewound, AfterFirstWing, AfterSecondWing })
                    if (p.Crossed(time))
                        captured[time] = PerRole.All.ToDictionary(role => role, role => p.Member(role)!.Position);
            },
        };
        var run = ScenarioRun.Execute(typeof(FruP4CrystallizeTimeScenario), Y, seed: 1, options);
        Assert.That(run.Passed, Is.True, run.ToString);
        return captured;
    }
}
