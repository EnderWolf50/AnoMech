using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P1FallOfFaith;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Fru.P1FallOfFaith.FruP1FallOfFaithState;

namespace AnoMech.Tests;

// Odd tethers west, even east; of the rest the first two in the row go west. The tether about to hit
// stands beside the boss with the other one behind; the rest stack there too for fire, or stand
// north (the earlier in the row) and south of the front one for lightning.
public class FruP1FallOfFaithTwAiTests
{
    private static readonly PartyRole[] WestToEast = [RegenHealer, ShieldHealer, MainTank, OffTank, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    // The guide's own example.
    private static readonly PartyRole[] GuideTethered = [MeleeDpsA, OffTank, ShieldHealer, MeleeDpsB];

    [Test]
    public void MtHoldsTheBossNorthUntilTheCast()
        => Assert.That(Vector3.Distance(Run(GuideTethered, [true, true, true, true], CastAt - 0.2f)[MainTank], new(0f, 0f, -7.7f)), Is.LessThan(0.4f));

    // Before the last tether, with the first three already gone from the row.
    [Test]
    public void TheFreeMoveAsSoonAsTheLastTetherShows()
    {
        var spots = Run(GuideTethered, [true, true, true, true], TetherAt(3) + 3.8f);
        Assert.That(spots.Where(s => s.Key is RegenHealer or MainTank or PhysRangedDps or CasterDps).Select(s => MathF.Abs(s.Value.X)), Is.All.InRange(6.9f, 7.7f));
    }

    [Test]
    public void TheRowRunsWestToEastSouthOfTheBoss()
    {
        var spots = Run([RegenHealer, CasterDps, ShieldHealer, OffTank], [true, true, true, true], CastAt + 2.9f);
        spots.Remove(RegenHealer);
        var row = WestToEast.Where(spots.ContainsKey);
        Assert.That(row.OrderBy(role => spots[role].X), Is.EqualTo(row));
        Assert.That(spots.Values.Select(spot => spot.Z), Is.All.InRange(5.3f, 6.3f));
    }

    [Test]
    public void GuideExampleStandsWhereItsPictureShows([Range(0, Tethers - 1)] int tether, [Values] bool fire)
        => AssertSide(GuideTethered, tether, fire, untethered: tether % 2 == 0 ? (RegenHealer, MainTank) : (PhysRangedDps, CasterDps));

    // Every pair is free once, with the last two of the others in the row.
    [Test]
    public void RestSplitByTheirPlaceInTheRow([Range(0, 27)] int pair, [Values] bool fire)
    {
        var pairs = (from a in Enumerable.Range(0, 8) from b in Enumerable.Range(a + 1, 7 - a) select (a, b)).ToList();
        var (first, second) = pairs[pair];
        var others = Enumerable.Range(0, 8).Where(i => i != first && i != second).ToList();
        PartyRole[] free = [WestToEast[first], WestToEast[second], WestToEast[others[4]], WestToEast[others[5]]];
        var inOrder = WestToEast.Where(free.Contains).ToList();
        var tethered = others.Take(4).Select(i => WestToEast[i]).ToArray();
        AssertSide(tethered, 0, fire, (inOrder[0], inOrder[1]));
        AssertSide(tethered, 1, fire, (inOrder[2], inOrder[3]));
    }

    [TestCase(MainTank, 0, -8.6f, 1.6f)]
    [TestCase(CasterDps, 1, 7.1f, 0.9f)]
    public void FireReachesAPlayerALittleOffTheStack(PartyRole player, int tether, float x, float z)
        => Assert.That(ScenarioRun.Execute(typeof(FruP1FallOfFaithScenario), 0, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            Overrides = o =>
            {
                var overrides = (FruP1FallOfFaithStateOverrides)o;
                overrides.Tethered = GuideTethered;
                for (var i = 0; i < Tethers; i++) overrides.Fire[i] = true;
            },
            Takeovers = [new Takeover(HitAt(tether) - 1f, new Vector2(x, z))],
        }).Deaths.Where(d => d.Time < HitAt(tether) + 1f), Is.Empty);

    // The client draws the fire on the action's target, so it has to be the caster itself.
    [Test]
    public void FireIsCastFromTheTetheredTowardsTheNearest()
    {
        (float Gap, float Off)? shot = null;
        ScenarioRun.Execute(typeof(FruP1FallOfFaithScenario), 0, seed: 1, new ScenarioRunOptions
        {
            StopAt = HitAt(0) + 0.5f,
            Overrides = o =>
            {
                var overrides = (FruP1FallOfFaithStateOverrides)o;
                overrides.Tethered = GuideTethered;
                overrides.Fire[0] = true;
            },
            Probe = p =>
            {
                if (!p.Crossed(HitAt(0) + 0.03f)) return;
                var tethered = p.Member(MeleeDpsA)!;
                var helper = p.World.Children.OfType<SimEnemy>().Where(e => e.SpawnConfig.Visibility == SpawnVisibility.InvisibleHelper)
                    .MinBy(e => Vector3.Distance(e.Position, tethered.Position))!;
                var nearest = new[] { ShieldHealer, RegenHealer, MainTank }.Select(role => p.Member(role)!).MinBy(m => Vector3.Distance(m.Position, tethered.Position))!;
                shot = (Vector3.Distance(helper.Position, tethered.Position),
                    MathF.IEEERemainder(helper.Rotation - tethered.Placement().Face(nearest.Position).Rotation, MathF.Tau));
            },
        });
        Assert.That(shot, Is.Not.Null);
        Assert.That(shot!.Value.Gap, Is.LessThan(0.3f));
        Assert.That(shot.Value.Off, Is.InRange(-0.2f, 0.2f));
    }

    private static void AssertSide(PartyRole[] tethered, int tether, bool fire, (PartyRole North, PartyRole South) untethered)
    {
        var spots = Run(tethered, Enumerable.Repeat(fire, Tethers).ToArray(), HitAt(tether) - 0.1f);
        var side = tether % 2 == 0 ? -1f : 1f;
        Assert.Multiple(() =>
        {
            At(tethered[tether], new(side * 5.5f, 0f, 0f));
            At(tethered[tether ^ 2], new(side * 7.3f, 0f, 0f));
            At(untethered.North, fire ? new(side * 7.3f, 0f, -0.3f) : new(side * 5.5f, 0f, -1.8f));
            At(untethered.South, fire ? new(side * 7.3f, 0f, 0.3f) : new(side * 5.5f, 0f, 1.8f));
        });

        void At(PartyRole role, Vector3 spot)
            => Assert.That(Vector3.Distance(spots[role], spot), Is.LessThan(0.4f), $"{role} at {spots[role]}, not {spot}");
    }

    private static Dictionary<PartyRole, Vector3> Run(PartyRole[] tethered, bool[] fire, float at)
    {
        var spots = new Dictionary<PartyRole, Vector3>();
        var run = ScenarioRun.Execute(typeof(FruP1FallOfFaithScenario), 0, seed: 1, new ScenarioRunOptions
        {
            Overrides = o =>
            {
                var overrides = (FruP1FallOfFaithStateOverrides)o;
                overrides.Tethered = tethered;
                for (var i = 0; i < Tethers; i++) overrides.Fire[i] = fire[i];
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
