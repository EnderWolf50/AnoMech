using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P3Apocalypse;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// The Taiwan strats differ only in what T/H read off D, 4, A and 1 (octants 6, 7, 0, 1): the first
// safe spoke itself, or the first light, whose neighbour against the roll is then the safe spoke.
public class FruP3ApocalypseTwAiTests
{
    [TestCase(0, true, 7, 7)]
    [TestCase(1, true, 0, 0)]
    [TestCase(2, true, 1, 5)]
    [TestCase(3, true, 6, 6)]
    [TestCase(0, false, 1, 1)]
    [TestCase(1, false, 6, 2)]
    [TestCase(2, false, 7, 7)]
    [TestCase(3, false, 0, 0)]
    public void TankHealersTakeTheirReference(int rotation, bool clockwise, int bySafeSpot, int byLight)
    {
        Assert.Multiple(() =>
        {
            ExpectGroups(typeof(FruP3ApocalypseTwSafeSpotAi), rotation, clockwise, bySafeSpot);
            ExpectGroups(typeof(FruP3ApocalypseTwLightAi), rotation, clockwise, byLight);
        });
    }

    // H1 and H2 stand either side of the safe spoke at the edge, D3 and D4 opposite.
    private static void ExpectGroups(Type strat, int rotation, bool clockwise, int tankHealerSpoke)
    {
        var spread = Capture(strat, rotation, clockwise);
        ExpectBetween(strat, spread[RegenHealer], spread[ShieldHealer], tankHealerSpoke);
        ExpectBetween(strat, spread[PhysRangedDps], spread[CasterDps], tankHealerSpoke + 4);
    }

    private static void ExpectBetween(Type strat, Vector3 a, Vector3 b, int octant)
    {
        var middle = Vector3.Normalize(a + b);
        var expected = new Vector3(MathF.Sin(octant * MathF.PI / 4), 0, -MathF.Cos(octant * MathF.PI / 4));
        Assert.That(Vector3.Distance(middle, expected), Is.LessThan(0.1f), $"{strat.Name}: {middle}, expected octant {octant}");
    }

    private static Dictionary<PartyRole, Vector3> Capture(Type strat, int rotation, bool clockwise)
    {
        var index = new FruP3ApocalypseScenario().AiStrats.Select((ai, i) => (ai, i)).Single(s => s.ai.GetType() == strat).i;
        var positions = new Dictionary<PartyRole, Vector3>();
        var options = new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o =>
            {
                var overrides = (FruP3ApocalypseStateOverrides)o;
                overrides.Rotation = rotation;
                overrides.Clockwise = clockwise;
                overrides.WaterDurations = [0, 1, 2, 3, 0, 1, 2, 3];
            },
            Probe = p =>
            {
                if (!p.Crossed(FruP3ApocalypseState.WaveAt(0) - 0.1f)) return;
                foreach (var role in PerRole.All)
                    if (p.Member(role) is { } member)
                        positions[role] = member.Position;
            },
        };
        var run = ScenarioRun.Execute(typeof(FruP3ApocalypseScenario), index, seed: 1, options);
        Assert.That(run.Passed, Is.True, run.ToString);
        return positions;
    }
}
