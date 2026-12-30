using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P1UtopianSky;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Fru.P1UtopianSky.FruP1UtopianSkyState;

namespace AnoMech.Tests;

// Clock spots with OT and R2 swapped, whoever has a hand up behind them or a partner walking in walks
// in too, then MT's group to the safe lane's end between A and 3 and OT's to the one between 1 and C.
public class FruP1UtopianSkyTwAiTests
{
    // Clockwise from north.
    private static readonly PartyRole[] Clock = [MainTank, OffTank, ShieldHealer, MeleeDpsB, CasterDps, MeleeDpsA, RegenHealer, PhysRangedDps];
    private static readonly PartyRole[] MainTankGroup = [MainTank, RegenHealer, MeleeDpsA, PhysRangedDps];

    [Test]
    public void EveryoneIsAtTheirClockSpotForBurnMark()
    {
        var spots = Run(fire: true, safeLane: 0, raisedImage: null, BurnMarkAt - 0.1f);
        Assert.Multiple(() =>
        {
            for (var i = 0; i < Images; i++)
            {
                Assert.That(Turn(Degrees(spots[Clock[i]]), i * 45f), Is.LessThan(15f), $"{Clock[i]} at {spots[Clock[i]]}");
                Assert.That(spots[Clock[i]].Length(), Is.GreaterThan(18f), $"{Clock[i]} at the edge");
            }
            Assert.That(Degrees(spots[MainTank]), Is.InRange(1f, 7f), "MT leans to OT");
            Assert.That(Degrees(spots[OffTank]), Is.InRange(38f, 44f), "OT leans to MT");
            Assert.That(Vector3.Distance(spots[MainTank], spots[OffTank]), Is.GreaterThan(10.5f), "outside each other's Burn Mark");
            Assert.That(Vector3.Distance(spots[MainTank], spots[OffTank]), Is.InRange(10.5f, 13.5f));
        });
    }

    [Test]
    public void BothEndsOfARaisedLaneStepInAndTheSafeLaneStays([Range(0, Images - 1)] int raisedImage)
    {
        var safeLane = (raisedImage + 1) % Lanes;
        var spots = Run(fire: true, safeLane, raisedImage, ImagesLeaveAt + 0.9f);
        Assert.Multiple(() =>
        {
            for (var i = 0; i < Images; i++)
                Assert.That(spots[Clock[i]].Length(), i % Lanes == safeLane ? Is.GreaterThan(18f) : Is.LessThan(12f), $"{Clock[i]} at {spots[Clock[i]]}");
        });
    }

    [Test]
    public void GroupsTakeTheirEndOfTheSafeLane([Range(0, Lanes - 1)] int safeLane, [Values] bool fire)
    {
        var spots = Run(fire, safeLane, raisedImage: null, LinesAt - 0.1f);
        var mainTankEnd = safeLane == 0 ? 0f : safeLane * 45f + 180f;
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
            {
                var end = MainTankGroup.Contains(role) ? mainTankEnd : mainTankEnd + 180f;
                // Facing out: the melee right of the tank, the ranged left, the healer in front.
                var side = fire ? 0f : role switch { MeleeDpsA or MeleeDpsB => 17f, PhysRangedDps or CasterDps => -17f, _ => 0f };
                Assert.That(Turn(Degrees(spots[role]), end + side), Is.LessThan(1.5f), $"{role} at {spots[role]}");
                var radius = fire ? 15.3f : role is RegenHealer or ShieldHealer ? 12.8f : 19f;
                Assert.That(spots[role].Length(), Is.EqualTo(radius).Within(0.3f), $"{role} at {spots[role]}");
            }
        });
    }

    [Test]
    public void ARaisedImageAndItsOwnLaneCannotBothBePicked([Range(0, Lanes - 1)] int lane, [Range(0, Images - 1)] int image)
    {
        var clash = image % Lanes == lane;
        Assert.Multiple(() =>
        {
            Assert.That(new FruP1UtopianSkyStateOverrides { SafeLane = lane }.AllowsRaisedImage(image), Is.EqualTo(!clash));
            Assert.That(new FruP1UtopianSkyStateOverrides { RaisedImage = image }.AllowsSafeLane(lane), Is.EqualTo(!clash));
            Assert.That(new FruP1UtopianSkyStateOverrides().AllowsRaisedImage(image) && new FruP1UtopianSkyStateOverrides().AllowsSafeLane(lane), Is.True);
        });
    }

    private static Dictionary<PartyRole, Vector3> Run(bool fire, int safeLane, int? raisedImage, float at)
    {
        var spots = new Dictionary<PartyRole, Vector3>();
        var run = ScenarioRun.Execute(typeof(FruP1UtopianSkyScenario), 0, seed: 1, new ScenarioRunOptions
        {
            Overrides = o =>
            {
                var overrides = (FruP1UtopianSkyStateOverrides)o;
                overrides.Fire = fire;
                overrides.SafeLane = safeLane;
                overrides.RaisedImage = raisedImage;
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

    private static float Degrees(Vector3 position) => (MathF.Atan2(position.X, -position.Z) * 180f / MathF.PI + 360f) % 360f;

    private static float Turn(float a, float b)
    {
        var turn = MathF.Abs(a - b) % 360f;
        return MathF.Min(turn, 360f - turn);
    }
}
