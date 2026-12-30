using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P2MirrorMirror;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P2MirrorMirror.FruP2MirrorMirrorState;

namespace AnoMech.Tests;

// Everything is checked turned so that the white mirror is south, as the guide draws it: melee on the
// Usurper opposite it, the ranged on it, then the melee to the nearer red mirror, or the clockwise one
// when both are as near. Clockwise: MT, M1, M2, OT and, at a mirror, H2, R2, R1, H1.
public class FruP2MirrorMirrorTwAiTests
{
    private static readonly PartyRole[] MeleeClockwise = [MainTank, MeleeDpsA, MeleeDpsB, OffTank];
    private static readonly PartyRole[] RangedClockwise = [ShieldHealer, CasterDps, PhysRangedDps, RegenHealer];

    // With the white mirror south: the first red mirror, where the melee go, where the ranged go.
    private static readonly (Direction FirstRed, Direction Melee, Direction Ranged)[] Reds =
    [
        (Direction.N, Direction.N, Direction.E),
        (Direction.NE, Direction.NE, Direction.SE),
        (Direction.SE, Direction.SE, Direction.SW),
        (Direction.SW, Direction.NW, Direction.SW),
        (Direction.W, Direction.N, Direction.W),
        (Direction.NW, Direction.NE, Direction.NW),
    ];

    [Test]
    public void UsurperIsPulledOppositeTheWhiteMirror([Range(0, Spots - 1)] int white)
    {
        var (spots, usurper) = Run(white, Direction.N, pairs: true, KickAt - 0.3f);
        Assert.Multiple(() =>
        {
            Assert.That(MathF.Abs(usurper.X), Is.LessThan(1f), $"Usurper at {usurper}");
            Assert.That(usurper.Z, Is.InRange(-11f, -5f), $"Usurper at {usurper}");
            AssertClockwise(spots, MeleeClockwise, center: usurper, outward: 0f, [-80f, -30f, 30f, 80f]);
            AssertClockwise(spots, RangedClockwise, center: new(0f, 0f, 20f), outward: 180f, [-105f, -145f, 145f, 105f]);
        });
    }

    [Test]
    public void GroupsSplitOverTheRedMirrors([Range(0, Spots - 1)] int white, [Range(0, 5)] int reds)
    {
        var (firstRed, melee, ranged) = Reds[reds];
        var (spots, _) = Run(white, firstRed, pairs: true, RedKicksAt - 0.4f);
        Assert.Multiple(() =>
        {
            AssertAtRed(MeleeClockwise, melee, ranged);
            AssertAtRed(RangedClockwise, ranged, melee);
        });

        void AssertAtRed(PartyRole[] group, Direction mine, Direction other)
        {
            float[] angles = mine.Rotate(2).Index() == other.Index() ? [-105f, -144f, 173f, 105f] : [-105f, -173f, 144f, 105f];
            AssertClockwise(spots, group, mine.Apply(new Vector3(0f, 0f, -MirrorRadius)), mine.RadiansFromNorth * 180f / MathF.PI, angles);
        }
    }

    [Test]
    public void BanishPairsStandTogether([Range(0, 5)] int reds)
    {
        var (spots, _) = Run(4, Reds[reds].FirstRed, pairs: true, BanishAt - 0.1f);
        (PartyRole, PartyRole)[] pairs = [(MainTank, MeleeDpsA), (OffTank, MeleeDpsB), (RegenHealer, PhysRangedDps), (ShieldHealer, CasterDps)];
        Assert.Multiple(() =>
        {
            foreach (var (a, b) in pairs)
            {
                Assert.That(Vector3.Distance(spots[a], spots[b]), Is.LessThan(1f), $"{a} and {b}");
                foreach (var other in PerRole.All.Where(role => role != a && role != b))
                    Assert.That(Vector3.Distance(spots[a], spots[other]), Is.GreaterThan(5.5f), $"{a} and {other}");
            }
        });
    }

    // Tanks stay at the edge and healers come in; the DPS take what is left.
    [Test]
    public void BanishSpreadKeepsTanksOutAndHealersIn([Range(0, 5)] int reds)
    {
        var (spots, _) = Run(4, Reds[reds].FirstRed, pairs: false, BanishAt - 0.1f);
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
                Assert.That(spots[role].Length(), role is MainTank or OffTank or PhysRangedDps or CasterDps ? Is.GreaterThan(17f) : Is.LessThan(14f), $"{role} at {spots[role]}");
        });
    }

    // Degrees clockwise from the way `outward` points, about 3y from the center.
    private static void AssertClockwise(Dictionary<PartyRole, Vector3> spots, PartyRole[] group, Vector3 center, float outward, float[] degrees)
    {
        for (var i = 0; i < group.Length; i++)
        {
            var from = spots[group[i]] - center;
            var angle = MathF.Atan2(from.X, -from.Z) * 180f / MathF.PI - outward;
            Assert.That(MathF.IEEERemainder(angle - degrees[i], 360f), Is.InRange(-8f, 8f), $"{group[i]} at {spots[group[i]]}, {angle} degrees round {center}");
            Assert.That(from.Length(), Is.InRange(2.7f, 3.5f), $"{group[i]} at {spots[group[i]]}");
        }
    }

    private static (Dictionary<PartyRole, Vector3> Spots, Vector3 Usurper) Run(int white, Direction firstRed, bool pairs, float at)
    {
        var turn = white - Direction.S.Index();
        var back = Direction.N.Rotate(-turn);
        var spots = new Dictionary<PartyRole, Vector3>();
        var usurper = Vector3.Zero;
        var run = ScenarioRun.Execute(typeof(FruP2MirrorMirrorScenario), 0, seed: 1, new ScenarioRunOptions
        {
            Overrides = o =>
            {
                var overrides = (FruP2MirrorMirrorStateOverrides)o;
                overrides.WhiteMirror = white;
                overrides.FirstRedMirror = firstRed.Rotate(turn).Index();
                overrides.Pairs = pairs;
            },
            Probe = p =>
            {
                if (!p.Crossed(at)) return;
                foreach (var role in PerRole.All) spots[role] = back.Apply(p.Member(role)!.Position);
                usurper = back.Apply(p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == BNpcBaseId.UsurperP2).Position);
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        return (spots, usurper);
    }
}
