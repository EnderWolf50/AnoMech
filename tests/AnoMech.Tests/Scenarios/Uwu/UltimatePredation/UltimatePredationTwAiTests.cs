using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Uwu.UltimatePredation;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// New Minto, "cross ignored": the edge away from Garuda and without Titan, inside Crimson Cyclone's cross.
public class UltimatePredationTwAiTests
{
    private const float CrossSnaps = 22.4f;
    private const float TitanPicksHisCorner = 48.5f;
    private const float PlumesSnap = 52.6f;
    private const float LandslidesSnap = 56.2f;
    private const float ViscousExplodes = 75.5f;
    private static readonly float[] Eruptions = [39f, 41.1f, 43f, 45.1f];

    private static readonly int Taiwan = new UltimatePredationScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is UltimatePredationTwAi)
        .index;

    [Test]
    public void RegionsPutTaiwanLast()
        => Assert.That(new UltimatePredationScenario().AiStrats.Select(ai => ai.Group), Is.EqualTo(new[] { "NA", "TW" }));

    [Test]
    public void EveryArrangementIsSurvivedInTheCrossAtTheEdgeAwayFromGaruda(
        [Values(DirectionEnum.NE, DirectionEnum.SE, DirectionEnum.SW, DirectionEnum.NW)] DirectionEnum garuda,
        [Values(DirectionEnum.NE, DirectionEnum.SE, DirectionEnum.SW, DirectionEnum.NW)] DirectionEnum ultima,
        [Values(DirectionEnum.N, DirectionEnum.E, DirectionEnum.S, DirectionEnum.W)] DirectionEnum titan,
        [Values] bool titanOffsetRight)
    {
        foreach (var ifrit in new[] { DirectionEnum.NE, DirectionEnum.SE, DirectionEnum.SW, DirectionEnum.NW }.Where(d => d != ultima))
        {
            var at = Run(MainTank, 28f, o =>
            {
                o.Garuda = garuda;
                o.Ultima = ultima;
                o.Titan = titan;
                o.TitanOffsetRight = titanOffsetRight;
                o.Ifrit = ifrit;
            }, CrossSnaps)[CrossSnaps];
            Assert.Multiple(() =>
            {
                foreach (var (role, spot) in at.Spots)
                {
                    Assert.That(MathF.Min(MathF.Abs(spot.X), MathF.Abs(spot.Z)), Is.LessThan(5f), $"{role} in the cross: {spot}");
                    Assert.That(spot.Length(), Is.GreaterThan(17.9f), $"{role} at the edge: {spot}");
                    Assert.That(Vector3.Dot(spot, Geometry.GarudaPlacements[garuda].Position), Is.LessThan(0f), $"{role} behind Garuda: {spot}");
                }
            });
        }
    }

    [Test]
    public void RangedTakeEruptionsUpTheEastSideTogether()
    {
        var at = Run(PhysRangedDps, 50f, _ => { }, Eruptions);
        Assert.Multiple(() =>
        {
            foreach (var (time, bearing) in Eruptions.Zip([180f, 150f, 120f, 90f]))
            foreach (var role in new[] { PhysRangedDps, CasterDps })
            {
                var (sin, cos) = MathF.SinCos(float.DegreesToRadians(bearing));
                Assert.That(Vector3.Distance(at[time].Spots[role], new Vector3(18 * sin, 0, -18 * cos)), Is.LessThan(0.5f), $"{role} at {time}: {at[time].Spots[role]}");
            }
        });
    }

    [Test]
    public void TitanIsDrawnSouthWestAndThePartyStaysTogetherUntilTheTankLeaves()
    {
        var at = Run(MainTank, null, _ => { }, TitanPicksHisCorner, PlumesSnap, LandslidesSnap, ViscousExplodes);
        Assert.Multiple(() =>
        {
            Assert.That(Vector3.Distance(at[TitanPicksHisCorner].Titan, new Vector3(-13.7f, 0, 13.7f)), Is.LessThan(0.1f));
            foreach (var role in PerRole.All)
            {
                Assert.That(Vector3.Distance(at[PlumesSnap].Spots[role], new Vector3(2.4f, 0, -9.6f)), Is.LessThan(0.5f), $"{role} between the plumes");
                Assert.That(Vector3.Distance(at[LandslidesSnap].Spots[role], new Vector3(-2.2f, 0, -18.2f)), Is.LessThan(0.5f), $"{role} a right angle on");
                Assert.That(Vector3.Distance(at[ViscousExplodes].Spots[role], role == MainTank ? new Vector3(9.6f, 0, -11.6f) : new Vector3(-5.2f, 0, -13f)), Is.LessThan(0.5f), $"{role} for the tank's hits");
            }
        });
    }

    [Test]
    public void TheCrossStillKillsWhoeverPlaysAnotherStrat()
        => Negative<UltimatePredationScenario>(RegenHealer)
            .Overrides<UltimatePredationStateOverrides>(o =>
            {
                o.Garuda = DirectionEnum.NW;
                o.Ultima = DirectionEnum.SW;
                o.Ifrit = DirectionEnum.NE;
                o.Titan = DirectionEnum.E;
                o.TitanOffsetRight = true;
            })
            .TeleportAt(22.3f, to: new(1.5f, 18.2f))
            .ShouldKill(ActionId.CrimsonCycloneAwaken, RegenHealer);

    [Test]
    public void StayingForTheSecondPlumeDies()
        => Negative<UltimatePredationScenario>(MeleeDpsA, Taiwan)
            .TeleportAt(49.5f, to: new(4.1f, -9.9f))
            .ShouldKill(ActionId.RadiantPlumePuddle, MeleeDpsA);

    [Test]
    public void GoingStraightNorthWithoutTheRightAngleIsKnockedOut()
        => Negative<UltimatePredationScenario>(MeleeDpsA, Taiwan)
            .FreezeAt(54.4f)
            .ShouldKill(TheEnvironment, MeleeDpsA);

    private sealed record Moment(Dictionary<PartyRole, Vector3> Spots, Vector3 Titan);

    private static Dictionary<float, Moment> Run(PartyRole player, float? stopAt, Action<UltimatePredationStateOverrides> tweak, params float[] times)
    {
        var captured = new Dictionary<float, Moment>();
        var run = ScenarioRun.Execute(typeof(UltimatePredationScenario), Taiwan, seed: 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = stopAt,
            Overrides = o => tweak((UltimatePredationStateOverrides)o),
            Probe = p =>
            {
                foreach (var time in times)
                    if (p.Crossed(time))
                        captured[time] = new Moment(
                            PerRole.All.ToDictionary(r => r, r => p.Member(r)!.Position),
                            p.World.Children.OfType<SimEnemy>().First(e => e.BNpcBaseId == BNpcBaseId.Titan).Position);
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        return captured;
    }
}
